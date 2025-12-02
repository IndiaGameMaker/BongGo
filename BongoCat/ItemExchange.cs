using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BongoCat.Localizer;
using BongoCat.Multiplayer;
using BongoCat.SteamJsonParser;
using IroxGames.StoreFronts.Steam;
using Steam.Exchanges;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BongoCat;

public class ItemExchange : MonoBehaviour
{
	private Callback<SteamInventoryResultReady_t> _t;

	private SteamInventoryResult_t _resultHandle;

	[SerializeField]
	private List<ExchangeSlot> _exchangeSlots;

	[SerializeField]
	private Button _exchangeButton;

	[SerializeField]
	private Image _fillDuplicatesFill;

	[SerializeField]
	private QualityColors _qualityColors;

	[SerializeField]
	private NewItemPopup _newItemPopup;

	[SerializeField]
	private PlayerPrefsToggle _allowAutoSlotFavorites;

	[SerializeField]
	private TMP_Text _exchangeButtonText;

	public static ItemExchange Instance;

	private bool _quitting;

	private int _possibleExchanges;

	private bool _exchangeCompleted;

	public bool IsVisible()
	{
		return _exchangeSlots.Any((ExchangeSlot s) => s.gameObject.activeInHierarchy);
	}

	private void Awake()
	{
		Instance = this;
	}

	public void OnOpenExchange()
	{
		if (SteamManager.s_EverInitialized)
		{
			List<SteamItem> duplicateItems = GetDuplicates();
			QualityCategoryWithInfo targetQuality = GetSlotDuplicateQuality(duplicateItems);
			_fillDuplicatesFill.color = _qualityColors.GetColor(targetQuality.ToQuality());
			CatInventory.Instance.UpdateItemsUI();
		}
	}

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => SteamManager.s_EverInitialized);
		_resultHandle = SteamInventoryResult_t.Invalid;
		_t = Callback<SteamInventoryResultReady_t>.Create(InventoryResultReady);
	}

	private void OnEnable()
	{
		Loca instance = Loca.Instance;
		instance.OnLanguageChanged = (Action)Delegate.Combine(instance.OnLanguageChanged, new Action(OnLanguageChanged));
		OnLanguageChanged();
	}

	private void OnDisable()
	{
		CleanupHandle();
		if ((bool)Loca.Instance)
		{
			_exchangeButtonText.text = Loca.Instance.Get("Exchange");
			Loca instance = Loca.Instance;
			instance.OnLanguageChanged = (Action)Delegate.Remove(instance.OnLanguageChanged, new Action(OnLanguageChanged));
		}
	}

	private void OnLanguageChanged()
	{
		_exchangeButtonText.text = Loca.Instance.Get("Exchange");
		if (_possibleExchanges > 1)
		{
			_exchangeButtonText.text += $" ({_possibleExchanges}x)";
		}
	}

	private void InventoryResultReady(SteamInventoryResultReady_t result)
	{
		if (_resultHandle == SteamInventoryResult_t.Invalid || _resultHandle != result.m_handle)
		{
			return;
		}
		foreach (ExchangeSlot exchangeSlot in _exchangeSlots)
		{
			exchangeSlot.SetItem(null);
		}
		Debug.Log("Exchange " + _resultHandle.m_SteamInventoryResult);
		uint outItemsArraySize = 0u;
		bool resultItems = SteamInventory.GetResultItems(_resultHandle, null, ref outItemsArraySize);
		if (SteamInventory.GetResultStatus(result.m_handle) != EResult.k_EResultOK)
		{
			Debug.Log($"[Item Exchange]: {result.m_handle.m_SteamInventoryResult} Result status not OK");
		}
		if (!resultItems || outItemsArraySize == 0)
		{
			CleanupHandle();
			return;
		}
		SteamItemDetails_t[] steamItemDetails = new SteamItemDetails_t[outItemsArraySize];
		SteamInventory.GetResultItems(_resultHandle, steamItemDetails, ref outItemsArraySize);
		Debug.Log("Exchange amt " + steamItemDetails.Length);
		for (uint i = 0u; i < steamItemDetails.Length; i++)
		{
			if (i == steamItemDetails.Length - 1)
			{
				bool isNew;
				SteamItem item = CatInventory.Instance.HandleItem(steamItemDetails[i], CatInventory.GetLastModifiedDateFromItem(_resultHandle, i, steamItemDetails[i]), out isNew);
				_newItemPopup.ShowPopup(item, !isNew);
				SteamMultiplayer.Instance.SendReceivedItem(item.SteamItemDefId);
				Debug.Log($"[Item Exchange] Received new item {item.SteamItemDefId} - {item.ItemName}");
			}
			else
			{
				CatInventory.Instance.RemoveItem(steamItemDetails[i]);
			}
		}
		CatInventory.Instance.UpdateVisuals();
		CleanupHandle();
		UpdateInteractable();
		CatInventory.Instance.RestartRoutine();
		_exchangeCompleted = true;
	}

	private void CleanupHandle()
	{
		if (SteamManager.s_EverInitialized && _resultHandle != SteamInventoryResult_t.Invalid)
		{
			SteamInventory.DestroyResult(_resultHandle);
			_resultHandle = SteamInventoryResult_t.Invalid;
		}
	}

	public void TryExchange()
	{
		Debug.Log("[Item Exchange] Trying item exchange.");
		List<SteamItem> itemsSlotted = (from slot in _exchangeSlots
			where slot.ItemSlotted != null
			select slot.ItemSlotted).ToList();
		if (_possibleExchanges > 1)
		{
			StartCoroutine(ExchangeRoutine(itemsSlotted, _possibleExchanges));
		}
		else if (_possibleExchanges == 0)
		{
			Debug.Log("[Item Exchange] No exchanges possible. Aborting item exchange.");
		}
		else if (itemsSlotted.Select((SteamItem item) => item.Quality).Distinct().Count() != 1)
		{
			Debug.Log("[Item Exchange] Not all items had same quality. Aborting item exchange.");
		}
		else
		{
			StartCoroutine(ExchangeRoutine(itemsSlotted, 1));
		}
	}

	private IEnumerator ExchangeRoutine(List<SteamItem> itemsSlotted, int iterations)
	{
		SteamItem[] items = itemsSlotted.ToArray();
		Dictionary<SteamItem, uint> steamItemAmount = new Dictionary<SteamItem, uint>();
		SteamItem[] array = items;
		foreach (SteamItem item in array)
		{
			if (!steamItemAmount.ContainsKey(item))
			{
				steamItemAmount[item] = (uint)item.CurrentlyInExchangeSlot;
			}
		}
		for (int iteration = 0; iteration < iterations; iteration++)
		{
			_exchangeCompleted = false;
			List<SteamItemDetails_t> itemInstances = new List<SteamItemDetails_t>();
			List<uint> quantities = new List<uint>();
			List<SteamItem> currentItemInstances = new List<SteamItem>();
			long currentTotal = 0L;
			foreach (KeyValuePair<SteamItem, uint> pair in new Dictionary<SteamItem, uint>(steamItemAmount))
			{
				SteamItem item3 = pair.Key;
				uint quantity = pair.Value;
				int j = 0;
				while (quantity != 0 && currentTotal < 10)
				{
					SteamItemDetails_t itemInstance = item3.InstanceIds[j++];
					itemInstances.Add(itemInstance);
					currentItemInstances.Add(item3);
					uint amount = (uint)Mathf.Min(quantity, (int)itemInstance.m_unQuantity);
					if (currentTotal + amount > 10)
					{
						amount = (uint)(10 - currentTotal);
					}
					currentTotal += amount;
					quantities.Add(amount);
					quantity -= amount;
					steamItemAmount[item3] -= amount;
					if (steamItemAmount[item3] == 0)
					{
						steamItemAmount.Remove(item3);
					}
				}
				if (currentTotal == 10)
				{
					break;
				}
			}
			int steamItemDefId = GetItemExchangeId(items);
			if (steamItemDefId == -1)
			{
				Debug.Log("[Item Exchange] Could not find exchange id for item exchange. Aborting item exchange.");
				yield break;
			}
			_exchangeButton.interactable = false;
			_possibleExchanges = 0;
			OnLanguageChanged();
			string exchangedItems = "";
			foreach (SteamItem item2 in currentItemInstances)
			{
				exchangedItems += $"{item2.SteamItemDefId} - {item2.ItemName}, ";
			}
			if (exchangedItems.Length > 2)
			{
				exchangedItems = exchangedItems.Remove(exchangedItems.Length - 2, 2);
			}
			Debug.Log("[Item Exchange] Exchanging " + exchangedItems);
			SteamInventory.ExchangeItems(out _resultHandle, new SteamItemDef_t[1]
			{
				new SteamItemDef_t(steamItemDefId)
			}, new uint[1] { 1u }, 1u, itemInstances.Select((SteamItemDetails_t i) => i.m_itemId).ToArray(), quantities.ToArray(), (uint)quantities.Count);
			yield return new WaitUntil(() => _exchangeCompleted);
		}
		CatInventory.Instance.UpdateItemsUI();
	}

	private int GetItemExchangeId(SteamItem[] items)
	{
		if (items.Length == 0)
		{
			return -1;
		}
		return items.First().QualityCategoryWithInfo switch
		{
			QualityCategoryWithInfo.CommonEmote => 30, 
			QualityCategoryWithInfo.UncommonEmote => 31, 
			QualityCategoryWithInfo.RareEmote => 32, 
			QualityCategoryWithInfo.EpicEmote => 33, 
			QualityCategoryWithInfo.CommonCosmetic => 16, 
			QualityCategoryWithInfo.UncommonCosmetic => 17, 
			QualityCategoryWithInfo.RareCosmetic => 18, 
			QualityCategoryWithInfo.EpicCosmetic => 19, 
			_ => -1, 
		};
	}

	public void UpdateInteractable()
	{
		int slottedTotal = (from slot in _exchangeSlots
			where slot.ItemSlotted != null
			select slot.SlottedAmount).Sum();
		_possibleExchanges = Mathf.FloorToInt((float)slottedTotal / 10f);
		_exchangeButton.interactable = _possibleExchanges > 0;
		OnLanguageChanged();
		ExchangeSlot slotted = _exchangeSlots.FirstOrDefault((ExchangeSlot slot) => slot.ItemSlotted != null);
		if ((bool)slotted)
		{
			_fillDuplicatesFill.color = _qualityColors.GetColor(slotted.ItemSlotted.QualityCategory);
			return;
		}
		List<SteamItem> duplicateItems = GetDuplicates();
		QualityCategoryWithInfo targetQuality = GetSlotDuplicateQuality(duplicateItems);
		_fillDuplicatesFill.color = _qualityColors.GetColor(targetQuality.ToQuality());
	}

	public void SlotItem(SteamItem steamItem, int amount = 1)
	{
		if (steamItem.QualityCategory == QualityCategory.Legendary)
		{
			return;
		}
		int sameItemDefs = steamItem.CurrentlyInExchangeSlot;
		if ((sameItemDefs > 0 && sameItemDefs >= steamItem.ItemAmount) || _exchangeSlots.Any((ExchangeSlot slot) => slot.ItemSlotted != null && slot.ItemSlotted.QualityCategoryWithInfo != steamItem.QualityCategoryWithInfo))
		{
			return;
		}
		_exchangeButton.interactable = false;
		foreach (ExchangeSlot slot2 in _exchangeSlots)
		{
			if (slot2.ItemSlotted == null)
			{
				slot2.SetItem(steamItem, amount);
				break;
			}
		}
		int slottedTotal = (from slot in _exchangeSlots
			where slot.ItemSlotted != null
			select slot.SlottedAmount).Sum();
		Debug.Log($"Total slotted: {slottedTotal}");
		_possibleExchanges = Mathf.FloorToInt((float)slottedTotal / 10f);
		if (slottedTotal >= 10)
		{
			_exchangeButton.interactable = true;
		}
		_fillDuplicatesFill.color = _qualityColors.GetColor(steamItem.QualityCategory);
		OnLanguageChanged();
		steamItem.OnItemUpdated?.Invoke();
		CatInventory.Instance.UpdateItemsUI();
	}

	private bool CanSlotDuplicate(SteamItem item)
	{
		if ((item.IsFavorite && !_allowAutoSlotFavorites.Value) || item.ItemAmount <= 1)
		{
			return false;
		}
		if (_exchangeSlots.Any((ExchangeSlot slot) => slot.ItemSlotted != null && slot.ItemSlotted.QualityCategoryWithInfo != item.QualityCategoryWithInfo))
		{
			return false;
		}
		return true;
	}

	private bool HasDuplicates()
	{
		return CatInventory.Instance.Items.Any((SteamItem item) => item.ItemAmount > 1 && CanSlotDuplicate(item));
	}

	private List<SteamItem> GetDuplicates()
	{
		return CatInventory.Instance.Items.Where((SteamItem item) => item.ItemAmount > 1 && CanSlotDuplicate(item)).ToList();
	}

	public bool CanFillExchangeWithDuplicates(out QualityCategoryWithInfo duplicateQuality)
	{
		List<SteamItem> duplicateItems = GetDuplicates();
		foreach (QualityCategoryWithInfo quality in Enum.GetValues(typeof(QualityCategoryWithInfo)))
		{
			if (quality != QualityCategoryWithInfo.LegendaryCosmetic && quality != QualityCategoryWithInfo.LegendaryEmote && duplicateItems.Where((SteamItem item) => item.QualityCategoryWithInfo == quality).Sum((SteamItem item) => item.ItemAmount - 1) >= _exchangeSlots.Count)
			{
				duplicateQuality = quality;
				return true;
			}
		}
		duplicateQuality = QualityCategoryWithInfo.CommonCosmetic;
		return false;
	}

	public void SlotDuplicates()
	{
		if (_exchangeSlots.All((ExchangeSlot slot) => slot.ItemSlotted != null) || !HasDuplicates())
		{
			return;
		}
		List<SteamItem> duplicateItems = GetDuplicates();
		QualityCategoryWithInfo targetQuality = GetSlotDuplicateQuality(duplicateItems);
		ExchangeSlot filledSlot = _exchangeSlots.FirstOrDefault((ExchangeSlot slot) => slot.ItemSlotted != null);
		if ((bool)filledSlot)
		{
			targetQuality = filledSlot.ItemSlotted.QualityCategoryWithInfo;
		}
		else
		{
			int numDuplicates = 0;
			foreach (QualityCategoryWithInfo quality in Enum.GetValues(typeof(QualityCategoryWithInfo)))
			{
				if (quality != QualityCategoryWithInfo.LegendaryEmote && quality != QualityCategoryWithInfo.LegendaryCosmetic)
				{
					int duplicateCount = duplicateItems.Where((SteamItem item) => item.QualityCategoryWithInfo == quality && CanSlotDuplicate(item)).Sum((SteamItem item) => item.ItemAmount - 1);
					if (duplicateCount > numDuplicates)
					{
						numDuplicates = duplicateCount;
						targetQuality = quality;
					}
				}
			}
		}
		duplicateItems = CatInventory.Instance.Items.Where((SteamItem item) => item.QualityCategoryWithInfo == targetQuality && CanSlotDuplicate(item) && item.ItemAmount > 1).ToList();
		foreach (SteamItem item2 in duplicateItems)
		{
			for (int i = 0; i < item2.ItemAmount - 1; i++)
			{
				SlotDuplicate(item2);
				if (_exchangeSlots.All((ExchangeSlot slot) => slot.ItemSlotted != null))
				{
					return;
				}
			}
		}
	}

	private QualityCategoryWithInfo GetSlotDuplicateQuality(List<SteamItem> duplicateItems)
	{
		QualityCategoryWithInfo targetQuality = QualityCategoryWithInfo.CommonCosmetic;
		ExchangeSlot filledSlot = _exchangeSlots.FirstOrDefault((ExchangeSlot slot) => slot.ItemSlotted != null);
		if ((bool)filledSlot)
		{
			targetQuality = filledSlot.ItemSlotted.QualityCategoryWithInfo;
		}
		else
		{
			int numDuplicates = 0;
			foreach (QualityCategoryWithInfo quality in Enum.GetValues(typeof(QualityCategoryWithInfo)))
			{
				if (quality != QualityCategoryWithInfo.LegendaryCosmetic && quality != QualityCategoryWithInfo.LegendaryEmote)
				{
					int duplicateCount = duplicateItems.Where((SteamItem item) => item.QualityCategoryWithInfo == quality && CanSlotDuplicate(item)).Sum((SteamItem item) => item.ItemAmount - 1);
					if (duplicateCount > numDuplicates)
					{
						numDuplicates = duplicateCount;
						targetQuality = quality;
					}
				}
			}
		}
		return targetQuality;
	}

	private void SlotDuplicate(SteamItem duplicate)
	{
		int sameItemDefs = _exchangeSlots.Where((ExchangeSlot slot) => slot.ItemSlotted != null && slot.ItemSlotted.SteamItemDefId == duplicate.SteamItemDefId).Sum((ExchangeSlot slot) => slot.SlottedAmount);
		if (sameItemDefs <= 0 || sameItemDefs < duplicate.ItemAmount - 1)
		{
			SlotItem(duplicate);
		}
	}

	public bool IsItemSlottable(SteamItem steamItem)
	{
		if (_exchangeSlots.Any((ExchangeSlot slot) => slot.ItemSlotted != null && slot.ItemSlotted.QualityCategoryWithInfo != steamItem.QualityCategoryWithInfo))
		{
			return false;
		}
		int sameItemDefs = _exchangeSlots.Where((ExchangeSlot slot) => slot.ItemSlotted != null && slot.ItemSlotted.SteamItemDefId == steamItem.SteamItemDefId).Sum((ExchangeSlot slot) => slot.SlottedAmount);
		if (sameItemDefs > 0 && sameItemDefs >= steamItem.ItemAmount)
		{
			return false;
		}
		return true;
	}
}
