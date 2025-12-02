using System.Collections;
using IroxGames.StoreFronts.Steam;
using Steam;
using UnityEngine;

namespace BongoCat;

public class EventBanner : MonoBehaviour
{
	[SerializeField]
	private GameObject _popupMessage;

	[SerializeField]
	private string _steamUrl = "steam://openurl/https://store.steampowered.com/app/3590650?utm_source=game&utm_medium=followButton";

	[SerializeField]
	private string _youTubeUrl = "https://www.youtube.com/watch?v=KavTrZIB12Y";

	private ulong _groupFollowId = 103582791475173126uL;

	[SerializeField]
	private int _youTubeItemId;

	[SerializeField]
	private int _followItemId;

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => SteamManager.s_EverInitialized);
		yield return new WaitUntil(() => PromoItemChecker.Instance.IsInitialized);
		Debug.Log("EventBanner | initialized");
		if (SteamGroupHelper.Instance.IsFollowingGame(_groupFollowId))
		{
			PromoItemChecker.Instance.GrantPromoItem(_followItemId);
		}
	}

	public void OpenPopUp()
	{
		_popupMessage.SetActive(value: true);
	}

	public void OpenYouTube()
	{
		PromoItemChecker.Instance.GrantPromoItemDelayed(_youTubeItemId, 5f);
		Application.OpenURL(_youTubeUrl);
	}

	public void OpenSteamPage()
	{
		SteamGroupHelper.Instance.ClickedFollowButton(_groupFollowId, _followItemId);
		Application.OpenURL(_steamUrl);
		_popupMessage.SetActive(value: false);
	}
}
