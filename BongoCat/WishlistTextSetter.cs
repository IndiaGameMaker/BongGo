using System;
using System.Collections;
using System.Linq;
using BongoCat.Localizer;
using TMPro;
using UnityEngine;

namespace BongoCat;

public class WishlistTextSetter : MonoBehaviour
{
	[SerializeField]
	private string _gameName;

	[SerializeField]
	private int _steamItemId;

	[SerializeField]
	private TMP_Text _wishlistText;

	private CatInventory _catInventory;

	private void Awake()
	{
		_catInventory = global::UnityEngine.Object.FindAnyObjectByType<CatInventory>(FindObjectsInactive.Include);
	}

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => _catInventory.WasLoadedFromSteam);
		Loca instance = Loca.Instance;
		instance.OnLanguageChanged = (Action)Delegate.Combine(instance.OnLanguageChanged, new Action(OnLocaUpdate));
		OnLocaUpdate();
	}

	private void OnLocaUpdate()
	{
		SteamItem rewardItem = _catInventory.Items.FirstOrDefault((SteamItem item) => item.SteamItemDefId == _steamItemId);
		string itemName = "NO_ITEM";
		if (rewardItem != null)
		{
			itemName = rewardItem.ItemName;
		}
		_wishlistText.text = string.Format(Loca.Instance.Get("WishlistFollowGeneric"), itemName, _gameName);
	}
}
