using System.Collections;
using BongoCat.OSSpecific.Windows;
using UnityEngine;

namespace BongoCat;

public class ColorKeyFix : MonoBehaviour
{
	[SerializeField]
	private PlayerPrefsToggle _toggle;

	[SerializeField]
	private PlayerPrefsToggle _controllerSupportToggle;

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => TransparentWindow.Instance.Initialized);
		yield return null;
		TransparentWindow.Instance.SetUseColorKey(_toggle.Value);
		_toggle.OnToggleUpdated.AddListener(OnToggleUpdated);
		Debug.Log($"ColorKeyFix enabled: {_toggle.Value}");
	}

	private void OnToggleUpdated(bool value)
	{
		TransparentWindow.Instance.SetUseColorKey(value);
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.F3))
		{
			_controllerSupportToggle.Value = false;
			_toggle.Toggle();
		}
	}
}
