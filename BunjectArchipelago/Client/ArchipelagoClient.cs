using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.BounceFeatures.DeathLink;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.Packets;
using BepInEx;
using Bunburrows;
using Bunject.Archipelago.Client;
using Bunject.Archipelago.UI;
using Bunject.Computer;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Bunject.Archipelago.Archipelago
{
  public class ArchipelagoClient : IDisposable
  {
    public const string GameName = "Paquerette Down The Bunburrows";
    public const bool Authenticated = false;

    public static readonly Version ArchipelagoProtocolVersion = new Version(0, 6, 0);

    public string Seed => connection.Seed;
    public int Slot { get; private set; }

    public ArchipelagoOptions Options { get; private set; }

    private readonly ArchipelagoConnection connection;
    private bool disposed;

    public HashSet<string> AllMissingTools = MissingToolsGenerator.Generate(true);
    public HashSet<string> MissingTools = null;
    public volatile HashSet<string> ToolsFound = new HashSet<string>();
    public volatile Dictionary<string, int> AllItemsFound = new Dictionary<string, int>();
    private TrapHandler trapHandler;

    private readonly object counting = new object();
    private readonly HashSet<long> capturedLocations = new HashSet<long>();

    public bool GoalAchieved => goalAchieved;
    private volatile bool goalAchieved = false;


    public static ArchipelagoClient Connect(string hostName, string userName, string password)
    {
      var client = new ArchipelagoClient(new ArchipelagoConnection(hostName, GameName, ArchipelagoProtocolVersion, userName, password));

      var loginResult = client.connection.Open();
      if (!(loginResult is LoginSuccessful successful))
      {
        ArchipelagoConsole.LogMessage($"Failed to Connect: {ArchipelagoConnection.Describe(loginResult)}");
        return null;
      }

      try
      {
        client.Start(successful);
      }
      catch
      {
        client.Dispose();
        throw;
      }

      return client;
    }

    private void Start(LoginSuccessful successful)
    {
      var session = connection.Session;

      //The login's items get counted on the socket thread, and whichever of the two comes last checks the goal
      lock (counting)
      {
        Options = ArchipelagoOptions.ParseSlotData(successful.SlotData);
        CheckForGoldenFluff(GoldenFluffCount, false);
      }

      if (!Options.IsWorldVersionCompatible)
      {
        var seedVersion = Options.world_version?.ToString() ?? "pre-0.2.0 (no world_version in slot_data)";
        var supported = ArchipelagoOptions.SupportedWorldVersion;
        var msg = $"APWorld version mismatch: seed is {seedVersion}, this BunjectArchipelago build "
                + $"targets {supported.Major}.{supported.Minor}.x. Continuing anyway — update the mod "
                + "if items, locations, or the goal misbehave.";
        ArchipelagoPlugin.BepinLogger.LogWarning(msg);
        ArchipelagoConsole.LogMessage(msg);
      }
      MissingTools = MissingToolsGenerator.Generate(Options.victory_condition != VictoryCondition.Credits);

      Slot = successful.Slot;

      trapHandler = new TrapHandler(this, session.DataStorage);

      if (Options.death_link)
      {
        connection.Tags = new[] { "DeathLink" };
        StartDeathLink(session);
      }

      ArchipelagoConsole.LogMessage("Enabling Traps...");
      trapHandler.Enable();

      connection.Watch();
    }

    private ArchipelagoClient(ArchipelagoConnection connection)
    {
      this.connection = connection;
      connection.ItemsReceived += OnItemsReceived;
      connection.MessageReceived += OnMessageReceived;
      connection.Reconnected += OnReconnected;
    }

    private void OnReconnected(ArchipelagoSession session)
    {
      trapHandler.Reconnect(session.DataStorage);

      if (Options.death_link)
        StartDeathLink(session);

      SendCaptures();
      if (GoalAchieved)
        SendGoal();

      ArchipelagoConsole.LogMessage("Reconnected to Archipelago.");
    }

    private void StartDeathLink(ArchipelagoSession session)
    {
      ArchipelagoConsole.LogMessage("Deathlink starting");

      var service = session.CreateDeathLinkService();
      service.OnDeathLinkReceived += OnDeathLinkReceived;

      //Adding the tag sends with a blocking call, which never returns if the socket died first
      if (!Task.Run(() => service.EnableDeathLink()).Wait(TimeSpan.FromSeconds(5)))
        throw new TimeoutException("Timed out enabling death link.");
    }

    private void OnDeathLinkReceived(DeathLink deathLink)
    {
      trapHandler.TrapRecieved(Options.death_link_behavior);

      ArchipelagoPlugin.BepinLogger.LogMessage(deathLink.Cause.IsNullOrWhiteSpace()
          ? $"Received Death Link from: {deathLink.Source}"
          : deathLink.Cause);
    }

    public bool HasToolsForLevel(string level)
    {
      if (MissingTools.Contains(level))
      {
        return ToolsFound.Contains(level);
      }
      return true;
    }

    public void NotifyBunnyCaptured(string bunny)
    {
      NotifyBunniesCaptured(new[] { bunny });
    }

    public void NotifyBunniesCaptured(ICollection<string> bunnies)
    {
      var locations = connection.Session.Locations;
      lock (capturedLocations)
      {
        foreach (var bunny in bunnies)
        {
          var locationId = locations.GetLocationIdFromName(GameName, bunny);
          if (locationId != -1)
            capturedLocations.Add(locationId);
        }
      }
      SendCaptures();

      if (bunnies.Contains("C-27-1") && Options.victory_condition == VictoryCondition.GoldenBunny && !GoalAchieved)
        CompleteGoal("Game Complete!");

      if (Options.victory_condition == VictoryCondition.FullClear && !GoalAchieved && AllLocationsCaptured())
        CompleteGoal("Game Complete!");
    }

    private void SendCaptures()
    {
      long[] locationIds;
      lock (capturedLocations)
        locationIds = capturedLocations.ToArray();

      connection.Send(session => session.Locations.CompleteLocationChecksAsync(locationIds));
    }

    private bool AllLocationsCaptured()
    {
      lock (capturedLocations)
        return connection.Session.Locations.AllMissingLocations.All(capturedLocations.Contains);
    }

    public void OnShowCredits()
    {
      if (Options.victory_condition == VictoryCondition.Credits && !GoalAchieved)
        CompleteGoal("Game Complete!");
    }

    public void SendMessage(string message)
    {
      connection.Send(session => session.Socket.SendPacketAsync(new SayPacket { Text = message }));
    }

    //Counted into new collections each time, the main thread may be reading the last ones
    private void OnItemsReceived(ReadOnlyCollection<ItemInfo> items, int firstNew)
    {
      lock (counting)
      {
        var tools = new HashSet<string>();
        var counts = new Dictionary<string, int>();
        for (var i = 0; i < items.Count; i++)
        {
          var itemName = items[i].ItemName;
          if (itemName == null)
            continue;

          if (AllMissingTools.Contains(itemName))
            tools.Add(itemName);

          counts.TryGetValue(itemName, out var count);
          counts[itemName] = count + 1;

          if (i < firstNew)
            continue;

          HandlePossibleTrap(itemName);
          if (itemName == GoldenFluff)
            CheckForGoldenFluff(count + 1, true);
        }

        ToolsFound = tools;
        AllItemsFound = counts;
        CheckForGoldenFluff(GoldenFluffCount, false);
      }
    }

    const string GoldenFluff = "Golden Fluff";
    private void CheckForGoldenFluff(int fluff, bool printProgress)
    {
      if (Options?.victory_condition == VictoryCondition.GoldenFluff && !GoalAchieved)
      {
        if (fluff >= Options.golden_fluff)
        {
          CompleteGoal("You found the last Golden Fluff!  Game Complete!");
        }
        else if (printProgress)
        {
          ArchipelagoConsole.LogMessage($"You found a Golden Fluff!  Only {Options.golden_fluff - fluff} to go!");
        }
      }
    }

    public int GoldenFluffCount
    {
      get
      {
        return AllItemsFound.TryGetValue(GoldenFluff, out var count) ? count : 0;
      }
    }

    private void CompleteGoal(string message)
    {
      ArchipelagoConsole.LogMessage(message);
      goalAchieved = true;
      SendGoal();
    }

    private void SendGoal()
    {
      connection.Send(session => session.Socket.SendPacketAsync(new StatusUpdatePacket { Status = ArchipelagoClientState.ClientGoal }));
    }

    private void HandlePossibleTrap(string itemName)
    {
      switch (itemName)
      {
        case "Surface Teleport Trap":
          trapHandler?.TrapRecieved(Trap.SurfaceTeleport);
          break;
        case "Elevator Trap":
          trapHandler?.TrapRecieved(Trap.Elevator);
          break;
      }
    }

    private void OnMessageReceived(LogMessage message)
    {
      ArchipelagoConsole.LogMessage(message.ToString());
    }


    public void Dispose()
    {
      if (disposed)
        return;

      disposed = true;

      try
      {
        trapHandler?.Disable();

        connection.Close();
      }
      catch { /* Well, we tried */ }
    }
  }
}
