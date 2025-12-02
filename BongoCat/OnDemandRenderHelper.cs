using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace BongoCat;

public class OnDemandRenderHelper : MonoBehaviour
{
	public static OnDemandRenderHelper Instance;

	private PlayerPrefsToggle _catBobbing;

	private int _renderDemand;

	private bool _canPauseRendering;

	private void Awake()
	{
		Instance = this;
	}

	private IEnumerator Start()
	{
		_catBobbing = SettingsManager.Instance.CatBobbing;
		yield return new WaitUntil(() => CatInventory.Instance.WasLoadedFromSteam);
		TryPauseRendering();
		_catBobbing.OnToggleUpdated.AddListener(OnCatBobbingToggle);
		if (_catBobbing.Value)
		{
			ResumeRendering();
		}
	}

	public void ResumeRenderingForDuration(float duration)
	{
		StartCoroutine(ResumeRenderingForDurationRoutine(duration));
	}

	private IEnumerator ResumeRenderingForDurationRoutine(float duration)
	{
		ResumeRendering();
		yield return new WaitForSeconds(duration);
		TryPauseRendering();
	}

	public void OnCatBobbingToggle(bool toggle)
	{
		if (toggle)
		{
			ResumeRendering();
		}
	}

	public void TryPauseRendering()
	{
		if (_canPauseRendering)
		{
			_renderDemand = Mathf.Max(0, _renderDemand - 1);
			if (_renderDemand <= 0 && !_catBobbing.Value)
			{
				OnDemandRendering.renderFrameInterval = 100000;
			}
		}
	}

	public void ResumeRendering()
	{
		if (_canPauseRendering)
		{
			_renderDemand++;
			OnDemandRendering.renderFrameInterval = 1;
		}
	}

	private void OnApplicationFocus(bool hasFocus)
	{
		if (!hasFocus)
		{
			_canPauseRendering = true;
		}
	}
}
