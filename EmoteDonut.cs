using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BongoCat;
using BongoCat.OSSpecific.Windows;
using UnityEngine;

public class EmoteDonut : MonoBehaviour
{
	[SerializeField]
	private int maxEmoteCount;

	[SerializeField]
	private float radius;

	[SerializeField]
	private float hoverRadius;

	[SerializeField]
	private EmoteDonutEntry emoteEntryPrefab;

	[SerializeField]
	private EmoteSpawner emoteSpawner;

	[SerializeField]
	private Transform emoteEntryParent;

	[SerializeField]
	private GameObject _menu;

	private Dictionary<int, EmoteDonutEntry> IDtoEmoteEntry = new Dictionary<int, EmoteDonutEntry>();

	private bool isOpen;

	public static EmoteDonut Instance;

	private const string EQUIPPED_EMOTES_KEY = "EQUIPPED_EMOTES";

	[SerializeField]
	private float _interactionDistance;

	private UiScaleSetting _scaleSetting;

	private void Awake()
	{
		Instance = this;
		_scaleSetting = UnityEngine.Object.FindAnyObjectByType<UiScaleSetting>();
	}

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => CatInventory.Instance.WasLoadedFromSteam);
		if (!PlayerPrefs.HasKey("EQUIPPED_EMOTES") || string.IsNullOrEmpty(PlayerPrefs.GetString("EQUIPPED_EMOTES")))
		{
			yield break;
		}
		List<int> ids = PlayerPrefs.GetString("EQUIPPED_EMOTES").Split(',').Select(int.Parse)
			.ToList();
		List<SteamItem> emotesToEquip = CatInventory.Instance.Items.Where((SteamItem item) => ids.Contains(item.SteamItemDefId)).ToList();
		yield return new WaitUntil(() => emotesToEquip.All((SteamItem item) => item.IsReady));
		foreach (SteamItem emote in emotesToEquip)
		{
			AddEmote(emote);
		}
	}

	private void Update()
	{
		bool shouldShow = false;
		Vector2 mousePos = Input.mousePosition;
		foreach (Transform child in emoteEntryParent)
		{
			Vector2 childScreenPos = RectTransformUtility.WorldToScreenPoint(null, child.position);
			if (Vector2.Distance(mousePos, childScreenPos) < _interactionDistance * _scaleSetting.GetScale())
			{
				shouldShow = true;
				break;
			}
		}
		if (shouldShow)
		{
			Open();
		}
		else
		{
			Close();
		}
	}

	private void AddEmote(SteamItem steamItem)
	{
		EmoteDonutEntry newEmote = UnityEngine.Object.Instantiate(emoteEntryPrefab, emoteEntryParent);
		newEmote.SetItem(steamItem);
		newEmote.emoteSpawner = emoteSpawner;
		IDtoEmoteEntry.Add(steamItem.SteamItemDefId, newEmote);
		if (!isOpen)
		{
			newEmote.gameObject.SetActive(value: false);
		}
		RearrangeEmotes();
		steamItem.IsEquipped = true;
		SaveToPlayerPrefs();
		steamItem.OnItemUpdated?.Invoke();
	}

	private void RemoveEmote(SteamItem steamItem)
	{
		UnityEngine.Object.Destroy(IDtoEmoteEntry[steamItem.SteamItemDefId].gameObject);
		IDtoEmoteEntry.Remove(steamItem.SteamItemDefId);
		steamItem.IsEquipped = false;
		SaveToPlayerPrefs();
		RearrangeEmotes();
		steamItem.OnItemUpdated?.Invoke();
	}

	public void Validate()
	{
		if (!PlayerPrefs.HasKey("EQUIPPED_EMOTES"))
		{
			return;
		}
		string equippedItems = PlayerPrefs.GetString("EQUIPPED_EMOTES");
		if (string.IsNullOrEmpty(equippedItems))
		{
			return;
		}
		List<int> ids = equippedItems.Split(',').Select(int.Parse).ToList();
		List<SteamItem> equippableEmotes = CatInventory.Instance.Items.Where((SteamItem item) => ids.Contains(item.SteamItemDefId) && item.ItemAmount > 0 && item.ItemSlot == "emote").ToList();
		foreach (int id in IDtoEmoteEntry.Keys.ToList())
		{
			if (!equippableEmotes.Any((SteamItem item) => item.SteamItemDefId == id))
			{
				SteamItem steamItem = CatInventory.Instance.Items.FirstOrDefault((SteamItem item) => item.SteamItemDefId == id);
				if (steamItem != null)
				{
					RemoveEmote(steamItem);
				}
			}
		}
	}

	private void SaveToPlayerPrefs()
	{
		PlayerPrefs.SetString("EQUIPPED_EMOTES", string.Join(",", IDtoEmoteEntry.Keys));
		PlayerPrefs.Save();
	}

	private void RearrangeEmotes()
	{
		float topAngle = 20 * IDtoEmoteEntry.Count;
		List<EmoteDonutEntry> entries = IDtoEmoteEntry.Values.ToList();
		for (int index = 0; index < entries.Count; index++)
		{
			EmoteDonutEntry emoteDonutEntry = entries[index];
			float rad = (float)index / (float)(entries.Count - 1) * topAngle * ((float)Math.PI / 180f);
			rad += (0f - topAngle) / 2f * ((float)Math.PI / 180f);
			if (entries.Count < 2)
			{
				rad = 0f;
			}
			emoteDonutEntry.transform.localPosition = new Vector3(Mathf.Sin(rad), Mathf.Cos(rad), 0f) * radius;
		}
	}

	public void Open()
	{
		if (_menu.activeInHierarchy || TransparentWindow.Instance.GamingModeEnabled)
		{
			return;
		}
		isOpen = true;
		foreach (EmoteDonutEntry value in IDtoEmoteEntry.Values)
		{
			value.gameObject.SetActive(value: true);
		}
	}

	public void Close()
	{
		if (!isOpen)
		{
			return;
		}
		isOpen = false;
		foreach (EmoteDonutEntry value in IDtoEmoteEntry.Values)
		{
			value.gameObject.SetActive(value: false);
		}
	}

	public void ToggleItem(SteamItem steamItem)
	{
		if (IDtoEmoteEntry.Keys.Contains(steamItem.SteamItemDefId))
		{
			RemoveEmote(steamItem);
		}
		else if (maxEmoteCount > IDtoEmoteEntry.Count)
		{
			AddEmote(steamItem);
		}
	}
}
