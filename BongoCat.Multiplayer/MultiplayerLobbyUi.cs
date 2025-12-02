using System.Collections;
using BongoCat.Localizer;
using IroxGames.StoreFronts.Steam;
using Steamworks;
using TMPro;
using UnityEngine;

namespace BongoCat.Multiplayer;

public class MultiplayerLobbyUi : MonoBehaviour
{
	[SerializeField]
	private GameObject _lobbyHeader;

	[SerializeField]
	private TMP_Text _headerText;

	[SerializeField]
	private GameObject _createLobbyButton;

	[SerializeField]
	private GameObject _leaveLobbyButton;

	[SerializeField]
	private GameObject _offlineWarning;

	[SerializeField]
	private LobbyIdDisplay _lobbyIdDisplay;

	[SerializeField]
	private LobbyIdJoin _lobbyIdJoin;

	private const string LOBBY_HEADER_LOCA_KEY = "LobbyHeader";

	private IEnumerator Start()
	{
		MultiplayerLobby.Instance.EnteredLobby += OnLobbyEntered;
		MultiplayerLobby.Instance.LeftLobby += OnLobbyLeft;
		MultiplayerLobby.Instance.SteamDisconnected += OnLostConnection;
		MultiplayerLobby.Instance.SteamReconnected += OnReconnected;
		MultiplayerLobby.Instance.LobbyMemberChange += OnLobbyMemberChange;
		MultiplayerLobby.Instance.LobbyDataUpdate += OnLobbyDataUpdate;
		yield return new WaitUntil(() => SteamManager.Initialized);
		bool isOnline = SteamUser.BLoggedOn();
		_createLobbyButton.SetActive(isOnline);
		_offlineWarning.SetActive(!isOnline);
		_leaveLobbyButton.SetActive(value: false);
	}

	private void OnLobbyEntered()
	{
		_createLobbyButton.SetActive(value: false);
		_lobbyIdDisplay.SetLobbyId(MultiplayerLobby.Instance.LobbyId);
		_lobbyIdDisplay.gameObject.SetActive(value: true);
		_lobbyIdJoin.gameObject.SetActive(value: false);
		_leaveLobbyButton.SetActive(value: true);
		ShowLobbyHeader();
	}

	private void OnLobbyLeft()
	{
		_lobbyIdDisplay.gameObject.SetActive(value: false);
		_leaveLobbyButton.SetActive(value: false);
		_createLobbyButton.SetActive(value: true);
		_lobbyIdJoin.gameObject.SetActive(value: true);
		PlayerInviteHandler.Instance.UpdateFriendListStatus();
		_lobbyHeader.SetActive(value: false);
	}

	private void OnLostConnection()
	{
		_lobbyHeader.SetActive(value: false);
		_createLobbyButton.SetActive(value: false);
		_offlineWarning.SetActive(value: true);
	}

	private void OnReconnected()
	{
		_createLobbyButton.SetActive(value: true);
		_offlineWarning.SetActive(value: false);
	}

	private void OnLobbyMemberChange()
	{
		PlayerInviteHandler.Instance.UpdateFriendListStatus();
		_leaveLobbyButton.transform.SetAsFirstSibling();
		_lobbyIdDisplay.transform.SetAsFirstSibling();
		ShowLobbyHeader();
	}

	private void ShowLobbyHeader()
	{
		if (MultiplayerLobby.Instance.IsInLobby)
		{
			_headerText.text = string.Format("{0} ({1}/{2})", Loca.Instance.Get("LobbyHeader"), MultiplayerLobby.Instance.GetNumMembersInLobby(), 250);
			_lobbyHeader.transform.SetAsFirstSibling();
			_lobbyHeader.SetActive(value: true);
		}
	}

	private void OnLobbyDataUpdate()
	{
		_leaveLobbyButton.transform.SetAsFirstSibling();
		_lobbyIdDisplay.transform.SetAsFirstSibling();
		ShowLobbyHeader();
	}
}
