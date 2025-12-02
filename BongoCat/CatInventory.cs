using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using IroxGames.StoreFronts.Steam;
using Steam;
using Steamworks;
using UnityEngine;
using UnityEngine.UI;

namespace BongoCat;

public class CatInventory : MonoBehaviour
{
	public static CatInventory Instance;

	[SerializeField]
	private GameObject _seperator;

	[SerializeField]
	private GameObject _presetsSeparator;

	[SerializeField]
	private GameObject _emoteSeparator;

	[SerializeField]
	private List<Image> _duplicateExchangeBadges;

	[SerializeField]
	private QualityColors _qualityColors;

	[SerializeField]
	private EmoteDonut _emoteDonut;

	public bool IsInitialized;

	public bool WasLoadedFromSteam;

	private Callback<SteamInventoryResultReady_t> _t;

	private SteamInventoryResult_t _resultHandle;

	public List<SteamItem> Items = new List<SteamItem>();

	public List<ulong> _itemIdsOwned = new List<ulong>();

	private Coroutine _routine;

	public SteamItemDetails_t EmoteChestToken;

	public SteamItemDetails_t ChestToken;

	private SteamItemDetails_t _achievementToken;

	private SteamItemDetails_t _manualToken;

	private SteamItemDetails_t _godPackToken;

	private Dictionary<string, SteamItemDetails_t> _collabTokens = new Dictionary<string, SteamItemDetails_t>();

	private Dictionary<int, SteamItemDetails_t> _otherTokens = new Dictionary<int, SteamItemDetails_t>();

	[SerializeField]
	private ItemCollection _hatsCollection;

	[SerializeField]
	private ItemCollection _skinsCollection;

	[SerializeField]
	private ItemCollection _emoteCollection;

	private bool _useCollectionView;

	[SerializeField]
	private SteamItemIdReference _itemIdReference;

	public Action OnOtherTokenReceived;

	private bool _flaggedPremium;

	public Dictionary<int, SteamItemDetails_t> OtherTokens => _otherTokens;

	public SteamItemDetails_t GodPackToken => _godPackToken;

	public SteamItemDetails_t AchievementToken => _achievementToken;

	public SteamItemDetails_t ManualToken => _manualToken;

	private void Awake()
	{
		Instance = this;
		SteamItemIdReference.Instance = _itemIdReference;
	}

	private IEnumerator Start()
	{
		Shop.OnceEquippedItems = new HashSet<int>();
		yield return new WaitUntil(() => SteamManager.Initialized);
		_t = Callback<SteamInventoryResultReady_t>.Create(InventoryResultReady);
		yield return InstantiateItemsRoutine();
		IsInitialized = true;
		Debug.Log("CatInventory | IsInitialized: true");
		SteamInventory.GetAllItems(out _resultHandle);
		_routine = StartCoroutine(FetchAllItems());
	}

	private IEnumerator InstantiateItemsRoutine()
	{
		int itemsInstantiated = 0;
		foreach (int id in _itemIdReference.Ids)
		{
			SteamItem steamItem = new SteamItem(new SteamItemDef_t(id));
			if (!steamItem.Hidden && !steamItem.GameOnly)
			{
				Items.Add(steamItem);
				itemsInstantiated++;
				if (itemsInstantiated % 20 == 0)
				{
					yield return null;
				}
			}
		}
		_hatsCollection.CreateCollection("", Items.Where((SteamItem item) => item.ItemSlot == "hat").ToList(), isPartOfBongoDex: false);
		_skinsCollection.CreateCollection("", Items.Where((SteamItem item) => item.ItemSlot == "skin").ToList(), isPartOfBongoDex: false);
		_emoteCollection.CreateCollection("", Items.Where((SteamItem item) => item.ItemSlot == "emote").ToList(), isPartOfBongoDex: false);
		foreach (SteamItem item in Items)
		{
			item.OnItemUpdated?.Invoke();
		}
	}

	private IEnumerator FetchAllItems()
	{
		while (!SteamManager.ShuttingDown)
		{
			yield return new WaitForSecondsRealtime(30f);
			CleanupHandle();
			SteamInventory.GetAllItems(out _resultHandle);
		}
	}

	public void UpdateItemsUI()
	{
		foreach (SteamItem item in Items)
		{
			item.OnItemUpdated?.Invoke();
		}
	}

	public void RestartRoutine()
	{
		if (_routine != null)
		{
			StopCoroutine(_routine);
			_routine = StartCoroutine(FetchAllItems());
		}
	}

	private void OnDisable()
	{
		if (SteamManager.s_EverInitialized)
		{
			CleanupHandle();
		}
	}

	private void CleanupHandle()
	{
		if (_resultHandle != SteamInventoryResult_t.Invalid)
		{
			SteamInventory.DestroyResult(_resultHandle);
			_resultHandle = SteamInventoryResult_t.Invalid;
		}
	}

	private void InventoryResultReady(SteamInventoryResultReady_t result)
	{
		if (_resultHandle == SteamInventoryResult_t.Invalid)
		{
			return;
		}
		if (_resultHandle != result.m_handle)
		{
			Debug.Log($"Inventory: skipped result handle {result.m_handle.m_SteamInventoryResult} did not match my {_resultHandle.m_SteamInventoryResult}");
			return;
		}
		if (SteamInventory.GetResultStatus(result.m_handle) != EResult.k_EResultOK)
		{
			Debug.Log($"Inventory: Skipped result handle {result.m_handle.m_SteamInventoryResult}. Result status not OK");
		}
		uint outItemsArraySize = 0u;
		if (!SteamInventory.GetResultItems(result.m_handle, null, ref outItemsArraySize) || outItemsArraySize == 0)
		{
			Debug.Log("Inventory: Array size <= 0, skipped result");
			CleanupHandle();
			return;
		}
		bool firstTime = !WasLoadedFromSteam;
		if (!WasLoadedFromSteam)
		{
			WasLoadedFromSteam = true;
			Debug.Log("CatInventory | WasLoadedFromSteam: true");
		}
		SteamItemDetails_t[] steamItemDetails = new SteamItemDetails_t[outItemsArraySize];
		SteamInventory.GetResultItems(result.m_handle, steamItemDetails, ref outItemsArraySize);
		if (outItemsArraySize != 0)
		{
			foreach (SteamItem item2 in Items)
			{
				item2.InstanceIds.Clear();
			}
			_itemIdsOwned.Clear();
			_manualToken = default(SteamItemDetails_t);
			_achievementToken = default(SteamItemDetails_t);
			ChestToken = default(SteamItemDetails_t);
			EmoteChestToken = default(SteamItemDetails_t);
			_godPackToken = default(SteamItemDetails_t);
			_otherTokens.Clear();
			for (uint i = 0u; i < steamItemDetails.Length; i++)
			{
				HandleItem(steamItemDetails[i], GetLastModifiedDateFromItem(result.m_handle, i, steamItemDetails[i]), out var _);
			}
			if (firstTime)
			{
				foreach (SteamItem item in Items.Where((SteamItem steamItem) => steamItem.ItemAmount > 0).ToList())
				{
					Shop.OnceEquippedItems.Add(item.SteamItemDefId);
					item.OnItemUpdated?.Invoke();
				}
			}
			UpdateVisuals();
			if (HasPremiumItem())
			{
				if (!_flaggedPremium)
				{
					_flaggedPremium = true;
					SteamAnalytics.Instance.SetStatToOne(string.Format("{0}_{1}_{2}", "PREM", DateTime.UtcNow.Year, DateTime.UtcNow.Month));
				}
				SteamUserStats.SetStat(string.Format("{0}_{1}_{2}", "PREM_AMT", DateTime.UtcNow.Year, DateTime.UtcNow.Month), CountPremiumItems());
				SteamUserStats.StoreStats();
			}
		}
		CleanupHandle();
	}

	public static DateTime GetLastModifiedDateFromItem(SteamInventoryResult_t resultHandle, uint i, SteamItemDetails_t steamItemDetails)
	{
		if (SteamManager.ShuttingDown)
		{
			return DateTime.MinValue;
		}
		string val = "";
		uint bufferSize = 0u;
		SteamInventory.GetResultItemProperty(resultHandle, i, null, out val, ref bufferSize);
		SteamInventory.GetResultItemProperty(resultHandle, i, null, out val, ref bufferSize);
		if (string.IsNullOrEmpty(val))
		{
			Debug.LogWarning("ERROR: No timestamp found for item: " + steamItemDetails.m_iDefinition.m_SteamItemDef);
			return DateTime.UtcNow;
		}
		if (val.Contains("error"))
		{
			SteamInventory.GetResultItemProperty(resultHandle, i, "error", out val, ref bufferSize);
			SteamInventory.GetResultItemProperty(resultHandle, i, "error", out val, ref bufferSize);
			Debug.Log("error: " + val);
			SteamInventory.GetResultItemProperty(resultHandle, i, "item_json", out val, ref bufferSize);
			SteamInventory.GetResultItemProperty(resultHandle, i, "item_json", out val, ref bufferSize);
			Debug.Log("item_json: " + val);
		}
		SteamInventory.GetResultItemProperty(resultHandle, i, "state_changed_timestamp", out val, ref bufferSize);
		SteamInventory.GetResultItemProperty(resultHandle, i, "state_changed_timestamp", out val, ref bufferSize);
		if (string.IsNullOrEmpty(val))
		{
			Debug.LogWarning("ERROR: No timestamp found for item: " + steamItemDetails.m_iDefinition.m_SteamItemDef);
			return DateTime.UtcNow;
		}
		return DateTime.ParseExact(val, "yyyyMMddTHHmmssZ", new CultureInfo("en-US"), DateTimeStyles.AssumeUniversal);
	}

	public void UpdateVisuals()
	{
		foreach (SteamItem item in Items.Where((SteamItem item) => item.ItemAmount == 0).ToList())
		{
			item.OnItemUpdated?.Invoke();
		}
		CatCosmetics.Instance.Validate();
		_emoteDonut.Validate();
		UpdateExchangeBadges();
		SortItems();
	}

	private void UpdateExchangeBadges()
	{
		if (ItemExchange.Instance.CanFillExchangeWithDuplicates(out var quality))
		{
			Color qualityColor = _qualityColors.GetColor(quality.ToQuality());
			{
				foreach (Image duplicateExchangeBadge in _duplicateExchangeBadges)
				{
					duplicateExchangeBadge.gameObject.SetActive(value: true);
					duplicateExchangeBadge.color = qualityColor;
				}
				return;
			}
		}
		foreach (Image duplicateExchangeBadge2 in _duplicateExchangeBadges)
		{
			duplicateExchangeBadge2.gameObject.SetActive(value: false);
		}
	}

	public void SortItems()
	{
		_hatsCollection.SortCollection();
		_skinsCollection.SortCollection();
		_emoteCollection.SortCollection();
		_presetsSeparator.SetActive(_skinsCollection.Count > 0 || _hatsCollection.Count > 0);
		_emoteSeparator.SetActive((_skinsCollection.Count > 0 || _hatsCollection.Count > 0) && _emoteCollection.Count > 0);
		_seperator.SetActive(_skinsCollection.Count > 0 && _hatsCollection.Count > 0);
		StartCoroutine(SortDelayed());
	}

	private IEnumerator SortDelayed()
	{
		yield return null;
		_skinsCollection.gameObject.transform.SetAsLastSibling();
		_seperator.transform.SetAsLastSibling();
		_hatsCollection.gameObject.transform.SetAsLastSibling();
		_emoteSeparator.transform.SetAsLastSibling();
		_emoteCollection.gameObject.transform.SetAsLastSibling();
		_hatsCollection.SortCollection();
		_skinsCollection.SortCollection();
		_emoteCollection.SortCollection();
		_seperator.SetActive(_skinsCollection.Count > 0 && _hatsCollection.Count > 0);
		_presetsSeparator.SetActive(_skinsCollection.Count > 0 || _hatsCollection.Count > 0);
		_emoteSeparator.SetActive((_skinsCollection.Count > 0 || _hatsCollection.Count > 0) && _emoteCollection.Count > 0);
	}

	public SteamItem HandleItem(SteamItemDetails_t itemDetails, DateTime timestamp, out bool isNew)
	{
		isNew = false;
		if (timestamp == default(DateTime))
		{
			timestamp = DateTime.MaxValue;
		}
		int steamItemDefId = itemDetails.m_iDefinition.m_SteamItemDef;
		if (_itemIdsOwned.Contains(itemDetails.m_itemId.m_SteamItemInstanceID) && Items.Any((SteamItem item) => item.SteamItemDefId == steamItemDefId))
		{
			SteamItem item3 = Items.FirstOrDefault((SteamItem it) => it.SteamItemDefId == steamItemDefId);
			int index = item3.InstanceIds.FindIndex((SteamItemDetails_t i) => i.m_itemId.m_SteamItemInstanceID == itemDetails.m_itemId.m_SteamItemInstanceID);
			if (index != -1)
			{
				item3.InstanceIds[index] = itemDetails;
				item3.OnItemUpdated?.Invoke();
				if (item3.OldestItemTimestamp == default(DateTime) || item3.OldestItemTimestamp > timestamp)
				{
					item3.OldestItemTimestamp = timestamp;
				}
				isNew = false;
				return item3;
			}
		}
		switch (steamItemDefId)
		{
		case 97:
			_achievementToken = itemDetails;
			return null;
		case 96:
			_manualToken = itemDetails;
			return null;
		case 98:
			ChestToken = itemDetails;
			return null;
		case 90:
			EmoteChestToken = itemDetails;
			return null;
		default:
		{
			string collabTokenTag = _itemIdReference.GetCollabTokenTagFromId(steamItemDefId);
			if (!string.IsNullOrEmpty(collabTokenTag))
			{
				_collabTokens.TryAdd(collabTokenTag, itemDetails);
				return null;
			}
			if (_itemIdReference.IsOtherToken(steamItemDefId))
			{
				if (_otherTokens.TryAdd(steamItemDefId, itemDetails))
				{
					OnOtherTokenReceived?.Invoke();
				}
				return null;
			}
			if (!_itemIdReference.Ids.Contains(steamItemDefId))
			{
				return null;
			}
			_itemIdsOwned.Add(itemDetails.m_itemId.m_SteamItemInstanceID);
			if (Items.Any((SteamItem item) => item.SteamItemDefId == steamItemDefId))
			{
				SteamItem item2 = Items.FirstOrDefault((SteamItem it) => it.SteamItemDefId == steamItemDefId);
				item2.InstanceIds.Add(itemDetails);
				item2.OnItemUpdated?.Invoke();
				if (item2.OldestItemTimestamp == default(DateTime) || item2.OldestItemTimestamp > timestamp)
				{
					item2.OldestItemTimestamp = timestamp;
				}
				isNew = item2.ItemAmount == 1;
				return item2;
			}
			SteamItem steamItem = new SteamItem(itemDetails.m_iDefinition);
			steamItem.InstanceIds.Add(itemDetails);
			steamItem.OldestItemTimestamp = timestamp;
			if (steamItem.Hidden || steamItem.GameOnly)
			{
				return null;
			}
			if (steamItem.ItemSlot == "hat")
			{
				_hatsCollection.Add(steamItem, isPartOfBongoDex: false);
			}
			if (steamItem.ItemSlot == "skin")
			{
				_skinsCollection.Add(steamItem, isPartOfBongoDex: false);
			}
			if (steamItem.ItemSlot == "emote")
			{
				_emoteCollection.Add(steamItem, isPartOfBongoDex: false);
			}
			Items.Add(steamItem);
			isNew = true;
			return steamItem;
		}
		}
	}

	public void RemoveItem(SteamItemDetails_t itemDetails)
	{
		int steamItemDefId = itemDetails.m_iDefinition.m_SteamItemDef;
		SteamItem item = Items.FirstOrDefault((SteamItem i) => i.SteamItemDefId == steamItemDefId);
		if (item == null)
		{
			Debug.LogWarning("ERROR Item not found " + steamItemDefId);
			return;
		}
		_itemIdsOwned.Remove(itemDetails.m_itemId.m_SteamItemInstanceID);
		int index = -1;
		for (int j = 0; j < item.InstanceIds.Count; j++)
		{
			if (item.InstanceIds[j].m_itemId.m_SteamItemInstanceID == itemDetails.m_itemId.m_SteamItemInstanceID && item.InstanceIds[j].m_unQuantity > 0)
			{
				SteamItemDetails_t instanceId = item.InstanceIds[j];
				instanceId.m_unQuantity = itemDetails.m_unQuantity;
				item.InstanceIds[j] = instanceId;
				if (instanceId.m_unQuantity == 0)
				{
					index = j;
				}
				break;
			}
		}
		if (index >= 0)
		{
			item.InstanceIds.RemoveAt(index);
		}
		item.OnItemUpdated?.Invoke();
	}

	public bool HasItem(int itemId)
	{
		return Items.Any((SteamItem item) => item.SteamItemDefId == itemId && item.ItemAmount > 0);
	}

	public SteamItemDetails_t GetCollabToken(string key)
	{
		_collabTokens.TryGetValue(key, out var collabToken);
		return collabToken;
	}

	private bool HasPremiumItem()
	{
		return Items.Any((SteamItem item) => item.IsPremium && item.ItemAmount > 0);
	}

	private int CountPremiumItems()
	{
		return Items.Where((SteamItem item) => item.IsPremium).Sum((SteamItem item) => item.ItemAmount);
	}
}
