using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BongoCat.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

namespace BongoCat;

public class CatCosmetics : MonoBehaviour
{
	[SerializeField]
	private Image _hatImage;

	[SerializeField]
	private FlipVisuals _flipVisuals;

	public static CatCosmetics Instance;

	private List<SteamItem> _equippedItems;

	[SerializeField]
	private Cat _cat;

	private const string EQUIPPED_ITEMS_KEY = "EQUIPPED_ITEMS";

	public List<SteamItem> EquippedItems => _equippedItems;

	private void Awake()
	{
		Instance = this;
	}

	public Sprite GetHatSprite()
	{
		return _hatImage.sprite;
	}

	private IEnumerator Start()
	{
		_equippedItems = new List<SteamItem>();
		yield return new WaitUntil(() => CatInventory.Instance.IsInitialized);
		if (PlayerPrefs.HasKey("EQUIPPED_ITEMS") && !string.IsNullOrEmpty(PlayerPrefs.GetString("EQUIPPED_ITEMS")))
		{
			List<int> ids = PlayerPrefs.GetString("EQUIPPED_ITEMS").Split(',').Select(int.Parse)
				.ToList();
			List<SteamItem> itemsToEquip = CatInventory.Instance.Items.Where((SteamItem i) => ids.Contains(i.SteamItemDefId)).ToList();
			yield return new WaitUntil(() => itemsToEquip.All((SteamItem i) => i.IsReady));
			foreach (SteamItem item in itemsToEquip)
			{
				EquipItem(item);
			}
		}
		Debug.Log("CatCosmetics initialized.");
	}

	public void Validate()
	{
		if (!PlayerPrefs.HasKey("EQUIPPED_ITEMS"))
		{
			return;
		}
		string s = PlayerPrefs.GetString("EQUIPPED_ITEMS");
		if (string.IsNullOrEmpty(s))
		{
			return;
		}
		List<int> ids = s.Split(',').Select(int.Parse).ToList();
		List<SteamItem> list = CatInventory.Instance.Items.Where((SteamItem i) => ids.Contains(i.SteamItemDefId) && i.ItemAmount > 0).ToList();
		if (list.Count((SteamItem i) => i.ItemSlot == "hat") == 0)
		{
			_hatImage.sprite = null;
			_hatImage.enabled = false;
		}
		if (list.Count((SteamItem i) => i.ItemSlot == "skin") == 0)
		{
			_cat.SetSkin(null);
		}
		foreach (SteamItem item in list)
		{
			EquipItem(item, playAnimation: false);
		}
	}

	public void UpdateFlip()
	{
		bool flip = _flipVisuals.IsFlipped && MemoryImageCache.Instance.LetterSprites.Contains(_hatImage.sprite);
		_hatImage.transform.localScale = (flip ? new Vector3(-1f, 1f, 1f) : Vector3.one);
	}

	public void EquipItem(SteamItem steamItem, bool playAnimation = true, bool unequipIfSameItemIsEquipped = false)
	{
		if (_equippedItems.Any((SteamItem i) => i.SteamItemDefId == steamItem.SteamItemDefId) && unequipIfSameItemIsEquipped)
		{
			_equippedItems.RemoveAll((SteamItem i) => i.SteamItemDefId == steamItem.SteamItemDefId);
			PlayerPrefs.SetString("EQUIPPED_ITEMS", string.Join(",", _equippedItems.Select((SteamItem i) => i.SteamItemDefId)));
			PlayerPrefs.Save();
			string itemSlot = steamItem.ItemSlot;
			if (!(itemSlot == "hat"))
			{
				if (itemSlot == "skin")
				{
					_cat.SetSkin(null);
					steamItem.IsEquipped = false;
					steamItem.OnItemUpdated?.Invoke();
					SteamMultiplayer.Instance.ClientEquippedCosmetic("skin", -1);
				}
			}
			else
			{
				_hatImage.sprite = null;
				_hatImage.enabled = _hatImage.sprite;
				steamItem.IsEquipped = false;
				steamItem.OnItemUpdated?.Invoke();
				SteamMultiplayer.Instance.ClientEquippedCosmetic("hat", -1);
			}
		}
		else
		{
			if (steamItem.ItemAmount == 0)
			{
				return;
			}
			string itemSlot = steamItem.ItemSlot;
			if (!(itemSlot == "hat"))
			{
				if (itemSlot == "skin")
				{
					_cat.SetSkin(steamItem.ItemName);
					SteamMultiplayer.Instance.ClientEquippedCosmetic("skin", steamItem.SteamItemDefId);
					steamItem.IsEquipped = true;
					steamItem.OnItemUpdated?.Invoke();
				}
			}
			else
			{
				_hatImage.sprite = steamItem.FullImage;
				_hatImage.enabled = _hatImage.sprite;
				bool flip = _flipVisuals.IsFlipped && MemoryImageCache.Instance.LetterSprites.Contains(_hatImage.sprite);
				_hatImage.transform.localScale = (flip ? new Vector3(-1f, 1f, 1f) : Vector3.one);
				if (playAnimation)
				{
					_hatImage.GetComponent<OpenScaleAnimation>()?.PlayAnimation(flip ? new Vector3(-1f, 1f, 1f) : Vector3.one);
				}
				steamItem.IsEquipped = true;
				steamItem.OnItemUpdated?.Invoke();
				SteamMultiplayer.Instance.ClientEquippedCosmetic("hat", steamItem.SteamItemDefId);
			}
			_equippedItems.Add(steamItem);
			foreach (SteamItem item in _equippedItems)
			{
				if (item.ItemSlot == steamItem.ItemSlot && item != steamItem)
				{
					item.IsEquipped = false;
					item.OnItemUpdated?.Invoke();
				}
			}
			_equippedItems.RemoveAll((SteamItem i) => i.ItemSlot == steamItem.ItemSlot && i != steamItem);
			PlayerPrefs.SetString("EQUIPPED_ITEMS", string.Join(",", _equippedItems.Select((SteamItem i) => i.SteamItemDefId)));
			PlayerPrefs.Save();
		}
	}
}
