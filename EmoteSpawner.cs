using System.Linq;
using BongoCat;
using UnityEngine;

public class EmoteSpawner : MonoBehaviour
{
	[SerializeField]
	private EmoteParticle emoteParticlePrefab;

	public void SpawnEmoteParticle(SteamItem steamItem)
	{
		if (steamItem != null)
		{
			EmoteParticle emoteParticle = Object.Instantiate(emoteParticlePrefab, base.transform);
			emoteParticle.transform.localScale = new Vector3(1f / emoteParticle.transform.lossyScale.x, 1f / emoteParticle.transform.lossyScale.y, 1f / emoteParticle.transform.lossyScale.z);
			emoteParticle.transform.position = base.transform.position + new Vector3(Random.Range(-25, 25), 0f, 0f);
			emoteParticle.SetEmote(steamItem);
		}
	}

	public void SpawnMultiplayerEmote(string emoteID)
	{
		if (!SettingsManager.Instance.HideEmotesSetting.Value && base.gameObject.activeInHierarchy && int.TryParse(emoteID, out var id))
		{
			SteamItem emote = CatInventory.Instance.Items.FirstOrDefault((SteamItem item) => item.SteamItemDefId == id);
			if (emote != null)
			{
				SpawnEmoteParticle(emote);
			}
		}
	}
}
