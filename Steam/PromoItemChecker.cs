using System;
using System.Collections;
using System.Collections.Generic;
using BongoCat;
using BongoCat.Multiplayer;
using IroxGames.StoreFronts.Steam;
using Steamworks;
using UnityEngine;

namespace Steam;

public class PromoItemChecker : MonoBehaviour
{
	public static PromoItemChecker Instance;

	private bool _grantedDiscordItem;

	private Callback<SteamInventoryResultReady_t> _t;

	private SteamInventoryResult_t _resultHandle;

	private Callback<SteamInventoryResultReady_t> _godpackExchangeCallback;

	private SteamInventoryResult_t _godpackExchangeResultHandle;

	private Action<SteamItem> _onItemUpdated;

	[SerializeField]
	private NewItemPopup _newItemPopup;

	[SerializeField]
	private GameObject _discordChest;

	[SerializeField]
	private GameObject _followChest;

	public const int FOLLOW_ITEM_ID = 335;

	public const int DISCORD_ITEM_ID = 336;

	public bool IsInitialized;

	private void Awake()
	{
		Instance = this;
	}

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => SteamManager.s_EverInitialized);
		_resultHandle = SteamInventoryResult_t.Invalid;
		_t = Callback<SteamInventoryResultReady_t>.Create(InventoryResultReady);
		_godpackExchangeResultHandle = SteamInventoryResult_t.Invalid;
		_godpackExchangeCallback = Callback<SteamInventoryResultReady_t>.Create(OnGodPackExchangeResult);
		yield return new WaitUntil(() => CatInventory.Instance.WasLoadedFromSteam);
		IsInitialized = true;
		Debug.Log("PromoItemChecker | IsInitialized: true");
		yield return new WaitUntil(() => CatInventory.Instance.Items.Count > 0);
		if (CatInventory.Instance.Items.Exists((SteamItem item) => item.ItemAmount > 0 && item.SteamItemDefId == 336))
		{
			_grantedDiscordItem = true;
			_discordChest.SetActive(value: false);
		}
		else
		{
			_grantedDiscordItem = false;
			_discordChest.SetActive(value: true);
		}
		if (CatInventory.Instance.Items.Exists((SteamItem item) => item.ItemAmount > 0 && item.SteamItemDefId == 335))
		{
			_followChest.SetActive(value: false);
		}
		else
		{
			_followChest.SetActive(value: true);
		}
		StartCoroutine(GrantPromoItemsRoutine());
		StartCoroutine(CheckForCollabTokensRoutine());
	}

	private IEnumerator GrantPromoItemsRoutine()
	{
		WaitForSeconds waitForTwoMinutes = new WaitForSeconds(120f);
		while (true)
		{
			if (_resultHandle != SteamInventoryResult_t.Invalid)
			{
				CleanupHandle();
			}
			SteamInventory.GrantPromoItems(out _resultHandle);
			yield return waitForTwoMinutes;
		}
	}

	private void OnDisable()
	{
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

	public void GrantDiscordItem()
	{
		if (!_grantedDiscordItem)
		{
			_grantedDiscordItem = true;
			StartCoroutine(AddPromoItemRoutine(336, 3f));
		}
	}

	public void GrantPromoItem(int itemId)
	{
		StartCoroutine(AddPromoItemRoutine(itemId));
	}

	public void GrantPromoItemDelayed(int itemId, float delay)
	{
		StartCoroutine(AddPromoItemRoutine(itemId, delay));
	}

	private IEnumerator AddPromoItemRoutine(int itemId, float delay = 0f)
	{
		yield return new WaitUntil(() => SteamManager.s_EverInitialized);
		yield return new WaitForSeconds(delay);
		TriggerItemDrop(itemId, delegate(SteamItem item)
		{
			if (item == null)
			{
				Debug.Log("PromoItemChecker | Promo Item null this should not happen");
			}
			else
			{
				_newItemPopup?.ShowPopup(item, item.InstanceIds != null && item.InstanceIds.Count > 1);
				SteamMultiplayer.Instance.SendReceivedItem(item.SteamItemDefId);
			}
		});
	}

	private void InventoryResultReady(SteamInventoryResultReady_t result)
	{
		if (_resultHandle == SteamInventoryResult_t.Invalid)
		{
			return;
		}
		if (_resultHandle != result.m_handle)
		{
			Debug.Log($"PromoItemChecker | skipped result handle {result.m_handle.m_SteamInventoryResult} did not match my {_resultHandle.m_SteamInventoryResult}");
			return;
		}
		EResult status = SteamInventory.GetResultStatus(result.m_handle);
		Debug.Log("PromoItemChecker | " + _resultHandle.m_SteamInventoryResult + " " + status.ToString("G"));
		if (status != EResult.k_EResultOK)
		{
			CleanupHandle();
			return;
		}
		uint outItemsArraySize = 0u;
		if (!SteamInventory.GetResultItems(_resultHandle, null, ref outItemsArraySize) || outItemsArraySize == 0)
		{
			Debug.Log("PromoItemChecker | Array size <= 0: " + outItemsArraySize);
			_onItemUpdated?.Invoke(null);
			CleanupHandle();
		}
		else
		{
			SteamItemDetails_t[] steamItemDetails = new SteamItemDetails_t[outItemsArraySize];
			SteamInventory.GetResultItems(_resultHandle, steamItemDetails, ref outItemsArraySize);
			StartCoroutine(HandleItems(steamItemDetails));
		}
	}

	private void OnGodPackExchangeResult(SteamInventoryResultReady_t result)
	{
		if (_godpackExchangeResultHandle == SteamInventoryResult_t.Invalid)
		{
			return;
		}
		if (_godpackExchangeResultHandle != result.m_handle)
		{
			Debug.Log($"PromoItemChecker | skipped result handle {result.m_handle.m_SteamInventoryResult} did not match my {_godpackExchangeResultHandle.m_SteamInventoryResult}");
			return;
		}
		EResult status = SteamInventory.GetResultStatus(result.m_handle);
		Debug.Log("PromoItemChecker | " + _godpackExchangeResultHandle.m_SteamInventoryResult + " " + status.ToString("G"));
		if (status != EResult.k_EResultOK)
		{
			return;
		}
		uint outItemsArraySize = 0u;
		if (!SteamInventory.GetResultItems(_resultHandle, null, ref outItemsArraySize) || outItemsArraySize == 0)
		{
			Debug.Log("PromoItemChecker | Array size <= 0: " + outItemsArraySize);
			_onItemUpdated?.Invoke(null);
			CleanupHandle();
			return;
		}
		SteamItemDetails_t[] steamItemDetails = new SteamItemDetails_t[outItemsArraySize];
		SteamInventory.GetResultItems(_resultHandle, steamItemDetails, ref outItemsArraySize);
		SteamItemDetails_t[] godItems = new SteamItemDetails_t[outItemsArraySize - 1];
		for (int i = 0; i < outItemsArraySize - 1; i++)
		{
			godItems[i] = steamItemDetails[i + 1];
		}
		StartCoroutine(HandleItems(godItems));
	}

	private IEnumerator HandleItems(SteamItemDetails_t[] steamItemDetails)
	{
		WaitForSeconds waitForSeconds = new WaitForSeconds(3f);
		for (int i = 0; i < steamItemDetails.Length; i++)
		{
			if (SteamManager.ShuttingDown)
			{
				yield break;
			}
			if (!(steamItemDetails[i].m_itemId == SteamItemInstanceID_t.Invalid) && steamItemDetails[i].m_iDefinition.m_SteamItemDef != 0)
			{
				bool isNew;
				SteamItem steamItem = CatInventory.Instance.HandleItem(steamItemDetails[i], CatInventory.GetLastModifiedDateFromItem(_resultHandle, 0u, steamItemDetails[i]), out isNew);
				_onItemUpdated?.Invoke(steamItem);
				if (steamItem != null)
				{
					_newItemPopup?.ShowPopup(steamItem, steamItem.InstanceIds != null && steamItem.InstanceIds.Count > 1);
					yield return waitForSeconds;
				}
			}
		}
		CatInventory.Instance.UpdateVisuals();
		CleanupHandle();
	}

	private void TriggerItemDrop(int itemId, Action<SteamItem> callback)
	{
		_onItemUpdated = (Action<SteamItem>)Delegate.Combine(_onItemUpdated, new Action<SteamItem>(Call));
		if (!SteamManager.ShuttingDown)
		{
			if (_resultHandle != SteamInventoryResult_t.Invalid)
			{
				CleanupHandle();
			}
			SteamInventory.AddPromoItem(out _resultHandle, new SteamItemDef_t(itemId));
		}
		void Call(SteamItem item)
		{
			if (item != null)
			{
				Debug.Log("PromoItemChecker | Item dropped " + item.SteamItemDefId + " " + item.ItemName);
				CatInventory.Instance.RestartRoutine();
			}
			else
			{
				Debug.Log("PromoItemChecker | Item null");
			}
			callback?.Invoke(item);
			_onItemUpdated = (Action<SteamItem>)Delegate.Remove(_onItemUpdated, new Action<SteamItem>(Call));
		}
	}

	private IEnumerator CheckForCollabTokensRoutine()
	{
		List<SteamItemDef_t> promoItems = new List<SteamItemDef_t>();
		if (CatInventory.Instance.AchievementToken.m_iDefinition.m_SteamItemDef != 97)
		{
			promoItems.Add(new SteamItemDef_t(97));
		}
		if (CatInventory.Instance.ManualToken.m_iDefinition.m_SteamItemDef != 96)
		{
			promoItems.Add(new SteamItemDef_t(96));
		}
		foreach (string promoCollabName in SteamItemIdReference.Instance.GetCollabNames())
		{
			int collabTokenId = SteamItemIdReference.Instance.GetCollabTokenIdFromTag(promoCollabName);
			if (CatInventory.Instance.GetCollabToken(promoCollabName).m_iDefinition.m_SteamItemDef != collabTokenId)
			{
				promoItems.Add(new SteamItemDef_t(collabTokenId));
			}
		}
		if (promoItems.Count == 0)
		{
			yield break;
		}
		promoItems.AddRange(SteamItemIdReference.Instance.GetPromoTokens());
		WaitForSeconds waitForTwoMinutes = new WaitForSeconds(120f);
		while (!SteamManager.ShuttingDown)
		{
			if (_resultHandle != SteamInventoryResult_t.Invalid)
			{
				CleanupHandle();
			}
			SteamInventory.AddPromoItems(out _resultHandle, promoItems.ToArray(), (uint)promoItems.Count);
			yield return waitForTwoMinutes;
		}
	}
}
