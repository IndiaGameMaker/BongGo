using System;
using System.IO;
using BongoCat.Localizer;
using Microsoft.Win32;
using UnityEngine;

namespace BongoCat;

public class SetAutoStart : MonoBehaviour
{
	[SerializeField]
	private ToggleGameObject _toggle;

	[SerializeField]
	private OptionAvailability _optionAvailability;

	[SerializeField]
	private LocalizedText _tooltipText;

	private RegistryKey _rk;

	private string _oldKey => AppDomain.CurrentDomain.BaseDirectory + "\\" + Global.Exe;

	private string _key => "BongoCat";

	private string _dataEntry => "\"" + AppDomain.CurrentDomain.BaseDirectory + "\\" + Global.Exe + "\"";

	public RegistryKey Rk
	{
		get
		{
			if (_rk == null)
			{
				_rk = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true);
			}
			return _rk;
		}
	}

	private void Start()
	{
		if (Rk.GetValue(Application.identifier) != null)
		{
			Rk.DeleteValue(Application.identifier, throwOnMissingValue: false);
		}
		if (Rk.GetValue(_oldKey) != null)
		{
			Rk.DeleteValue(_oldKey, throwOnMissingValue: false);
			Rk.SetValue(_key, _dataEntry);
		}
		bool isAutoStart = Rk.GetValue(_key) != null;
		_toggle.SetActive(isAutoStart);
		Debug.Log($"AutoStart enabled: {isAutoStart}");
	}

	public void ToggleAutoStart()
	{
		if (Rk.GetValue(_key) != null)
		{
			Rk.DeleteValue(_key, throwOnMissingValue: false);
		}
		else if (!Application.isEditor)
		{
			Rk.SetValue(_key, _dataEntry);
		}
	}

	public void FullyDisable()
	{
		_tooltipText.UpdateKey("AutostartTooltipDisabled");
		_optionAvailability.DisableOption();
		_toggle.SetActive(active: false);
		Rk.DeleteValue(_key, throwOnMissingValue: false);
	}

	public void EnableOption()
	{
		_tooltipText.UpdateKey("AutostartTooltip");
		_optionAvailability.EnableOption();
	}

	private void SetAutoStartUsingStartupFolder()
	{
		File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), Global.ShortCut));
	}

	private void RemoveAutoStartUsingStartupFolder()
	{
		string shortCutPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), Global.ShortCut);
		if (File.Exists(shortCutPath))
		{
			File.Delete(shortCutPath);
		}
	}
}
