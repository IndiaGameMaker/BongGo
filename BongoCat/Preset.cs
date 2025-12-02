using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BongoCat;

public class Preset : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
{
	[Serializable]
	public struct PresetData
	{
		public int SkinItemId;

		public int HatItemId;
	}

	[SerializeField]
	private GameObject _deleteIcon;

	[SerializeField]
	private Image _hatPreview;

	[SerializeField]
	private Image _skinPreview;

	[SerializeField]
	private Image _pawPreview;

	[SerializeField]
	private Sprite _defaultSkin;

	[SerializeField]
	private Sprite _defaultPaw;

	[SerializeField]
	private GameObject _saveIcon;

	private PresetData _presetData;

	private PresetManager _presetManager;

	private CatInventory _catInventory;

	private CatCosmetics _catCosmetics;

	private bool _containsData;

	private bool _isHovering;

	public CatInventory CatInventory
	{
		get
		{
			if (!_catInventory)
			{
				_catInventory = global::UnityEngine.Object.FindAnyObjectByType<CatInventory>();
			}
			return _catInventory;
		}
	}

	public PresetData Data => _presetData;

	public bool ContainsData => _containsData;

	public void Init(PresetManager presetManager, CatCosmetics catCosmetics)
	{
		_presetManager = presetManager;
		_catCosmetics = catCosmetics;
	}

	public void OnClick()
	{
		if (_containsData)
		{
			Equip();
		}
		else
		{
			Save();
		}
	}

	private void Save()
	{
		SteamItem hat = _catCosmetics.EquippedItems.FirstOrDefault((SteamItem item) => item.ItemSlot == "hat");
		SteamItem skin = _catCosmetics.EquippedItems.FirstOrDefault((SteamItem item) => item.ItemSlot == "skin");
		int hatId = -1;
		int skinId = -1;
		if (hat != null)
		{
			hatId = hat.SteamItemDefId;
		}
		if (skin != null)
		{
			skinId = skin.SteamItemDefId;
		}
		SetData(hatId, skinId);
		LoadVisuals();
		_presetManager.Save();
		if (_isHovering)
		{
			_deleteIcon.SetActive(_containsData);
		}
	}

	public void LoadVisuals()
	{
		SteamItem hat = CatInventory.Items.FirstOrDefault((SteamItem item) => item.SteamItemDefId == _presetData.HatItemId);
		SteamItem skin = CatInventory.Items.FirstOrDefault((SteamItem item) => item.SteamItemDefId == _presetData.SkinItemId);
		_skinPreview.gameObject.SetActive(value: true);
		_pawPreview.gameObject.SetActive(value: true);
		if (hat != null)
		{
			_hatPreview.sprite = hat.FullImage;
			_hatPreview.enabled = _hatPreview.sprite != null;
		}
		if (skin != null)
		{
			string itemName = skin.ItemName.Replace(" ", "");
			_skinPreview.sprite = MemoryImageCache.Instance.GetSprite(itemName + "Left");
			_pawPreview.sprite = MemoryImageCache.Instance.GetSprite(itemName + "Right");
		}
		_saveIcon.SetActive(value: false);
	}

	public void SetData(int hatId, int skinId)
	{
		_presetData = default(PresetData);
		_presetData.HatItemId = hatId;
		_presetData.SkinItemId = skinId;
		_containsData = true;
	}

	public void Equip()
	{
		SteamItem hat = _catCosmetics.EquippedItems.FirstOrDefault((SteamItem item) => item.ItemSlot == "hat");
		bool unequip = true;
		if (_presetData.HatItemId > 0)
		{
			hat = CatInventory.Items.FirstOrDefault((SteamItem item) => item.SteamItemDefId == _presetData.HatItemId && item.ItemAmount > 0);
			unequip = false;
		}
		if (hat != null)
		{
			_catCosmetics.EquipItem(hat, playAnimation: false, unequip);
		}
		SteamItem skin = _catCosmetics.EquippedItems.FirstOrDefault((SteamItem item) => item.ItemSlot == "skin");
		unequip = true;
		if (_presetData.SkinItemId > 0)
		{
			unequip = false;
			skin = CatInventory.Items.FirstOrDefault((SteamItem item) => item.SteamItemDefId == _presetData.SkinItemId && item.ItemAmount > 0);
		}
		if (skin != null)
		{
			_catCosmetics.EquipItem(skin, playAnimation: false, unequip);
		}
	}

	public void Delete()
	{
		_presetData = default(PresetData);
		_containsData = false;
		_deleteIcon.SetActive(value: false);
		_hatPreview.enabled = false;
		_skinPreview.gameObject.SetActive(value: false);
		_pawPreview.gameObject.SetActive(value: false);
		_skinPreview.sprite = _defaultSkin;
		_pawPreview.sprite = _defaultPaw;
		_hatPreview.sprite = null;
		_saveIcon.SetActive(value: true);
		_presetManager.Save();
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		_isHovering = true;
		_deleteIcon.SetActive(_containsData);
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		_isHovering = false;
		_deleteIcon.SetActive(value: false);
	}
}
