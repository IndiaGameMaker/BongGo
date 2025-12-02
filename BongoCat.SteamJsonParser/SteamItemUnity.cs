using UnityEngine;

namespace BongoCat.SteamJsonParser;

public class SteamItemUnity : ScriptableObject
{
	public int Id;

	public QualityCategory QualityCategory;

	public string Name;

	public int BundleFrequency = 1;

	public string Description;

	public string ItemSlot;

	public bool Tradable = true;

	public bool Marketable = true;

	public bool Hidden;

	public bool Dropable = true;

	public bool GameOnly;

	public string Promo;

	public string EventTag;

	public string CollabTag;

	public string DropStartTime;

	public string PriceCategory;

	public bool IsOtherToken;

	public bool FeatureInItemStore;

	public int PurchaseLimit;

	public bool HideUntilReceived;

	public bool IsActivePromo;

	public string StoreImages;

	public static Color GetColorForQuality(QualityCategory quality)
	{
		Color c = Color.white;
		switch (quality)
		{
		case QualityCategory.Common:
			ColorUtility.TryParseHtmlString("#B0B0B0", out c);
			return c;
		case QualityCategory.Uncommon:
			ColorUtility.TryParseHtmlString("#5ACC3D", out c);
			return c;
		case QualityCategory.Rare:
			ColorUtility.TryParseHtmlString("#258ED4", out c);
			return c;
		case QualityCategory.Epic:
			ColorUtility.TryParseHtmlString("#B939DB", out c);
			return c;
		case QualityCategory.Legendary:
			ColorUtility.TryParseHtmlString("#FFB000", out c);
			return c;
		default:
			return Color.white;
		}
	}

	public SteamItemBackend ToSteamItemBackend()
	{
		string tags = "quality:" + QualityCategory.ToString("G").ToLower();
		if (QualityCategory != QualityCategory.Special)
		{
			tags = tags + ";itemslot:" + ItemSlot.ToLower();
			if (!string.IsNullOrEmpty(CollabTag))
			{
				tags = tags + ";collab:" + CollabTag;
			}
			if (!string.IsNullOrEmpty(EventTag))
			{
				tags = tags + ";event:" + EventTag;
			}
			tags = ((!(ItemSlot.ToLower() == "emote")) ? (tags + ";cosmetics_quality:" + QualityCategory.ToString("G").ToLower()) : (tags + ";emote_quality:" + QualityCategory.ToString("G").ToLower()));
		}
		bool grantedManually = false;
		if (!string.IsNullOrEmpty(Promo) && string.IsNullOrEmpty(DropStartTime))
		{
			grantedManually = Promo.Contains("manual");
		}
		string storeTags = "";
		if (FeatureInItemStore && !string.IsNullOrEmpty(PriceCategory))
		{
			storeTags += "featured";
		}
		return new SteamItemBackend
		{
			itemdefid = Id,
			type = "item",
			name = Name,
			bundle = "",
			tags = tags,
			tradable = Tradable,
			marketable = Marketable,
			hidden = Hidden,
			description = Description,
			name_color = ColorUtility.ToHtmlStringRGB(GetColorForQuality(QualityCategory)),
			store_tags = storeTags,
			item_slot = ItemSlot,
			icon_url = "https://pub-d6170922fa31462fa15463d240b18424.r2.dev/" + Name.Replace(" ", "") + "Icon.png",
			icon_url_large = "https://pub-d6170922fa31462fa15463d240b18424.r2.dev/" + Name.Replace(" ", "") + "Icon.png",
			auto_stack = true,
			promo = Promo,
			price_category = PriceCategory,
			game_only = GameOnly,
			drop_interval = ((!string.IsNullOrEmpty(DropStartTime)) ? 99999999 : 0),
			granted_manually = grantedManually,
			purchase_limit = PurchaseLimit,
			drop_start_time = DropStartTime,
			hide_until_received = HideUntilReceived,
			store_images = StoreImages
		};
	}
}
