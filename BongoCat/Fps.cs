using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace BongoCat;

public class Fps : MonoBehaviour
{
	private const string KEY = "FPS";

	private List<int> _options = new List<int> { 15, 30, 60 };

	private int _index;

	[SerializeField]
	private TMP_Text _text;

	private void Awake()
	{
		Application.runInBackground = true;
		int fps = PlayerPrefs.GetInt("FPS", 60);
		_index = Mathf.Max(0, _options.IndexOf(fps));
		UpdateValue();
	}

	public void ToggleForward()
	{
		_index = (_index + 1) % _options.Count;
		UpdateValue();
	}

	private void UpdateValue()
	{
		int fps = _options[_index];
		PlayerPrefs.SetInt("FPS", fps);
		PlayerPrefs.Save();
		_text.text = $"FPS: {fps}";
		Application.targetFrameRate = fps;
	}

	public void ToggleBackward()
	{
		_index = (_index - 1 + _options.Count) % _options.Count;
		UpdateValue();
	}
}
