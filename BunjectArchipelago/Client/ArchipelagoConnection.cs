using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.Packets;
using Bunject.Archipelago.UI;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace Bunject.Archipelago.Client
{
  internal class ArchipelagoConnection
  {
    private readonly string hostName;
    private readonly string gameName;
    private readonly Version protocolVersion;
    private readonly string password;

    private ArchipelagoSession session;

    public string UserName { get; }
    public string Seed { get; private set; }
    public ArchipelagoSession Session => session;

    public event Action<ReadOnlyCollection<ItemInfo>, int> ItemsReceived;
    public event Action<LogMessage> MessageReceived;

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
      session.Socket.ErrorReceived += OnErrorReceived;
      session.Socket.SocketClosed += OnSocketClosed;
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
      Release(session);
    }

    public static string Describe(LoginResult loginResult)
    {
      return string.Join(", ", (loginResult as LoginFailure)?.Errors ?? new string[0]);
    }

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

      //LoginAsync sends with a blocking call, which never returns if the socket died first
      var login = Task.Run(() => created.LoginAsync(gameName, UserName, ItemsHandlingFlags.AllItems, version: protocolVersion, password: password, requestSlotData: true));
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

    //The items from before a login come right behind its Connected packet, anything after that is new
    private void ReportItems(ArchipelagoSession reported)
    {
      var afterConnected = false;
      var known = 0;

      reported.Socket.PacketReceived += packet =>
      {
        var first = afterConnected;
        afterConnected = packet is ConnectedPacket;
        if (!(first || packet is ReceivedItemsPacket))
          return;

        var items = reported.Items.AllItemsReceived;
        if (first)
          known = items.Count;

        ItemsReceived?.Invoke(items, known);
        known = Math.Max(known, items.Count);
      };
    }

    private void Release(ArchipelagoSession old)
    {
      if (old == null)
        return;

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
      ArchipelagoConsole.LogMessage(message);
    }

    private void OnSocketClosed(string reason)
    {
      ArchipelagoPlugin.BepinLogger.LogError($"Connection to Archipelago lost: {reason}");
    }
  }
}
