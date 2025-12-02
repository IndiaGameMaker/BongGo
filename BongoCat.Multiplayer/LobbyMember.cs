using System;
using System.Collections.Generic;
using IroxGames.StoreFronts.Steam;
using Steamworks;
using UnityEngine;
using Vfx;

namespace BongoCat.Multiplayer;

public class LobbyMember : MonoBehaviour
{
	private CSteamID _steamId;

	private SteamNetworkingIdentity _networkingIdentity;

	private LobbyListEntry _lobbyListEntry;

	[SerializeField]
	private Cat _cat;

	[SerializeField]
	private CatCosmeticsMultiplayer _cosmetics;

	[SerializeField]
	private CatSpeech _catSpeech;

	[SerializeField]
	private EmoteSpawner _emoteSpawner;

	[SerializeField]
	private PlayerNameTag _nameTag;

	[SerializeField]
	private MultiplayerItemHandler _multiplayerItemHandler;

	[SerializeField]
	private LobbyListEntry _lobbyListEntryPrefab;

	[SerializeField]
	private Draggable _draggable;

	private const int CAT_VISUAL_TRANSFORM_WIDTH = 156;

	private const string HAT_ITEMSLOT_KEY = "hat";

	private const string SKIN_ITEMSLOT_KEY = "skin";

	private bool _isHidden;

	public bool IsHidden
	{
		get
		{
			return _isHidden;
		}
		set
		{
			_isHidden = value;
			_cat.gameObject.SetActive(!_isHidden);
		}
	}

	public bool CatActivated
	{
		get
		{
			if ((bool)_cat)
			{
				return _cat.gameObject.activeSelf;
			}
			return false;
		}
	}

	public Cat Cat => _cat;

	public CatCosmeticsMultiplayer CatCosmetics => _cosmetics;

	public CatSpeech CatSpeech => _catSpeech;

	public EmoteSpawner EmoteSpawner => _emoteSpawner;

	public CSteamID SteamId => _steamId;

	public ulong SteamId64 => _steamId.m_SteamID;

	public SteamNetworkingIdentity NetworkingIdentity => _networkingIdentity;

	public LobbyListEntry LobbyListEntry => _lobbyListEntry;

	public MultiplayerItemHandler MultiplayerItemHandler => _multiplayerItemHandler;

	public void Init(CSteamID steamId, Transform lobbyListEntryRoot)
	{
		if (steamId.IsValid())
		{
			_steamId = steamId;
			_networkingIdentity = default(SteamNetworkingIdentity);
			_networkingIdentity.SetSteamID(_steamId);
			_lobbyListEntry = global::UnityEngine.Object.Instantiate(_lobbyListEntryPrefab, lobbyListEntryRoot);
			_lobbyListEntry.SetData(steamId, isOwner: false);
			LobbyListEntry lobbyListEntry = _lobbyListEntry;
			lobbyListEntry.OnToggleVisibility = (Action<bool>)Delegate.Combine(lobbyListEntry.OnToggleVisibility, new Action<bool>(OnToggleVisibility));
			_nameTag.Init(_steamId);
		}
	}

	public void FetchCosmetics(CSteamID lobbyId)
	{
		string hat = SteamMatchmaking.GetLobbyMemberData(lobbyId, SteamId, "hat");
		string skin = SteamMatchmaking.GetLobbyMemberData(lobbyId, SteamId, "skin");
		if (!string.IsNullOrWhiteSpace(hat) && !string.IsNullOrWhiteSpace(skin))
		{
			if (int.TryParse(hat, out var hatItemId))
			{
				EquipCosmetic("hat", hatItemId);
			}
			if (int.TryParse(skin, out var skinItemId))
			{
				EquipCosmetic("skin", skinItemId);
			}
		}
	}

	private void EquipCosmetic(string itemSlot, int itemId)
	{
		if (!CatActivated && !IsHidden)
		{
			ActivateCat();
		}
		if (itemId == -1)
		{
			CatCosmetics.UnequipItem(itemSlot);
		}
		else
		{
			CatCosmetics.EquipItem(new SteamItem(new SteamItemDef_t(itemId)));
		}
	}

	public void ReparentAndPositionCat(Transform parent)
	{
		List<RectTransform> otherCats = new List<RectTransform>();
		foreach (Transform child in parent)
		{
			otherCats.Add(child as RectTransform);
		}
		_cat.transform.SetParent(parent);
		DisplayInfo mainWindow = Screen.mainWindowDisplayInfo;
		int maxCatsForScreenWidth = Mathf.CeilToInt((float)(mainWindow.width / 156) * SettingsManager.Instance.CatScaleSetting.GetRealScaleFactor());
		if (otherCats.Count > maxCatsForScreenWidth)
		{
			PositionCatRandomly();
			return;
		}
		MainCat mainCat = global::UnityEngine.Object.FindAnyObjectByType<MainCat>();
		RectTransform mainCatTransform = mainCat.transform as RectTransform;
		if (!mainCatTransform)
		{
			PositionCatRandomly();
			return;
		}
		int catWidth = Mathf.CeilToInt(156f * SettingsManager.Instance.CatScaleSetting.GetRealScaleFactor());
		int catHeight = Mathf.CeilToInt(156f * SettingsManager.Instance.CatScaleSetting.GetRealScaleFactor());
		Vector3 mainCatPos = mainCat.transform.position;
		Queue<Vector2Int> unexplored = new Queue<Vector2Int>();
		unexplored.Enqueue(new Vector2Int((int)mainCatPos.x, (int)mainCatPos.y));
		HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
		RectTransform catTransform = _cat.transform as RectTransform;
		Rect rect = default(Rect);
		Rect otherRect = default(Rect);
		Vector2Int node;
		while (unexplored.TryDequeue(out node))
		{
			rect.Set(node.x, node.y, catWidth, catHeight);
			bool overlapFound = false;
			foreach (RectTransform otherCat in otherCats)
			{
				otherRect.Set(otherCat.position.x, otherCat.position.y, catWidth, catHeight);
				if (rect.Overlaps(otherRect))
				{
					overlapFound = true;
					break;
				}
			}
			otherRect.Set(mainCatTransform.position.x, mainCatTransform.position.y, catWidth, catHeight);
			if (rect.Overlaps(otherRect))
			{
				overlapFound = true;
			}
			if (!overlapFound)
			{
				catTransform.position = new Vector3(node.x, node.y);
				_draggable.FetchRelativePos();
				return;
			}
			Vector2Int left = node + Vector2Int.left * catWidth;
			if (mainWindow.workArea.Contains(left) && !visited.Contains(left))
			{
				unexplored.Enqueue(left);
			}
			Vector2Int right = node + Vector2Int.right * catWidth;
			if (mainWindow.workArea.Contains(right) && !visited.Contains(right))
			{
				unexplored.Enqueue(right);
			}
			visited.Add(node);
		}
		PositionCatRandomly();
	}

	private void PositionCatRandomly()
	{
		DisplayInfo mainWindow = Screen.mainWindowDisplayInfo;
		_cat.transform.position = new Vector3(global::UnityEngine.Random.Range(mainWindow.workArea.xMin, mainWindow.workArea.xMax), global::UnityEngine.Random.Range(mainWindow.workArea.yMin, mainWindow.workArea.yMax), 0f);
		_draggable.FetchRelativePos();
	}

	public void ActivateCat()
	{
		_cat.gameObject.SetActive(value: true);
	}

	private void OnToggleVisibility(bool isVisible)
	{
		IsHidden = !isVisible;
	}

	private void OnDestroy()
	{
		if (!SteamManager.ShuttingDown)
		{
			LobbyListEntry lobbyListEntry = _lobbyListEntry;
			lobbyListEntry.OnToggleVisibility = (Action<bool>)Delegate.Remove(lobbyListEntry.OnToggleVisibility, new Action<bool>(OnToggleVisibility));
			if ((bool)_lobbyListEntry)
			{
				global::UnityEngine.Object.Destroy(_lobbyListEntry.gameObject);
			}
			if ((bool)_cat)
			{
				global::UnityEngine.Object.Destroy(_cat.gameObject);
			}
		}
	}
}
