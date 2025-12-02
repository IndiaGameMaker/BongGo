using BongoCat;
using BongoCat.Multiplayer;
using UnityEngine;
using UnityEngine.UI;

public class EmoteDonutEntry : MonoBehaviour
{
	[SerializeField]
	private Image image;

	public EmoteSpawner emoteSpawner;

	private SteamItem _steamItem;

	public void SetItem(SteamItem steamItem)
	{
		_steamItem = steamItem;
		image.sprite = steamItem.Icon;
	}

	public void SpawnEmoteParticle()
	{
		emoteSpawner.SpawnEmoteParticle(_steamItem);
		SteamMultiplayer.Instance.SendEmote(_steamItem);
	}
}
