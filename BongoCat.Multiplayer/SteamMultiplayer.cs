using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using BongoCat.Localizer;
using IroxGames.StoreFronts.Steam;
using Steamworks;
using UnityEngine;

namespace BongoCat.Multiplayer;

public class SteamMultiplayer : MonoBehaviour
{
	[SerializeField]
	private PlayerPrefsToggle _multiplayerPopups;

	public int TapsToSend;

	[SerializeField]
	private Transform _root;

	private Coroutine _sendTapsRoutine;

	private Coroutine _receiveMessagesRoutine;

	private Callback<LobbyDataUpdate_t> _lobbyDataUpdateCallback;

	private const string SPEECH_LOCA_KEY = "Meow";

	private Dictionary<string, string> _meowLocaDict;

	private const string HAT_ITEMSLOT_KEY = "hat";

	private const string SKIN_ITEMSLOT_KEY = "skin";

	public static SteamMultiplayer Instance;

	public const int k_nSteamNetworkingSend_Unreliable = 0;

	public const int k_nSteamNetworkingSend_NoNagle = 1;

	public const int k_nSteamNetworkingSend_UnreliableNoNagle = 1;

	public const int k_nSteamNetworkingSend_NoDelay = 4;

	public const int k_nSteamNetworkingSend_UnreliableNoDelay = 5;

	public const int k_nSteamNetworkingSend_Reliable = 8;

	public const int k_nSteamNetworkingSend_ReliableNoNagle = 9;

	public const int k_nSteamNetworkingSend_AutoRestartBrokenSession = 32;

	public Dictionary<string, string> MeowLocaDict
	{
		get
		{
			if (_meowLocaDict == null)
			{
				_meowLocaDict = Loca.Instance.GetAllTranslationsForKey("Meow");
			}
			return _meowLocaDict;
		}
	}

	public Transform Root => _root;

	private void Awake()
	{
		Instance = this;
	}

	private IEnumerator Start()
	{
		MultiplayerLobby.Instance.EnteredLobby += OnLobbyEntered;
		MultiplayerLobby.Instance.LeftLobby += OnLobbyLeft;
		yield return new WaitUntil(() => SteamManager.Initialized);
		_lobbyDataUpdateCallback = Callback<LobbyDataUpdate_t>.Create(OnLobbyDataUpdate);
	}

	private void OnDestroy()
	{
		MultiplayerLobby.Instance.EnteredLobby -= OnLobbyEntered;
		MultiplayerLobby.Instance.LeftLobby -= OnLobbyLeft;
	}

	private void OnLobbyDataUpdate(LobbyDataUpdate_t lobbyDataUpdate)
	{
		if (lobbyDataUpdate.m_bSuccess != 0 && lobbyDataUpdate.m_ulSteamIDLobby != lobbyDataUpdate.m_ulSteamIDMember)
		{
			CSteamID lobbyMemberId = new CSteamID(lobbyDataUpdate.m_ulSteamIDMember);
			MultiplayerLobby.Instance.GetMember(lobbyMemberId)?.FetchCosmetics(MultiplayerLobby.Instance.LobbyId);
		}
	}

	private void OnLobbyEntered()
	{
		_sendTapsRoutine = StartCoroutine(SendingTapsRoutine());
		_receiveMessagesRoutine = StartCoroutine(ReceiveMultiplayerMessagesRoutine());
	}

	private void OnLobbyLeft()
	{
		StopMessagingRoutines();
	}

	private void StopMessagingRoutines()
	{
		if (_sendTapsRoutine != null)
		{
			StopCoroutine(_sendTapsRoutine);
			_sendTapsRoutine = null;
		}
		if (_receiveMessagesRoutine != null)
		{
			StopCoroutine(_receiveMessagesRoutine);
			_receiveMessagesRoutine = null;
		}
	}

	private IEnumerator ReceiveMultiplayerMessagesRoutine()
	{
		while (true)
		{
			yield return null;
			ReadTaps();
			ReadSpeech();
			ReadEmote();
			ReadChestReady();
			ReadItemReceived();
		}
	}

	private void ReadOnChannel(int channel, Action<string, SteamNetworkingIdentity> onMessageReceived)
	{
		if (SteamManager.ShuttingDown)
		{
			return;
		}
		IntPtr[] messages = new IntPtr[15];
		SteamNetworkingMessages.ReceiveMessagesOnChannel(channel, messages, 15);
		IntPtr[] array = messages;
		foreach (IntPtr msgPtr in array)
		{
			if (!(msgPtr == IntPtr.Zero))
			{
				SteamNetworkingIdentity sender;
				string receivedMessage = GetMessage(msgPtr, out sender);
				onMessageReceived(receivedMessage, sender);
				SteamNetworkingMessage_t.Release(msgPtr);
			}
		}
	}

	private static string GetMessage(IntPtr msgPtr, out SteamNetworkingIdentity sender)
	{
		SteamNetworkingMessage_t networkingMessage = SteamNetworkingMessage_t.FromIntPtr(msgPtr);
		byte[] bytes = new byte[networkingMessage.m_cbSize];
		Marshal.Copy(networkingMessage.m_pData, bytes, 0, networkingMessage.m_cbSize);
		string @string = Encoding.UTF8.GetString(bytes);
		sender = networkingMessage.m_identityPeer;
		return @string;
	}

	private void ReadTaps()
	{
		ReadOnChannel(2, HandleTapsMessage);
		static void HandleTapsMessage(string message, SteamNetworkingIdentity sender)
		{
			LobbyMember lobbyMember = MultiplayerLobby.Instance.GetMember(sender.GetSteamID());
			if ((bool)lobbyMember && !lobbyMember.IsHidden && int.TryParse(message, out var amount) && lobbyMember.CatActivated)
			{
				lobbyMember.Cat.Tap(amount);
			}
		}
	}

	private void ReadSpeech()
	{
		ReadOnChannel(3, HandleSpeechMessage);
		void HandleSpeechMessage(string isoCodeMessage, SteamNetworkingIdentity sender)
		{
			if (!string.IsNullOrEmpty(isoCodeMessage))
			{
				LobbyMember lobbyMember = MultiplayerLobby.Instance.GetMember(sender.GetSteamID());
				if ((bool)lobbyMember && !lobbyMember.IsHidden && lobbyMember.CatActivated)
				{
					if (!MeowLocaDict.TryGetValue(isoCodeMessage, out var meowMessage))
					{
						meowMessage = Loca.Instance.Get("Meow");
					}
					lobbyMember.CatSpeech.ShowSpeech(meowMessage);
				}
			}
		}
	}

	private void ReadEmote()
	{
		if (SteamManager.ShuttingDown)
		{
			return;
		}
		IntPtr[] messages = new IntPtr[1];
		SteamNetworkingMessages.ReceiveMessagesOnChannel(6, messages, 1);
		IntPtr[] array = messages;
		foreach (IntPtr msgPtr in array)
		{
			if (msgPtr == IntPtr.Zero)
			{
				continue;
			}
			SteamNetworkingIdentity sender;
			string receivedMessage = GetMessage(msgPtr, out sender);
			if (!string.IsNullOrEmpty(receivedMessage))
			{
				LobbyMember lobbyMember = MultiplayerLobby.Instance.GetMember(sender.GetSteamID());
				if ((bool)lobbyMember && !lobbyMember.IsHidden)
				{
					lobbyMember.EmoteSpawner.SpawnMultiplayerEmote(receivedMessage);
				}
			}
			SteamNetworkingMessage_t.Release(msgPtr);
		}
	}

	private void ReadChestReady()
	{
		if (_multiplayerPopups.Value)
		{
			ReadOnChannel(4, HandleChestReadyMessage);
		}
		static void HandleChestReadyMessage(string message, SteamNetworkingIdentity sender)
		{
			if (!string.IsNullOrEmpty(message))
			{
				LobbyMember lobbyMember = MultiplayerLobby.Instance.GetMember(sender.GetSteamID());
				if ((bool)lobbyMember && !lobbyMember.IsHidden && int.TryParse(message, out var val))
				{
					lobbyMember.MultiplayerItemHandler.UpdateChestToggle(val == 1);
				}
			}
		}
	}

	private void ReadItemReceived()
	{
		if (_multiplayerPopups.Value)
		{
			ReadOnChannel(5, HandleItemReceivedMessage);
		}
		static void HandleItemReceivedMessage(string message, SteamNetworkingIdentity sender)
		{
			if (!string.IsNullOrEmpty(message))
			{
				LobbyMember lobbyMember = MultiplayerLobby.Instance.GetMember(sender.GetSteamID());
				if ((bool)lobbyMember && !lobbyMember.IsHidden && lobbyMember.CatActivated && int.TryParse(message, out var itemId))
				{
					lobbyMember.MultiplayerItemHandler.DisplayReceivedItem(itemId);
				}
			}
		}
	}

	public void SendChestReady(bool ready)
	{
		string message = (ready ? "1" : "0");
		SendMessageToLobby(message, reliable: true, 4);
	}

	public void SendReceivedItem(int itemId)
	{
		SendMessageToLobby(itemId.ToString(), reliable: true, 5);
	}

	public void SendSpeech()
	{
		SendMessageToLobby(Loca.Instance.GetCurrentLanguageIsoCode(), reliable: false, 3);
	}

	public void SendEmote(SteamItem emote)
	{
		SendMessageToLobby(emote.SteamItemDefId.ToString(), reliable: true, 6);
	}

	public void ClientEquippedCosmetic(string itemSlot, int itemId)
	{
		MultiplayerLobby.Instance.SetClientLobbyMemberData(itemSlot, itemId.ToString());
	}

	private void SendMessageToLobby(string message, bool reliable, int channel)
	{
		if (!MultiplayerLobby.Instance.IsInLobby || SteamManager.ShuttingDown)
		{
			return;
		}
		foreach (LobbyMember player in MultiplayerLobby.Instance.GetMembers())
		{
			if (!(player.SteamId == SteamUser.GetSteamID()))
			{
				SteamMultiplayerHelper.SendMessage(message, player.NetworkingIdentity, reliable, channel);
				_ = 1;
			}
		}
	}

	public void SetCosmeticsData()
	{
		if (CatCosmetics.Instance.EquippedItems.All((SteamItem i) => i.ItemSlot != "hat"))
		{
			MultiplayerLobby.Instance.SetClientLobbyMemberData("hat", "-1");
		}
		if (CatCosmetics.Instance.EquippedItems.All((SteamItem i) => i.ItemSlot != "skin"))
		{
			MultiplayerLobby.Instance.SetClientLobbyMemberData("skin", "-1");
			return;
		}
		foreach (SteamItem item in CatCosmetics.Instance.EquippedItems)
		{
			if (item.ItemSlot == "hat")
			{
				MultiplayerLobby.Instance.SetClientLobbyMemberData("hat", item.SteamItemDefId.ToString());
			}
			else if (item.ItemSlot == "skin")
			{
				MultiplayerLobby.Instance.SetClientLobbyMemberData("skin", item.SteamItemDefId.ToString());
			}
		}
	}

	private IEnumerator SendingTapsRoutine()
	{
		while (true)
		{
			yield return null;
			if (TapsToSend > 0)
			{
				SendMessageToLobby(TapsToSend.ToString(), reliable: false, 2);
				TapsToSend = 0;
			}
		}
	}

	private void OnApplicationQuit()
	{
		StopMessagingRoutines();
	}
}
