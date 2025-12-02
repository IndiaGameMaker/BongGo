using System.Collections;
using System.Collections.Generic;
using System.Linq;
using IroxGames.StoreFronts.Steam;
using Steamworks;
using UnityEngine;

namespace BongoCat.Multiplayer;

public class PlayerInviteHandler : MonoBehaviour
{
	[SerializeField]
	private FriendListEntry _playerEntryPrefab;

	[SerializeField]
	private Transform _friendsRoot;

	private Dictionary<ulong, FriendListEntry> _onlineFriends = new Dictionary<ulong, FriendListEntry>();

	private Callback<PersonaStateChange_t> _personaStateChangeCallback;

	private Callback<SteamServersConnected_t> _steamConnectedCallback;

	private Callback<SteamServersDisconnected_t> _steamDisconnectedCallback;

	public static PlayerInviteHandler Instance;

	private void Awake()
	{
		Instance = this;
	}

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => SteamManager.s_EverInitialized);
		_personaStateChangeCallback = Callback<PersonaStateChange_t>.Create(OnPersonaStateChange);
		_steamConnectedCallback = Callback<SteamServersConnected_t>.Create(OnSteamConnected);
		_steamDisconnectedCallback = Callback<SteamServersDisconnected_t>.Create(OnSteamDisconnected);
		CreateFriendsList();
		StartCoroutine(UpdateOnlineFriendsRoutine());
		MultiplayerLobby.Instance.EnteredLobby += UpdateFriendListStatus;
		MultiplayerLobby.Instance.LeftLobby += UpdateFriendListStatus;
	}

	private void CreateFriendsList()
	{
		StartCoroutine(CreateFriendListRoutine());
	}

	private IEnumerator CreateFriendListRoutine()
	{
		yield return new WaitUntil(SteamUser.BLoggedOn);
		yield return new WaitForSeconds(0.2f);
		int numFriends = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
		for (int i = 0; i < numFriends; i++)
		{
			CSteamID friend = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
			EPersonaState friendPersonaState = SteamFriends.GetFriendPersonaState(friend);
			if (friendPersonaState != 0 && friendPersonaState != EPersonaState.k_EPersonaStateInvisible && !_onlineFriends.ContainsKey(friend.m_SteamID))
			{
				CreateFriendListEntry(friend);
				SortFriendList();
			}
		}
	}

	private IEnumerator UpdateOnlineFriendsRoutine()
	{
		while (true)
		{
			yield return new WaitForSeconds(10f);
			if (SteamManager.ShuttingDown)
			{
				break;
			}
			UpdateFriendListStatus();
		}
	}

	private void OnPersonaStateChange(PersonaStateChange_t personaStateChange)
	{
		if (personaStateChange.m_ulSteamID == SteamUser.GetSteamID().m_SteamID)
		{
			return;
		}
		CSteamID friendId = new CSteamID(personaStateChange.m_ulSteamID);
		if (_onlineFriends.ContainsKey(personaStateChange.m_ulSteamID) && (bool)_onlineFriends[personaStateChange.m_ulSteamID])
		{
			if (SteamFriends.GetFriendPersonaState(friendId) == EPersonaState.k_EPersonaStateOffline)
			{
				Object.Destroy(_onlineFriends[friendId.m_SteamID]);
				_onlineFriends.Remove(friendId.m_SteamID);
			}
			else
			{
				_onlineFriends[friendId.m_SteamID].UpdateStatus();
			}
		}
		else if (personaStateChange.m_nChangeFlags != EPersonaChange.k_EPersonaChangeGoneOffline)
		{
			CreateFriendListEntry(friendId);
			SortFriendList();
		}
	}

	private void CreateFriendListEntry(CSteamID friendId)
	{
		if (!_onlineFriends.ContainsKey(friendId.m_SteamID) && SteamFriends.HasFriend(friendId, EFriendFlags.k_EFriendFlagImmediate))
		{
			SteamNetworkingIdentity identity = default(SteamNetworkingIdentity);
			identity.SetSteamID(friendId);
			FriendListEntry friendListEntry = Object.Instantiate(_playerEntryPrefab, _friendsRoot);
			friendListEntry.SetData(identity);
			_onlineFriends.Add(friendId.m_SteamID, friendListEntry);
			friendListEntry.UpdateStatus();
		}
	}

	public void UpdateFriendListStatus()
	{
		SyncFriendList();
		List<ulong> destroyedEntries = new List<ulong>();
		foreach (ulong key2 in _onlineFriends.Keys)
		{
			if (!_onlineFriends[key2])
			{
				destroyedEntries.Add(key2);
			}
			else
			{
				_onlineFriends[key2].UpdateStatus();
			}
		}
		foreach (ulong key in destroyedEntries)
		{
			_onlineFriends.Remove(key);
		}
		SortFriendList();
	}

	private void SyncFriendList()
	{
		if (_friendsRoot.childCount == _onlineFriends.Values.Count)
		{
			return;
		}
		List<GameObject> unknownGameObjects = new List<GameObject>();
		foreach (Transform child in _friendsRoot)
		{
			if ((bool)child.gameObject)
			{
				if (!child.gameObject.TryGetComponent<FriendListEntry>(out var friendListEntry))
				{
					unknownGameObjects.Add(child.gameObject);
				}
				else if (!_onlineFriends.ContainsKey(friendListEntry.PlayerSteamID.m_SteamID))
				{
					unknownGameObjects.Add(child.gameObject);
				}
			}
		}
		for (int i = 0; i < unknownGameObjects.Count; i++)
		{
			Object.Destroy(unknownGameObjects[i]);
		}
	}

	public void UpdatePlayerEntry(ulong friendId)
	{
		if (_onlineFriends.ContainsKey(friendId))
		{
			if (!_onlineFriends[friendId])
			{
				_onlineFriends.Remove(friendId);
				return;
			}
			_onlineFriends[friendId].UpdateStatus();
			SortFriendList();
		}
	}

	private void SortFriendList()
	{
		foreach (FriendListEntry friend2 in (from friend in _onlineFriends.Values.Where((FriendListEntry friend) => friend != null && (bool)friend.transform).ToList()
			orderby friend.PlayingBongoCat descending, friend.OnlineState, friend.PLayerName
			select friend).ToList())
		{
			if ((bool)friend2.transform)
			{
				friend2.transform.SetAsLastSibling();
			}
		}
	}

	private void OnSteamConnected(SteamServersConnected_t steamConnected)
	{
		CreateFriendsList();
	}

	private void OnSteamDisconnected(SteamServersDisconnected_t steamDisconnected)
	{
		foreach (FriendListEntry friend in _onlineFriends.Values)
		{
			if ((bool)friend && (bool)friend.gameObject)
			{
				Object.Destroy(friend.gameObject);
			}
		}
		_onlineFriends.Clear();
	}

	private void OnApplicationQuit()
	{
		_steamConnectedCallback?.Dispose();
		_steamConnectedCallback = null;
		_steamDisconnectedCallback?.Dispose();
		_steamDisconnectedCallback = null;
		_personaStateChangeCallback?.Dispose();
		_personaStateChangeCallback = null;
	}
}
