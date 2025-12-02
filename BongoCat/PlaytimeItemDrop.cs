using System.Collections;
using System.Threading;
using IroxGames.StoreFronts.Steam;
using Steamworks;
using UnityEngine;

namespace BongoCat;

public class PlaytimeItemDrop : MonoBehaviour
{
	[SerializeField]
	private ErrorMessage _serverLostError;

	private Callback<SteamInventoryResultReady_t> _t;

	private SteamInventoryResult_t _resultHandle;

	private Timer _timer;

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => SteamManager.s_EverInitialized);
		_resultHandle = SteamInventoryResult_t.Invalid;
		_t = Callback<SteamInventoryResultReady_t>.Create(InventoryResultReady);
		int chestItemId = SteamItemIdReference.Instance.ChestGenerator;
		_timer = new Timer(delegate
		{
			if (CatInventory.Instance.ChestToken.m_unQuantity < 10 || CatInventory.Instance.EmoteChestToken.m_unQuantity < 10)
			{
				TriggerItemDrop(chestItemId);
			}
		}, null, 60000, 60000);
	}

	private void OnDisable()
	{
		CleanupHandle();
		_timer?.Dispose();
	}

	private void CleanupHandle()
	{
		if (SteamManager.s_EverInitialized && _resultHandle != SteamInventoryResult_t.Invalid)
		{
			SteamInventory.DestroyResult(_resultHandle);
			_resultHandle = SteamInventoryResult_t.Invalid;
		}
	}

	private void InventoryResultReady(SteamInventoryResultReady_t result)
	{
		if (_resultHandle == SteamInventoryResult_t.Invalid || _resultHandle != result.m_handle)
		{
			return;
		}
		EResult status = SteamInventory.GetResultStatus(result.m_handle);
		if (status != EResult.k_EResultOK)
		{
			Debug.Log("PlaytimeItemDrop | " + _resultHandle.m_SteamInventoryResult + " " + status.ToString("G"));
			ErrorMessageHandler.Instance.SetErrorMessage(_serverLostError, leftButtonAction: Application.Quit, rightButtonAction: ErrorMessageHandler.Instance.CloseErrorPopup);
			return;
		}
		uint outItemsArraySize = 0u;
		if (!SteamInventory.GetResultItems(_resultHandle, null, ref outItemsArraySize) || outItemsArraySize == 0)
		{
			CleanupHandle();
			return;
		}
		SteamItemDetails_t[] steamItemDetails = new SteamItemDetails_t[outItemsArraySize];
		SteamInventory.GetResultItems(_resultHandle, steamItemDetails, ref outItemsArraySize);
		SteamItemDetails_t[] array = steamItemDetails;
		foreach (SteamItemDetails_t itemDetail in array)
		{
			CatInventory.Instance.HandleItem(itemDetail, CatInventory.GetLastModifiedDateFromItem(_resultHandle, 0u, itemDetail), out var _);
		}
		CatInventory.Instance.UpdateVisuals();
		CleanupHandle();
	}

	private void TriggerItemDrop(int itemId)
	{
		if (!SteamManager.ShuttingDown)
		{
			CleanupHandle();
			SteamInventory.TriggerItemDrop(out _resultHandle, new SteamItemDef_t(itemId));
		}
	}
}
