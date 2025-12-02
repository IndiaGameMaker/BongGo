using System.Collections;
using BongoCat;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Vfx;

public class CatSpeech : MonoBehaviour
{
	[SerializeField]
	private TMP_Text _speechText;

	public void ShowSpeech()
	{
		base.gameObject.SetActive(value: true);
		StopAllCoroutines();
		StartCoroutine(DoShowSpeech());
	}

	public void ShowSpeech(string speech)
	{
		_speechText.text = speech;
		ShowSpeech();
	}

	private void OnDisable()
	{
		base.gameObject.SetActive(value: false);
	}

	private IEnumerator DoShowSpeech()
	{
		float catScale = SettingsManager.Instance.CatScaleSetting.GetRealScaleFactor();
		base.transform.DOKill();
		base.transform.localScale = new Vector3(0.4f, 0.8f, 0.8f) * catScale;
		base.transform.DOScale(Vector3.one * catScale, 0.15f).SetEase(Ease.OutQuad);
		yield return new WaitForSeconds(2f);
		base.transform.DOScale(new Vector3(0.3f, 0.8f, 0.8f) * catScale, 0.15f).SetEase(Ease.InQuad);
		yield return new WaitForSeconds(0.15f);
		base.gameObject.SetActive(value: false);
	}
}
