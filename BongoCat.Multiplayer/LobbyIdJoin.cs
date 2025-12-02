using System.Collections;
using Steam;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BongoCat.Multiplayer;

public class LobbyIdJoin : MonoBehaviour
{
	[SerializeField]
	private Button _joinButton;

	[SerializeField]
	private TMP_InputField _inputField;

	private string _currentLobbyCodeInput;

	private CSteamID _lobbyId;

	private Callback<LobbyDataUpdate_t> _lobbyDataCallback;

	private Coroutine _validationRoutine;

	[SerializeField]
	private SpecialLobbyCodeReferencer _specialLobbyCodeReferencer;

	private void Awake()
	{
		_lobbyDataCallback = Callback<LobbyDataUpdate_t>.Create(OnLobbyDataUpdate);
	}

	private void OnLobbyDataUpdate(LobbyDataUpdate_t lobbyDataUpdate)
	{
		_joinButton.interactable = false;
		if (base.gameObject.activeInHierarchy && lobbyDataUpdate.m_bSuccess != 0 && SteamMatchmaking.GetNumLobbyMembers(new CSteamID(lobbyDataUpdate.m_ulSteamIDLobby)) != 0)
		{
			bool lobbyIsValid = _lobbyId.m_SteamID == lobbyDataUpdate.m_ulSteamIDLobby;
			_joinButton.interactable = lobbyIsValid || _specialLobbyCodeReferencer.IsSpecialLobbyCode(_currentLobbyCodeInput);
			if (!lobbyIsValid && _validationRoutine != null)
			{
				StopCoroutine(_validationRoutine);
				_validationRoutine = null;
			}
		}
	}

	private IEnumerator ValidateLobbyIdRoutine()
	{
		WaitForSeconds waitForOneSecond = new WaitForSeconds(1f);
		while (_lobbyId.IsValid() && _lobbyId.IsLobby())
		{
			SteamMatchmaking.RequestLobbyData(_lobbyId);
			yield return waitForOneSecond;
		}
		_validationRoutine = null;
	}

	public void OnValueChanged(string val)
	{
		if (!string.IsNullOrWhiteSpace(val))
		{
			_joinButton.interactable = false;
			_currentLobbyCodeInput = val.Trim().ToLower();
			if (_specialLobbyCodeReferencer.IsSpecialLobbyCode(_currentLobbyCodeInput))
			{
				_joinButton.interactable = true;
			}
			ulong convertedId = BaseConverter.DecodeFromBase59(val.Trim());
			_lobbyId = new CSteamID(convertedId);
			if (_lobbyId.IsValid() && _lobbyId.IsLobby())
			{
				_validationRoutine = StartCoroutine(ValidateLobbyIdRoutine());
			}
		}
	}

	public void JoinLobby()
	{
		if (_specialLobbyCodeReferencer.IsSpecialLobbyCode(_currentLobbyCodeInput))
		{
			foreach (int itemId in _specialLobbyCodeReferencer.GetItemIds(_currentLobbyCodeInput))
			{
				PromoItemChecker.Instance.GrantPromoItem(itemId);
			}
			_joinButton.interactable = false;
		}
		else if (_lobbyId.IsValid() && _lobbyId.IsLobby())
		{
			SteamMatchmaking.JoinLobby(_lobbyId);
			if (_validationRoutine != null)
			{
				StopCoroutine(_validationRoutine);
			}
			_validationRoutine = null;
			_inputField.text = string.Empty;
			_lobbyId = CSteamID.Nil;
			_joinButton.interactable = false;
		}
	}

	private void OnDisable()
	{
		if (_validationRoutine != null)
		{
			StopCoroutine(_validationRoutine);
			_validationRoutine = null;
		}
		_inputField.text = string.Empty;
		_lobbyId = CSteamID.Nil;
		_joinButton.interactable = false;
	}
}
