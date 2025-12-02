using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BongoCat.SteamJsonParser;

public class SteamItemBundleUnity : ScriptableObject
{
	public int Id;

	public string Name;

	[SerializeField]
	private List<SteamItemUnity> _itemsInBundle;

	public Sprite Image;

	public int PurchaseBundleDiscount;

	public bool UsePriceCategory;

	public string PriceCategory;

	public bool FeatureInItemStore;

	[SerializeField]
	private string _startDescription = "Thank you very much for supporting Bongo Cat!";

	public SteamItemBackend ToSteamItemBackend()
	{
		string storeTags = "";
		if (FeatureInItemStore && !string.IsNullOrEmpty(PriceCategory))
		{
			storeTags += "featured";
		}
		string storeImages = "";
		string bundle = "";
		foreach (SteamItemUnity itemUnity in _itemsInBundle)
		{
			bundle = bundle + itemUnity.Id + ";";
			storeImages = storeImages + "https://pub-d6170922fa31462fa15463d240b18424.r2.dev/" + itemUnity.Name.Replace(" ", "") + "Icon.png;";
		}
		bundle = bundle.TrimEnd(';');
		storeImages = storeImages.TrimEnd(';');
		string description = _startDescription + "\n\n\nThis bundle includes the skins ";
		description += string.Join(", ", (from i in _itemsInBundle
			where i.ItemSlot == "skin"
			select $"[url=https://store.steampowered.com/itemstore/{3419430}/detail/{i.Id}/]{i.Name}[/url]").ToArray());
		if (_itemsInBundle.Count((SteamItemUnity i) => i.ItemSlot == "hat") > 0)
		{
			description += ", as well as the hats ";
			description += string.Join(", ", (from i in _itemsInBundle
				where i.ItemSlot == "hat"
				select $"[url=https://store.steampowered.com/itemstore/{3419430}/detail/{i.Id}/]{i.Name}[/url]").ToArray());
		}
		description += ".\n\nCredits: [url=https://steamcommunity.com/id/neonflores/]Neon Flores[/url]";
		SteamItemBackendBundle item = new SteamItemBackendBundle
		{
			itemdefid = Id,
			type = "bundle",
			name = Name,
			bundle = bundle,
			tradable = false,
			marketable = false,
			description = description,
			store_tags = storeTags,
			icon_url = "https://pub-d6170922fa31462fa15463d240b18424.r2.dev/" + Name.Replace(" ", "") + ".png",
			icon_url_large = "https://pub-d6170922fa31462fa15463d240b18424.r2.dev/" + Name.Replace(" ", "") + ".png",
			price_category = PriceCategory,
			use_bundle_price = UsePriceCategory,
			store_images = storeImages,
			purchase_bundle_discount = PurchaseBundleDiscount
		};
		if (string.IsNullOrEmpty(PriceCategory))
		{
			return null;
		}
		return item;
	}
}
