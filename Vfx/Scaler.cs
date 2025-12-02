using System.Collections;
using BongoCat;
using BongoCat.Localizer;
using TMPro;
using UnityEngine;

namespace Vfx;

public class Scaler : MonoBehaviour
{
	[SerializeField]
	private Transform _targetTransform;

	[SerializeField]
	private TMP_Text _text;

	private int _index;

	[SerializeField]
	private bool useShortText;

	[SerializeField]
	private bool _isMainCat;

	private IEnumerator Start()
	{
		yield return null;
		yield return null;
		_index = SettingsManager.Instance.CatScaleSetting.Index;
		UpdateScale();
		SettingsManager.Instance.ScaleAllCats.OnToggleUpdated.AddListener(OnScaleAllCats);
		OnScaleAllCats(SettingsManager.Instance.ScaleAllCats.Value);
	}

	private void OnScaleAllCats(bool toggle)
	{
		if (!_isMainCat)
		{
			if (toggle)
			{
				SettingsManager.Instance.CatScaleSetting.AddScaler(this);
			}
			else
			{
				SettingsManager.Instance.CatScaleSetting.RemoveScaler(this);
			}
		}
	}

	public void ToggleForward()
	{
		_index = (_index + 1) % SettingsManager.Instance.CatScaleSetting.GetAvailableScales().Count;
		if (SettingsManager.Instance.ScaleAllCats.Value)
		{
			SettingsManager.Instance.CatScaleSetting.UpdateIndex(_index);
		}
		else
		{
			UpdateScale();
		}
	}

	public void ToggleBackward()
	{
		_index = (_index - 1 + SettingsManager.Instance.CatScaleSetting.GetAvailableScales().Count) % SettingsManager.Instance.CatScaleSetting.GetAvailableScales().Count;
		if (SettingsManager.Instance.ScaleAllCats.Value)
		{
			SettingsManager.Instance.CatScaleSetting.UpdateIndex(_index);
		}
		else
		{
			UpdateScale();
		}
	}

	private void UpdateScale()
	{
		float scale = SettingsManager.Instance.CatScaleSetting.GetRealScaleFactor();
		if ((bool)_targetTransform)
		{
			int faceDir = 1;
			if ((double)_targetTransform.localScale.x < 0.1)
			{
				faceDir = -1;
			}
			_targetTransform.localScale = new Vector3((float)faceDir * scale, scale, scale);
		}
		if ((bool)_text)
		{
			_text.text = (useShortText ? scale.ToString("0.00") : string.Format("{0} {1:G3}x", Loca.Instance.Get("Scale"), scale));
		}
	}

	public void SetScale(int index)
	{
		_index = index;
		UpdateScale();
	}

	private void OnDestroy()
	{
		SettingsManager.Instance.ScaleAllCats.OnToggleUpdated.RemoveListener(OnScaleAllCats);
	}
}
