using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BongoCat.SteamJsonParser;
using UnityEngine;
using UnityEngine.UI;

namespace BongoCat;

public class BongoDex : MonoBehaviour
{
	[SerializeField]
	private ItemCollection _collectionPrefab;

	[SerializeField]
	private Transform _uiRoot;

	[SerializeField]
	private CatInventory _catInventory;

	[SerializeField]
	private GameObject _inventoryContentUi;

	[SerializeField]
	private GameObject _bongodexContentUi;

	[SerializeField]
	private Image _chestIcon;

	[SerializeField]
	private CollectionNames _collectionNames;

	private Dictionary<string, List<SteamItem>> _eventItemsDict = new Dictionary<string, List<SteamItem>>();

	private Dictionary<QualityCategory, List<SteamItem>> _baseItemsDict = new Dictionary<QualityCategory, List<SteamItem>>();

	private Dictionary<string, ItemCollection> _collections = new Dictionary<string, ItemCollection>();

	private const string INDIE_DEMO_KEY = "Indie Demo";

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => _catInventory.IsInitialized);
		yield return new WaitUntil(() => _catInventory.Items.Count > 0);
		foreach (SteamItem item2 in _catInventory.Items)
		{
			if (!string.IsNullOrEmpty(item2.CollabTag))
			{
				string collectionName4 = _collectionNames.GetDisplayName(item2.CollabTag);
				if (!_eventItemsDict.ContainsKey(collectionName4))
				{
					_eventItemsDict.Add(collectionName4, new List<SteamItem>());
				}
				_eventItemsDict[collectionName4].Add(item2);
			}
			else if (!string.IsNullOrEmpty(item2.EventTag))
			{
				string collectionName3 = _collectionNames.GetDisplayName(item2.EventTag);
				if (!_eventItemsDict.ContainsKey(collectionName3))
				{
					_eventItemsDict.Add(collectionName3, new List<SteamItem>());
				}
				_eventItemsDict[collectionName3].Add(item2);
			}
			else if (item2.ItemSlot == "emote")
			{
				string collectionName2 = _collectionNames.GetDisplayName(item2.ItemSlot);
				if (!_eventItemsDict.ContainsKey(collectionName2))
				{
					_eventItemsDict.Add(collectionName2, new List<SteamItem>());
				}
				_eventItemsDict[collectionName2].Add(item2);
			}
			else
			{
				if (!_baseItemsDict.ContainsKey(item2.QualityCategory))
				{
					_baseItemsDict.Add(item2.QualityCategory, new List<SteamItem>());
				}
				_baseItemsDict[item2.QualityCategory].Add(item2);
			}
		}
		yield return new WaitUntil(() => _catInventory.WasLoadedFromSteam);
		List<KeyValuePair<string, List<SteamItem>>> sortedCollections = (from pair in _eventItemsDict.ToList()
			orderby _collectionNames.GetIndex(pair.Key)
			select pair).ToList();
		for (int i = 4; i >= 0; i--)
		{
			ItemCollection collection = global::UnityEngine.Object.Instantiate(_collectionPrefab, _uiRoot);
			CollectionNames collectionNames = _collectionNames;
			QualityCategory qualityCategory = (QualityCategory)i;
			string collectionName = collectionNames.GetDisplayName(qualityCategory.ToString());
			collection.CreateCollection(collectionName, _baseItemsDict[(QualityCategory)i], isPartOfBongoDex: true);
			_collections.Add(collectionName, collection);
		}
		foreach (KeyValuePair<string, List<SteamItem>> pair2 in sortedCollections)
		{
			if (_eventItemsDict[pair2.Key].Count((SteamItem item) => item.ItemAmount > 0 || !item.HideUntilReceived) != 0)
			{
				if (pair2.Key == "Indie Demo")
				{
					CreateIndieDemoCollection();
					continue;
				}
				ItemCollection collection2 = global::UnityEngine.Object.Instantiate(_collectionPrefab, _uiRoot);
				collection2.CreateCollection(pair2.Key, _eventItemsDict[pair2.Key], isPartOfBongoDex: true);
				_collections.Add(pair2.Key, collection2);
			}
		}
	}

	private void CreateIndieDemoCollection()
	{
		_chestIcon.enabled = false;
		if (!_eventItemsDict.ContainsKey("Indie Demo"))
		{
			return;
		}
		ItemCollection collection = global::UnityEngine.Object.Instantiate(_collectionPrefab, _uiRoot);
		collection.CreateCollection("Indie Demo", _eventItemsDict["Indie Demo"], isPartOfBongoDex: true);
		_collections.Add("Indie Demo", collection);
		if (collection.CollectionItems.Any((InventoryItem item) => item.SteamItem.ItemAmount == 0 && item.SteamItem.IsActivePromo))
		{
			_chestIcon.enabled = true;
		}
		foreach (InventoryItem collectionItem in collection.CollectionItems)
		{
			SteamItem steamItem = collectionItem.SteamItem;
			steamItem.OnItemUpdated = (Action)Delegate.Combine(steamItem.OnItemUpdated, new Action(OnIndieDemoCollectionUpdated));
		}
	}

	private void OnIndieDemoCollectionUpdated()
	{
		if (_collections.TryGetValue("Indie Demo", out var indieDemoCollection) && indieDemoCollection.CollectionItems.All((InventoryItem item) => item.SteamItem.ItemAmount > 0))
		{
			_chestIcon.enabled = false;
		}
	}

	public void Toggle()
	{
		bool enableUi = !_bongodexContentUi.activeInHierarchy;
		_inventoryContentUi.SetActive(!enableUi);
		_bongodexContentUi.SetActive(enableUi);
	}
}
