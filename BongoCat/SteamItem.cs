using System;
using System.Collections.Generic;
using System.Linq;
using BongoCat.SteamJsonParser;
using Steamworks;
using UnityEngine;

namespace BongoCat;

public class SteamItem
{
	public int SteamItemDefId;

	public List<SteamItemDetails_t> InstanceIds = new List<SteamItemDetails_t>();

	public Sprite Icon;

	public Sprite FullImage;

	public string ItemName;

	public string ItemSlot;

	private string Tags;

	public string EventTag;

	public string CollabTag;

	public string Quality;

	public bool IsActivePromo;

	public QualityCategory QualityCategory;

	public QualityCategoryWithInfo QualityCategoryWithInfo;

	public int CurrentlyInExchangeSlot;

	public bool IsEquipped;

	private string _iconUrl;

	private string _fullImageUrl;

	public bool Hidden;

	public bool HideUntilReceived;

	public bool GameOnly;

	public bool Marketable;

	public string Promo;

	public bool IsPremium;

	public DateTime OldestItemTimestamp = DateTime.UtcNow;

	public Action OnItemUpdated;

	private SteamItemDef_t _steamItemDef;

	public int ItemAmount => InstanceIds.Sum((SteamItemDetails_t i) => i.m_unQuantity);

	public int DisplayedItemAmount
	{
		get
		{
			int quantity = ItemAmount;
			if (CurrentlyInExchangeSlot == 0 || quantity == 0)
			{
				return quantity;
			}
			if (quantity - CurrentlyInExchangeSlot <= 1)
			{
				return 1;
			}
			return quantity - CurrentlyInExchangeSlot;
		}
	}

	public bool IsReady => Icon != null;

	private string Key => "Favorite_" + SteamItemDefId;

	public bool IsFavorite => PlayerPrefs.HasKey(Key);

	public void SetFavorite(bool value)
	{
		if (value)
		{
			PlayerPrefs.SetInt(Key, 0);
		}
		else
		{
			PlayerPrefs.DeleteKey(Key);
		}
		PlayerPrefs.Save();
	}

	public SteamItem(SteamItemDef_t steamItemDef)
	{
		_steamItemDef = steamItemDef;
		SteamItemDefId = steamItemDef.m_SteamItemDef;
		InitWithCache();
	}

	private void InitWithCache()
	{
		SteamItemUnity steamItem = SteamItemIdReference.Instance.AllItems.FirstOrDefault((SteamItemUnity x) => x.Id == SteamItemDefId);
		if (!steamItem)
		{
			Hidden = true;
			return;
		}
		ItemName = steamItem.Name;
		_iconUrl = "https://pub-d6170922fa31462fa15463d240b18424.r2.dev/" + steamItem.Name.Replace(" ", "") + "Icon.png";
		if (!string.IsNullOrEmpty(_iconUrl))
		{
			_fullImageUrl = _iconUrl.Replace("Icon", "");
		}
		ItemSlot = steamItem.ItemSlot;
		Marketable = steamItem.Marketable;
		GameOnly = steamItem.GameOnly;
		Promo = steamItem.Promo;
		HideUntilReceived = steamItem.HideUntilReceived;
		QualityCategory = steamItem.QualityCategory;
		EventTag = steamItem.EventTag;
		CollabTag = steamItem.CollabTag;
		Quality = steamItem.QualityCategory.ToString("G").ToLower();
		Hidden = steamItem.Hidden;
		IsPremium = !string.IsNullOrEmpty(steamItem.PriceCategory);
		QualityCategoryWithInfo = QualityCategory.ToQualityWithInfo(ItemSlot == "emote");
		IsActivePromo = steamItem.IsActivePromo;
		if (string.IsNullOrEmpty(_iconUrl))
		{
			Debug.Log("Icon url is empty for item: " + ItemName + " " + SteamItemDefId);
			Hidden = true;
			return;
		}
		string iconName = _iconUrl.Substring(_iconUrl.LastIndexOf('/') + 1).Replace(".png", "");
		string fullImageName = _fullImageUrl.Substring(_fullImageUrl.LastIndexOf('/') + 1).Replace(".png", "");
		Icon = MemoryImageCache.Instance.GetSprite(iconName);
		FullImage = MemoryImageCache.Instance.GetSprite(fullImageName);
		if (Icon == null && QualityCategory != QualityCategory.Special)
		{
			Debug.Log("Icon not found in cache: " + iconName);
			UpdateHelper.Instance.TryUpdate();
		}
	}
}
