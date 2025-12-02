using System.Collections;
using IroxGames.StoreFronts.Steam;
using Steamworks;
using UnityEngine;

namespace Steam;

public class SteamGroupFinder : MonoBehaviour
{
	private IEnumerator Start()
	{
		yield return new WaitForSeconds(1f);
		yield return new WaitUntil(() => SteamManager.Initialized);
		int numClans = SteamFriends.GetClanCount();
		for (int i = 0; i < numClans; i++)
		{
			CSteamID clandId = SteamFriends.GetClanByIndex(i);
			Debug.Log($"Clan Name: {SteamFriends.GetClanName(clandId)} Clan Id: {clandId}");
		}
	}
}
