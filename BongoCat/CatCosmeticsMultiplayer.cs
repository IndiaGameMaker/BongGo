using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Vfx;

namespace BongoCat;

public class CatCosmeticsMultiplayer : MonoBehaviour
{
	[SerializeField]
	private Image _hatImage;

	[SerializeField]
	private Cat _cat;

	[SerializeField]
	private MultiplayerCatFlipper _flipVisuals;

	private Dictionary<string, int> _equippedItemIds;

	private MemoryImageCache _cache;

	private void Awake()
	{
		_cache = Object.FindAnyObjectByType<MemoryImageCache>();
		_equippedItemIds = new Dictionary<string, int>
		{
			{ "hat", -1 },
			{ "skin", -1 }
		};
	}

	private IEnumerator Start()
	{
		yield break;
	}

	public void UpdateFlip()
	{
		bool flip = _flipVisuals.IsFlipped && _cache.LetterSprites.Contains(_hatImage.sprite);
		_hatImage.transform.localScale = (flip ? new Vector3(-1f, 1f, 1f) : Vector3.one);
	}

	public void EquipItem(SteamItem steamItem, bool playAnimation = true)
	{
		if (_equippedItemIds.Values.Contains(steamItem.SteamItemDefId))
		{
			return;
		}
		string itemSlot = steamItem.ItemSlot;
		if (!(itemSlot == "hat"))
		{
			if (itemSlot == "skin")
			{
				_cat.SetSkin(steamItem.ItemName);
				steamItem.IsEquipped = true;
				steamItem.OnItemUpdated?.Invoke();
				_equippedItemIds["skin"] = steamItem.SteamItemDefId;
			}
		}
		else
		{
			_hatImage.sprite = steamItem.FullImage;
			_hatImage.enabled = _hatImage.sprite != null;
			bool flip = _flipVisuals.IsFlipped && _cache.LetterSprites.Contains(_hatImage.sprite);
			_hatImage.transform.localScale = (flip ? new Vector3(-1f, 1f, 1f) : Vector3.one);
			if (playAnimation)
			{
				_hatImage.GetComponent<OpenScaleAnimation>()?.PlayAnimation(flip ? new Vector3(-1f, 1f, 1f) : Vector3.one);
			}
			steamItem.IsEquipped = true;
			steamItem.OnItemUpdated?.Invoke();
			_equippedItemIds["hat"] = steamItem.SteamItemDefId;
		}
		OnDemandRenderHelper.Instance.ResumeRenderingForDuration(0.2f);
	}

	public void UnequipItem(string itemSlot)
	{
		if (!(itemSlot == "hat"))
		{
			if (itemSlot == "skin")
			{
				_cat.SetSkin(null);
				_equippedItemIds["skin"] = -1;
			}
		}
		else
		{
			_hatImage.sprite = null;
			_hatImage.enabled = _hatImage.sprite != null;
			_equippedItemIds["hat"] = -1;
		}
		OnDemandRenderHelper.Instance.ResumeRenderingForDuration(0.2f);
	}
}
