using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Bunject.Archipelago.UI;
using System;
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

    public event Action<ReceivedItemsHelper> ItemReceived;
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
      var created = ArchipelagoSessionFactory.CreateSession(hostName);
      created.Items.ItemReceived += OnItemReceived;
      created.MessageLog.OnMessageReceived += OnMessageReceived;

      var loginResult = created.TryConnectAndLogin(gameName, UserName, ItemsHandlingFlags.AllItems, version: protocolVersion, password: password, requestSlotData: true);
      if (loginResult.Successful)
      {
        session = created;
        Seed = created.RoomState.Seed;
      }
      else
        Release(created);

      return loginResult;
    }

    public void Watch()
    {
      session.Socket.ErrorReceived += OnErrorReceived;
      session.Socket.SocketClosed += OnSocketClosed;
    }

    public void Close()
    {
      Release(session);
      session = null;
    }

    private void Release(ArchipelagoSession old)
    {
      if (old == null)
        return;

      old.Items.ItemReceived -= OnItemReceived;
      old.MessageLog.OnMessageReceived -= OnMessageReceived;
      old.Socket.ErrorReceived -= OnErrorReceived;
      old.Socket.SocketClosed -= OnSocketClosed;

      if (old.Socket.Connected)
        Task.Run(() => old.Socket.DisconnectAsync().Wait());
    }

    private void OnItemReceived(ReceivedItemsHelper items)
    {
      ItemReceived?.Invoke(items);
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
      session = null;
    }
  }
}
