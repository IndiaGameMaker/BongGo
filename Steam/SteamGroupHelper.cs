using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BongoCat;
using IroxGames.StoreFronts.Steam;
using Steamworks;
using UnityEngine;

namespace Steam;

public class SteamGroupHelper : MonoBehaviour
{
	[Serializable]
	public struct GameFollowReward
	{
		public ulong GameGroupId;

		public int RewardItemId;
	}

	[SerializeField]
	private List<GameFollowReward> _gameFollowRewards;

	private Dictionary<ulong, int> _gameFollowRewardsDict = new Dictionary<ulong, int>();

	private Dictionary<ulong, Coroutine> _runningRoutines = new Dictionary<ulong, Coroutine>();

	public static SteamGroupHelper Instance;

	private void Awake()
	{
		Instance = this;
		foreach (GameFollowReward reward in _gameFollowRewards)
		{
			if (reward.RewardItemId >= 0)
			{
				_gameFollowRewardsDict.Add(reward.GameGroupId, reward.RewardItemId);
			}
		}
	}

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => SteamManager.s_EverInitialized);
		yield return new WaitUntil(() => PromoItemChecker.Instance.IsInitialized);
		foreach (GameFollowReward reward in _gameFollowRewards)
		{
			if (IsFollowingGame(reward.GameGroupId))
			{
				PromoItemChecker.Instance.GrantPromoItem(reward.RewardItemId);
			}
		}
	}

	public void ClickedFollowButton(ulong gameId)
	{
		if (!_runningRoutines.ContainsKey(gameId) && _gameFollowRewardsDict.ContainsKey(gameId))
		{
			_runningRoutines[gameId] = StartCoroutine(FollowChecker(gameId, _gameFollowRewardsDict[gameId]));
		}
	}

	public void ClickedFollowButton(ulong gameId, int itemId)
	{
		if (!_runningRoutines.ContainsKey(gameId) && _gameFollowRewardsDict.ContainsKey(gameId))
		{
			_runningRoutines[gameId] = StartCoroutine(FollowChecker(gameId, itemId));
		}
	}

	private IEnumerator FollowChecker(ulong gameId, int itemId)
	{
		while (true)
		{
			if (SteamManager.ShuttingDown)
			{
				yield break;
			}
			if (CatInventory.Instance.Items.Any((SteamItem item) => item.SteamItemDefId == itemId && item.ItemAmount > 0))
			{
				break;
			}
			if (IsFollowingGame(gameId))
			{
				PromoItemChecker.Instance.GrantPromoItem(itemId);
			}
			yield return new WaitForSeconds(60f);
		}
		_runningRoutines.Remove(gameId);
	}

	public bool IsFollowingGame(ulong gameGroupId)
	{
		return SteamFriends.IsUserInSource(SteamUser.GetSteamID(), new CSteamID(gameGroupId));
	}
}
