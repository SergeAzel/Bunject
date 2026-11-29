using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.Packets;
using Bunject.Archipelago.UI;
using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;

namespace Bunject.Archipelago.Client
{
  internal class ArchipelagoConnection
  {
    private static readonly LoginFailure DifferentMultiworld = new LoginFailure("The Archipelago server is running a different multiworld now.");

    private readonly string hostName;
    private readonly string gameName;
    private readonly Version protocolVersion;
    private readonly string password;

    private const int Connected = 0;
    private const int Reconnecting = 1;
    private const int Stopped = 2;

    private volatile ArchipelagoSession session;
    private ArchipelagoSession reporting;
    private int state = Connected;

    public string UserName { get; }
    public string Seed { get; private set; }
    public string[] Tags { get; set; }
    public ArchipelagoSession Session => session;

    public event Action<ReadOnlyCollection<ItemInfo>, int> ItemsReceived;
    public event Action<LogMessage> MessageReceived;
    public event Action<ArchipelagoSession> Reconnected;

    public ArchipelagoConnection(string hostName, string gameName, Version protocolVersion, string userName, string password)
    {
      this.hostName = hostName;
      this.gameName = gameName;
      this.protocolVersion = protocolVersion;
      this.password = password;
      UserName = userName;
    }

    public LoginResult Open()
    {
      var loginResult = Login(out var newSession);
      if (loginResult.Successful)
      {
        session = newSession;
        Seed = newSession.RoomState.Seed;
      }
      else
        Release(newSession);

      return loginResult;
    }

    public void Watch()
    {
      Watch(session);
    }

    //Async sends only, the blocking ones never return once the socket has died
    public void Send(Action<ArchipelagoSession> send)
    {
      var current = session;
      if (current != null && current.Socket.Connected)
        send(current);
    }

    public void Close()
    {
      Interlocked.Exchange(ref state, Stopped);
      Release(session);
    }

    public static string Describe(LoginResult loginResult)
    {
      return string.Join(", ", (loginResult as LoginFailure)?.Errors ?? new string[0]);
    }

    //A session can't be reopened once its socket is gone, so every login gets a new one
    private LoginResult Login(out ArchipelagoSession newSession)
    {
      var created = ArchipelagoSessionFactory.CreateSession(hostName);
      newSession = created;
      ReportItems(created);
      created.MessageLog.OnMessageReceived += OnMessageReceived;

      //Not TryConnectAndLogin, which can hang forever with the server down
      var connect = created.ConnectAsync();
      if (!Finished(connect))
      {
        //The socket can still open after it was given up on
        created.Socket.SocketOpened += () => Release(created);
        return new LoginFailure("Could not reach the server.");
      }

      if (Seed != null && connect.Result.SeedName != Seed)
        return DifferentMultiworld;

      //LoginAsync sends with a blocking call, which never returns if the socket died first
      var login = Task.Run(() => created.LoginAsync(gameName, UserName, ItemsHandlingFlags.AllItems, version: protocolVersion, tags: Tags, password: password, requestSlotData: true));
      return Finished(login) ? login.Result : new LoginFailure("Connection timed out.");
    }

    private static bool Finished(Task task)
    {
      try
      {
        task.Wait(TimeSpan.FromSeconds(5));
      }
      catch (AggregateException) { }

      return task.Status == TaskStatus.RanToCompletion;
    }

    private static string Refusal(LoginResult loginResult)
    {
      if (loginResult == DifferentMultiworld)
        return Describe(loginResult);

      if (loginResult is LoginFailure failure && failure.ErrorCodes.Length > 0)
        return $"The Archipelago server refused the connection: {Describe(loginResult)}";

      return null;
    }

    //The items from before a login come right behind its Connected packet, anything after that is new
    private void ReportItems(ArchipelagoSession reported)
    {
      var afterConnected = false;
      var known = 0;

      Volatile.Write(ref reporting, reported);
      reported.Socket.PacketReceived += packet =>
      {
        var first = afterConnected;
        afterConnected = packet is ConnectedPacket;
        if (Volatile.Read(ref reporting) != reported || !(first || packet is ReceivedItemsPacket))
          return;

        var items = reported.Items.AllItemsReceived;
        if (first)
          known = items.Count;

        ItemsReceived?.Invoke(items, known);
        known = Math.Max(known, items.Count);
      };
    }

    private void Watch(ArchipelagoSession watched)
    {
      watched.Socket.ErrorReceived += OnErrorReceived;
      watched.Socket.SocketClosed += OnSocketClosed;

      if (!watched.Socket.Connected)
        Reconnect();
    }

    private void Release(ArchipelagoSession old)
    {
      if (old == null)
        return;

      Interlocked.CompareExchange(ref reporting, null, old);
      old.MessageLog.OnMessageReceived -= OnMessageReceived;
      old.Socket.ErrorReceived -= OnErrorReceived;
      old.Socket.SocketClosed -= OnSocketClosed;

      if (old.Socket.Connected)
        Task.Run(() => old.Socket.DisconnectAsync().Wait());
    }

    private void OnMessageReceived(LogMessage message)
    {
      MessageReceived?.Invoke(message);
    }

    private void OnErrorReceived(Exception e, string message)
    {
      ArchipelagoPlugin.BepinLogger.LogError(e);

      //A server that just vanishes only shows up here, SocketClosed needs it to say goodbye
      if (session.Socket.Connected)
        ArchipelagoConsole.LogMessage(message);
      else
        Reconnect();
    }

    private void OnSocketClosed(string reason)
    {
      Reconnect();
    }

    private void Reconnect()
    {
      if (Interlocked.CompareExchange(ref state, Reconnecting, Connected) != Connected)
        return;

      ArchipelagoConsole.LogMessage("Connection to Archipelago lost.  Reconnecting...");

      //Own thread, since the login and the data storage read both block
      new Thread(ReconnectLoop) { IsBackground = true }.Start();
    }

    private void ReconnectLoop()
    {
      Release(session);

      var delay = 1000;
      while (Volatile.Read(ref state) == Reconnecting && !TryReconnect())
      {
        Thread.Sleep(delay);
        delay = Math.Min(delay * 2, 30000);
      }
    }

    //True once there's nothing left to try
    private bool TryReconnect()
    {
      ArchipelagoSession newSession = null;
      try
      {
        var loginResult = Login(out newSession);
        if (!loginResult.Successful)
        {
          Release(newSession);

          var refusal = Refusal(loginResult);
          if (refusal == null)
          {
            ArchipelagoPlugin.BepinLogger.LogInfo($"Reconnect failed: {Describe(loginResult)}");
            return false;
          }

          Interlocked.Exchange(ref state, Stopped);
          ArchipelagoConsole.LogMessage($"{refusal}  Return to the main menu to connect again.");
          return true;
        }

        session = newSession;
        if (Volatile.Read(ref state) != Reconnecting)
        {
          Release(newSession);
          return true;
        }

        Reconnected?.Invoke(newSession);

        if (Interlocked.CompareExchange(ref state, Connected, Reconnecting) != Reconnecting)
        {
          Release(newSession);
          return true;
        }

        Watch(newSession);
        return true;
      }
      catch (Exception e)
      {
        ArchipelagoPlugin.BepinLogger.LogInfo($"Reconnect failed: {e.Message}");
        Release(newSession);
        return false;
      }
    }
  }
}
