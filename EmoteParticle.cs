using System.Collections;
using BongoCat;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class EmoteParticle : MonoBehaviour
{
	[SerializeField]
	private Image emoteImage;

	public void SetEmote(SteamItem steamItem)
	{
		emoteImage.sprite = steamItem.Icon;
	}

	private IEnumerator Start()
	{
		float random = Random.Range(0.8f, 1f);
		base.transform.DOMove(base.transform.position + new Vector3(0f, 450f * random, 0f), 3f * random);
		yield return new WaitForSeconds(2f * random);
		emoteImage.DOFade(0f, 1f * random);
		yield return new WaitForSeconds(1f * random);
		Object.Destroy(base.gameObject);
	}
}
