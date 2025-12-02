using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace BongoCat;

public class RealWindowScale : MonoBehaviour
{
	private int _windowHeight = 450;

	[NonSerialized]
	public float Scaling = 1f;

	[NonSerialized]
	public float RealScaling = 1f;

	public static RealWindowScale Instance;

	private void Awake()
	{
		Instance = this;
	}

	public List<float> GetScales(List<float> originalScales)
	{
		List<float> updatedScales = new List<float>();
		foreach (float scale in originalScales)
		{
			if ((int)(450f * (Screen.dpi / 96f) * scale) <= Screen.mainWindowDisplayInfo.height)
			{
				updatedScales.Add(scale);
			}
		}
		if (updatedScales.Count == 0)
		{
			updatedScales.Add(1f);
		}
		updatedScales = updatedScales.OrderBy((float x) => x).ToList();
		float maxScale = (float)Screen.mainWindowDisplayInfo.height / (650f * (Screen.dpi / 96f));
		List<float> list = updatedScales;
		if (maxScale - list[list.Count - 1] > 0.1f)
		{
			updatedScales.Add(maxScale);
		}
		return updatedScales;
	}

	public void SetScale(float scaling)
	{
		Scaling = scaling;
		_windowHeight = (int)(450f * (Screen.dpi / 96f) * Scaling);
		_windowHeight = Math.Min(Screen.mainWindowDisplayInfo.height, _windowHeight);
	}
}
