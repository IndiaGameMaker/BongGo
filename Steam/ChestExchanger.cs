using System;
using System.Collections;
using BongoCat;
using IroxGames.StoreFronts.Steam;
using Steamworks;
using UnityEngine;

namespace Steam;

public class ChestExchanger : MonoBehaviour
{
	private Callback<SteamInventoryResultReady_t> _t;

	private SteamInventoryResult_t _resultHandle;

	private Action<(SteamItem, bool)> _onItemUpdated;

	public static bool IsExchanging;

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => SteamManager.s_EverInitialized);
		_resultHandle = SteamInventoryResult_t.Invalid;
		_t = Callback<SteamInventoryResultReady_t>.Create(InventoryResultReady);
	}

	private void InventoryResultReady(SteamInventoryResultReady_t result)
	{
		if (_resultHandle == SteamInventoryResult_t.Invalid)
		{
			return;
		}
		if (_resultHandle != result.m_handle)
		{
			Debug.Log($"ChestExchanger | Skipped result handle {result.m_handle.m_SteamInventoryResult} did not match my {_resultHandle.m_SteamInventoryResult}");
			return;
		}
		IsExchanging = false;
		EResult status = SteamInventory.GetResultStatus(result.m_handle);
		Debug.Log("ChestExchanger | " + _resultHandle.m_SteamInventoryResult + " " + status.ToString("G"));
		if (status != EResult.k_EResultOK)
		{
			Debug.Log($"ChestExchanger | Result status is {status}");
			_onItemUpdated?.Invoke((null, false));
			CleanupHandle();
			return;
		}
		uint outItemsArraySize = 0u;
		if (!SteamInventory.GetResultItems(_resultHandle, null, ref outItemsArraySize) || outItemsArraySize == 0)
		{
			Debug.Log("ChestExchanger | Array size <= 0: " + outItemsArraySize);
			_onItemUpdated?.Invoke((null, false));
			CatInventory.Instance.UpdateVisuals();
			CleanupHandle();
			return;
		}
		SteamItemDetails_t[] steamItemDetails = new SteamItemDetails_t[outItemsArraySize];
		SteamInventory.GetResultItems(_resultHandle, steamItemDetails, ref outItemsArraySize);
		if (steamItemDetails.Length == 6)
		{
			for (uint j = 3u; j < steamItemDetails.Length; j++)
			{
				bool isNew3;
				SteamItem steamItem3 = CatInventory.Instance.HandleItem(steamItemDetails[j], CatInventory.GetLastModifiedDateFromItem(_resultHandle, j, steamItemDetails[j]), out isNew3);
				if (steamItemDetails[j].m_itemId == CatInventory.Instance.AchievementToken.m_itemId || steamItemDetails[j].m_itemId == CatInventory.Instance.ManualToken.m_itemId || steamItemDetails[j].m_itemId == CatInventory.Instance.ChestToken.m_itemId || steamItemDetails[j].m_itemId == CatInventory.Instance.EmoteChestToken.m_itemId)
				{
					continue;
				}
				string collabTag = SteamItemIdReference.Instance.GetCollabChestTagFromId(steamItemDetails[j].m_iDefinition.m_SteamItemDef);
				if (!string.IsNullOrEmpty(collabTag))
				{
					if (CatInventory.Instance.GetCollabToken(collabTag).m_iDefinition.m_SteamItemDef == SteamItemIdReference.Instance.GetCollabTokenIdFromTag(collabTag))
					{
						CleanupHandle();
						OpenCollabChest(collabTag, steamItemDetails[j]);
					}
					else
					{
						CleanupHandle();
						OpenFallbackChest(collabTag, steamItemDetails[j]);
					}
					return;
				}
				_onItemUpdated?.Invoke((steamItem3, isNew3));
			}
		}
		else if (steamItemDetails.Length == 4)
		{
			for (uint i = 2u; i < steamItemDetails.Length; i++)
			{
				bool isNew2;
				SteamItem steamItem2 = CatInventory.Instance.HandleItem(steamItemDetails[i], CatInventory.GetLastModifiedDateFromItem(_resultHandle, i, steamItemDetails[i]), out isNew2);
				if (string.IsNullOrEmpty(SteamItemIdReference.Instance.GetCollabTokenTagFromId(steamItemDetails[i].m_iDefinition.m_SteamItemDef)))
				{
					_onItemUpdated?.Invoke((steamItem2, isNew2));
				}
			}
		}
		else if (steamItemDetails.Length == 2)
		{
			bool isNew;
			SteamItem steamItem = CatInventory.Instance.HandleItem(steamItemDetails[1], CatInventory.GetLastModifiedDateFromItem(_resultHandle, 1u, steamItemDetails[1]), out isNew);
			_onItemUpdated?.Invoke((steamItem, isNew));
		}
		CatInventory.Instance.UpdateVisuals();
		CleanupHandle();
	}

	private void CleanupHandle()
	{
		if (SteamManager.s_EverInitialized && _resultHandle != SteamInventoryResult_t.Invalid)
		{
			SteamInventory.DestroyResult(_resultHandle);
			_resultHandle = SteamInventoryResult_t.Invalid;
		}
	}

	private void OnDisable()
	{
		CleanupHandle();
	}

	public void OpenChest(Action<(SteamItem, bool)> callback)
	{
		if (!SteamManager.ShuttingDown)
		{
			_onItemUpdated = (Action<(SteamItem, bool)>)Delegate.Combine(_onItemUpdated, new Action<(SteamItem, bool)>(Call));
			CleanupHandle();
			StartCoroutine(ExchangeWhenReady(delegate
			{
				SteamInventory.ExchangeItems(out _resultHandle, new SteamItemDef_t[1]
				{
					new SteamItemDef_t(SteamItemIdReference.Instance.ChestExchange)
				}, new uint[1] { 1u }, 1u, new SteamItemInstanceID_t[3]
				{
					CatInventory.Instance.ChestToken.m_itemId,
					CatInventory.Instance.AchievementToken.m_itemId,
					CatInventory.Instance.ManualToken.m_itemId
				}, new uint[3] { 1u, 1u, 1u }, 3u);
			}));
		}
		void Call((SteamItem, bool) tuple)
		{
			if (tuple.Item1 != null)
			{
				Debug.Log("ChestExchanger | Item dropped: " + tuple.Item1.SteamItemDefId + " " + tuple.Item1.ItemName);
				CatInventory.Instance.RestartRoutine();
			}
			else
			{
				Debug.Log("ChestExchanger | Item null");
			}
			callback?.Invoke(tuple);
			_onItemUpdated = (Action<(SteamItem, bool)>)Delegate.Remove(_onItemUpdated, new Action<(SteamItem, bool)>(Call));
		}
	}

	private IEnumerator ExchangeWhenReady(Action exchangeAction)
	{
		yield return new WaitUntil(() => !IsExchanging && CatInventory.Instance.AchievementToken.m_unQuantity > 0 && CatInventory.Instance.ManualToken.m_unQuantity > 0);
		IsExchanging = true;
		exchangeAction?.Invoke();
	}

	public void OpenEmoteChest(Action<(SteamItem, bool)> callback)
	{
		if (!SteamManager.ShuttingDown)
		{
			_onItemUpdated = (Action<(SteamItem, bool)>)Delegate.Combine(_onItemUpdated, new Action<(SteamItem, bool)>(Call));
			CleanupHandle();
			StartCoroutine(ExchangeWhenReady(delegate
			{
				SteamInventory.ExchangeItems(out _resultHandle, new SteamItemDef_t[1]
				{
					new SteamItemDef_t(SteamItemIdReference.Instance.EmoteChestExchange)
				}, new uint[1] { 1u }, 1u, new SteamItemInstanceID_t[3]
				{
					CatInventory.Instance.EmoteChestToken.m_itemId,
					CatInventory.Instance.AchievementToken.m_itemId,
					CatInventory.Instance.ManualToken.m_itemId
				}, new uint[3] { 1u, 1u, 1u }, 3u);
			}));
		}
		void Call((SteamItem, bool) tuple)
		{
			if (tuple.Item1 != null)
			{
				Debug.Log("EmoteChestExchanger | Item dropped: " + tuple.Item1.SteamItemDefId + " " + tuple.Item1.ItemName);
				CatInventory.Instance.RestartRoutine();
			}
			else
			{
				Debug.Log("EmoteChestExchanger | Item null");
			}
			callback?.Invoke(tuple);
			_onItemUpdated = (Action<(SteamItem, bool)>)Delegate.Remove(_onItemUpdated, new Action<(SteamItem, bool)>(Call));
		}
	}

	private void OpenCollabChest(string collabKey, SteamItemDetails_t chest)
	{
		if (!SteamManager.ShuttingDown)
		{
			int exchangeItemId = SteamItemIdReference.Instance.GetCollabExchangeFromTag(collabKey);
			SteamItemInstanceID_t collabToken = CatInventory.Instance.GetCollabToken(collabKey).m_itemId;
			CleanupHandle();
			StartCoroutine(ExchangeWhenReady(delegate
			{
				SteamInventory.ExchangeItems(out _resultHandle, new SteamItemDef_t[1]
				{
					new SteamItemDef_t(exchangeItemId)
				}, new uint[1] { 1u }, 1u, new SteamItemInstanceID_t[2] { collabToken, chest.m_itemId }, new uint[2] { 1u, 1u }, 2u);
			}));
		}
	}

	private void OpenFallbackChest(string collabKey, SteamItemDetails_t chest)
	{
		if (!SteamManager.ShuttingDown)
		{
			int exchangeItemId = SteamItemIdReference.Instance.GetCollabFallbackExchangeFromTag(collabKey);
			CleanupHandle();
			StartCoroutine(ExchangeWhenReady(delegate
			{
				SteamInventory.ExchangeItems(out _resultHandle, new SteamItemDef_t[1]
				{
					new SteamItemDef_t(exchangeItemId)
				}, new uint[1] { 1u }, 1u, new SteamItemInstanceID_t[1] { chest.m_itemId }, new uint[1] { 1u }, 1u);
			}));
		}
	}
}
