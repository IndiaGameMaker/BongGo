using System;
using System.Collections;
using System.Collections.Generic;
using BongoCat.Localizer;
using TMPro;
using UnityEngine;
using Vfx;

namespace BongoCat;

public class ScaleSetting : MonoBehaviour
{
	[SerializeField]
	private MainScreenSetting _mainScreenSetting;

	[SerializeField]
	private List<float> _scales;

	private int _index;

	[SerializeField]
	private TMP_Text _text;

	[SerializeField]
	private List<Scaler> _scalers;

	private const string KEY = "Scale";

	public int Index => _index;

	private IEnumerator Start()
	{
		yield return null;
		_scales = RealWindowScale.Instance.GetScales(_scales);
		float scale = PlayerPrefs.GetFloat("Scale", 1f);
		_index = _scales.IndexOf(scale);
		if (_index == -1)
		{
			_index = 0;
			for (int i = 0; i < _scales.Count && !(_scales[i] >= scale); i++)
			{
				_index = i;
			}
		}
		_mainScreenSetting.ScreenSwitched += UpdateScale;
		UpdateScale();
	}

	public void ToggleForward()
	{
		_index = (_index + 1) % _scales.Count;
		UpdateScale();
	}

	public void ToggleBackward()
	{
		_index = (_index - 1 + _scales.Count) % _scales.Count;
		UpdateScale();
	}

	private void UpdateScale()
	{
		float scale = _scales[_index];
		foreach (Scaler scaler in _scalers)
		{
			scaler.SetScale(_index);
		}
		PlayerPrefs.SetFloat("Scale", scale);
		PlayerPrefs.Save();
		_text.text = string.Format("{0} {1:G3}x", Loca.Instance.Get("Scale"), scale);
	}

	public void ResetScale()
	{
		_index = 2;
		UpdateScale();
	}

	public List<float> GetAvailableScales()
	{
		return _scales;
	}

	public float GetRealScaleFactor()
	{
		int windowHeight = (int)(450f * (Screen.dpi / 96f) * _scales[_index]);
		windowHeight = Math.Min(Screen.mainWindowDisplayInfo.height, windowHeight);
		float realScale = (float)windowHeight / 450f;
		if (!((double)realScale <= 0.01))
		{
			return realScale;
		}
		return 1f;
	}

	public void AddScaler(Scaler scaler)
	{
		_scalers.Add(scaler);
	}

	public void RemoveScaler(Scaler scaler)
	{
		_scalers.Remove(scaler);
	}

	public void UpdateIndex(int index)
	{
		_index = index;
		UpdateScale();
	}
}
