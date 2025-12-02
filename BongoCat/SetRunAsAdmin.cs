using System;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Principal;
using BongoCat.Localizer;
using Microsoft.Win32;
using UnityEngine;

namespace BongoCat;

public class SetRunAsAdmin : MonoBehaviour
{
	[SerializeField]
	private ToggleGameObject _toggle;

	[SerializeField]
	private SetAutoStart _autoStart;

	[SerializeField]
	private OptionAvailability _option;

	[SerializeField]
	private LocalizedText _tooltipText;

	private RegistryKey _rk;

	private bool _isAdminUser;

	private List<string> _adminIdentifiers = new List<string>
	{
		"BUILTIN\\Administrators", "BUILTIN\\Administrateurs", "BUILTIN\\Administratoren", "VORDEFINIERT\\Administratoren", "BUILTIN\\Администраторы", "BUILTIN\\Administradores", "BUILTIN\\Administratorzy", "BUILTIN\\Administratorer", "BUILTIN\\Administratörer", "INGEBOUWD\\Administrators",
		"BUILTIN\\Rendszergazdák", "BUILTIN\\Järjestelmänvalvojat"
	};

	private string _key => AppDomain.CurrentDomain.BaseDirectory + "\\" + Global.Exe;

	private void Awake()
	{
		_isAdminUser = IsAdmin();
		MonoBehaviour.print($"[Admin Mode] User is admin group: {_isAdminUser}");
	}

	private void OnEnable()
	{
		if (!_isAdminUser)
		{
			_option.DisableOption();
			_tooltipText.UpdateKey("AdminModeTooltipDisabled");
		}
		_rk = Registry.CurrentUser.CreateSubKey("SOFTWARE\\Microsoft\\Windows NT\\CurrentVersion\\AppCompatFlags\\Layers", writable: true);
		if (!_isAdminUser)
		{
			_rk.SetValue(_key, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE");
		}
		string keyValue = (string)_rk.GetValue(_key);
		bool isActive = keyValue?.Contains("RUNASADMIN") ?? false;
		if (keyValue == null)
		{
			_rk.SetValue(_key, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE");
			Application.OpenURL($"steam://run/{3419430}");
			Application.Quit();
			return;
		}
		if (!keyValue.Contains("DISABLEDXMAXIMIZEDWINDOWEDMODE"))
		{
			_rk.SetValue(_key, isActive ? "~ DISABLEDXMAXIMIZEDWINDOWEDMODE RUNASADMIN" : "~ DISABLEDXMAXIMIZEDWINDOWEDMODE");
			Application.OpenURL($"steam://run/{3419430}");
			Application.Quit();
			return;
		}
		_toggle.SetActive(isActive);
		if (isActive)
		{
			_autoStart.FullyDisable();
		}
		Debug.Log($"[Admin Mode] Admin mode enabled: {isActive}");
	}

	public void ToggleAdminMode()
	{
		string keyValue = (string)_rk.GetValue(_key);
		if (keyValue != null && keyValue.Contains("RUNASADMIN"))
		{
			_autoStart.EnableOption();
			_rk.SetValue(_key, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE");
			Application.OpenURL($"steam://run/{3419430}");
			Application.Quit();
		}
		else if (!Application.isEditor && _isAdminUser)
		{
			_autoStart.FullyDisable();
			_rk.SetValue(_key, "~ DISABLEDXMAXIMIZEDWINDOWEDMODE RUNASADMIN");
			Application.OpenURL($"steam://run/{3419430}");
			Application.Quit();
		}
	}

	private bool IsAdmin()
	{
		WindowsPrincipal principal = new WindowsPrincipal(WindowsIdentity.GetCurrent());
		foreach (string adminId in _adminIdentifiers)
		{
			if (principal.IsInRole(adminId))
			{
				return true;
			}
		}
		foreach (WindowsBuiltInRole role2 in Enum.GetValues(typeof(WindowsBuiltInRole)))
		{
			if (role2 != WindowsBuiltInRole.Administrator && principal.IsInRole(role2))
			{
				return false;
			}
		}
		string[] obj = (string[])principal.GetType().GetField("m_roles", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(principal);
		string actualRoles = "";
		string[] array = obj;
		foreach (string role in array)
		{
			actualRoles = actualRoles + "\n" + role + " ";
		}
		Debug.Log("[Admin Mode] User has roles: " + actualRoles);
		return false;
	}
}
