using System.Collections;
using BongoCat.SteamJsonParser;
using Steamworks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BongoCat.Supporter;

public class SupporterBundle : MonoBehaviour
{
	[SerializeField]
	private SteamItemBundleUnity _item;

	[SerializeField]
	private TMP_Text _priceText;

	[SerializeField]
	private TMP_Text _discountText;

	[SerializeField]
	private Image _image;

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => !string.IsNullOrEmpty(SupporterShop.Instance.PriceSymbol));
		SteamInventory.GetItemPrice(new SteamItemDef_t(_item.Id), out var priceInCents, out var _);
		_priceText.SetText($"{SupporterShop.Instance.PriceSymbol}{(double)priceInCents / 100.0:0.00}");
	}

	public void OnBuyButtonClicked()
	{
		Application.OpenURL($"steam://openurl/https://store.steampowered.com/itemstore/{3419430}/detail/{_item.Id}/");
	}
}
