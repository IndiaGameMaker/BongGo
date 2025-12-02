using UnityEngine;
using UnityEngine.Events;

namespace BongoCat;

public class PlayerPrefsToggle : MonoBehaviour
{
	[SerializeField]
	private string _playerPrefsKey;

	[SerializeField]
	private ToggleGameObject _toggle;

	[SerializeField]
	private bool _invert;

	[SerializeField]
	private bool _defaultValue;

	private bool _value;

	public UnityEvent<bool> OnToggleUpdated;

	public bool Value
	{
		get
		{
			return _value;
		}
		set
		{
			_value = value;
			PlayerPrefs.SetInt(_playerPrefsKey, _value ? 1 : 0);
			PlayerPrefs.Save();
			_toggle.SetActive(_invert ? (!_value) : _value);
			OnToggleUpdated?.Invoke(_value);
		}
	}

	private void Awake()
	{
		_value = PlayerPrefs.GetInt(_playerPrefsKey, _defaultValue ? 1 : 0) == 1;
		_toggle.SetActive(_invert ? (!_value) : _value);
		OnToggleUpdated?.Invoke(_value);
	}

	public void Toggle()
	{
		Value = !_value;
	}

	public void ToggleOn()
	{
		Value = true;
	}

	public void ToggleOff()
	{
		Value = false;
	}
}
