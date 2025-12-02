using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using WindowsSpecific;

namespace BongoCat.OSSpecific.Windows;

public class TransparentWindow : MonoBehaviour
{
	[SerializeField]
	private PlayerPrefsToggle _alwaysOnTop;

	[FormerlySerializedAs("_hideTaskbarIcon")]
	[SerializeField]
	private PlayerPrefsToggle _showTaskbarIcon;

	[SerializeField]
	private PlayerPrefsToggle _useColorKeyFix;

	[SerializeField]
	private GamingMode _gamingMode;

	private IntPtr _windowHandle;

	private bool _initialized;

	private IntPtr _topmostHwnd = WinApi.HWND_TOPMOST;

	private Camera _mainCamera;

	private bool _useColorKey;

	[SerializeField]
	private Color _transparentColor;

	private const uint COLOR_KEY_CODE = 9605778u;

	public static TransparentWindow Instance;

	[SerializeField]
	private PlayerPrefsToggle _emoteChestSettings;

	public bool GamingModeEnabled
	{
		get
		{
			if (_gamingMode.IsEnabled)
			{
				if (!Shop.NormalShop.CanGetChest)
				{
					if (Shop.EmoteShop.CanGetChest)
					{
						return !_emoteChestSettings.Value;
					}
					return true;
				}
				return false;
			}
			return false;
		}
	}

	public bool Initialized => _initialized;

	private void Awake()
	{
		Instance = this;
	}

	private IEnumerator Start()
	{
		if (!Application.isEditor)
		{
			_mainCamera = Camera.main;
			yield return new WaitUntil(() => Application.isFocused);
			_windowHandle = WinApi.GetActiveWindow();
			yield return null;
			_useColorKey = _useColorKeyFix.Value;
			_topmostHwnd = (_alwaysOnTop.Value ? WinApi.HWND_TOPMOST : WinApi.HWND_NOTOPMOST);
			bool dwmSuccess = TrySetupDwmTransparency();
			if (!dwmSuccess || _useColorKey)
			{
				Debug.Log("TransparentWindow | DWM transparency failed or disabled, using color key method: " + dwmSuccess);
				SetupColorKeyTransparency();
			}
			_showTaskbarIcon.OnToggleUpdated.AddListener(OnTaskbarIconToggleUpdated);
			_initialized = true;
		}
	}

	private bool TrySetupDwmTransparency()
	{
		try
		{
			_mainCamera.backgroundColor = Color.clear;
			_mainCamera.clearFlags = CameraClearFlags.Color;
			WinApi.SetWindowLong(_windowHandle, WinApi.GWL_STYLE, WinApi.WS_VISIBLE | WinApi.WS_POPUP);
			WinApi.Margins margins2 = default(WinApi.Margins);
			margins2.cxLeftWidth = -1;
			margins2.cxRightWidth = -1;
			margins2.cyTopHeight = -1;
			margins2.cyBottomHeight = -1;
			WinApi.Margins margins = margins2;
			int result = WinApi.DwmExtendFrameIntoClientArea(_windowHandle, ref margins);
			if (result != 0)
			{
				Debug.LogWarning($"TransparentWindow | DwmExtendFrameIntoClientArea failed with error: {result}");
				return false;
			}
			OnTaskbarIconToggleUpdated(_showTaskbarIcon.Value);
			WinApi.WinRect bounds = GetCurrentWindowBounds();
			WinApi.SetWindowPos(_windowHandle, _topmostHwnd, bounds.Left, bounds.Top, bounds.Width, bounds.Height, WinApi.SWP_FRAMECHANGED | WinApi.SWP_SHOWWINDOW);
			return true;
		}
		catch (Exception e)
		{
			Debug.LogError("TransparentWindow | DWM setup failed: " + e.Message);
			return false;
		}
	}

	private void SetupColorKeyTransparency()
	{
		_mainCamera.backgroundColor = _transparentColor;
		_mainCamera.clearFlags = CameraClearFlags.Color;
		WinApi.Margins margins2 = default(WinApi.Margins);
		margins2.cxLeftWidth = -1;
		margins2.cxRightWidth = -1;
		margins2.cyTopHeight = -1;
		margins2.cyBottomHeight = -1;
		WinApi.Margins margins = margins2;
		WinApi.DwmExtendFrameIntoClientArea(_windowHandle, ref margins);
		WinApi.SetWindowLong(_windowHandle, WinApi.GWL_EXSTYLE, WinApi.WS_EX_LAYERED);
		WinApi.SetLayeredWindowAttributes(_windowHandle, 9605778u, 255, WinApi.LWA_COLORKEY);
		OnTaskbarIconToggleUpdated(_showTaskbarIcon.Value);
	}

	private void OnTaskbarIconToggleUpdated(bool iconEnabled)
	{
		ulong style = WinApi.GetWindowLong(_windowHandle, WinApi.GWL_EXSTYLE);
		WinApi.SetWindowLong(value: (!iconEnabled) ? (style | WinApi.WS_EX_TOOLWINDOW) : (style & ~WinApi.WS_EX_TOOLWINDOW), hWnd: _windowHandle, nIndex: WinApi.GWL_EXSTYLE);
	}

	private void Update()
	{
		if (GamingModeEnabled || !CursorVisible.Instance.IsVisible)
		{
			SetClickthrough(isClickthrough: true);
		}
		else
		{
			SetClickthrough(!MouseOnObject());
		}
	}

	private bool MouseOnObject()
	{
		PointerEventData pointerEventData = new PointerEventData(EventSystem.current);
		Vector2 position = Input.mousePosition;
		List<RaycastResult> raycastResults = new List<RaycastResult>();
		pointerEventData.position = position;
		EventSystem.current.RaycastAll(pointerEventData, raycastResults);
		foreach (RaycastResult result in raycastResults)
		{
			int hitTestLayerMask = ~LayerMask.GetMask("Ignore Raycast");
			if (((1 << result.gameObject.layer) & hitTestLayerMask) > 0)
			{
				return true;
			}
		}
		return false;
	}

	private void SetClickthrough(bool isClickthrough)
	{
		ulong currentStyle = WinApi.GetWindowLong(_windowHandle, WinApi.GWL_EXSTYLE);
		if (isClickthrough)
		{
			currentStyle |= WinApi.WS_EX_TRANSPARENT;
			currentStyle |= WinApi.WS_EX_LAYERED;
		}
		else
		{
			currentStyle &= ~WinApi.WS_EX_TRANSPARENT;
			if (!_useColorKey)
			{
				currentStyle &= ~WinApi.WS_EX_LAYERED;
			}
		}
		WinApi.SetWindowLong(_windowHandle, WinApi.GWL_EXSTYLE, currentStyle);
	}

	public void SetTopMost(bool topMost)
	{
		if (CursorExtensions.IsVisible())
		{
			_topmostHwnd = (topMost ? WinApi.HWND_TOPMOST : WinApi.HWND_NOTOPMOST);
			WinApi.SetWindowPos(_windowHandle, _topmostHwnd, 0, 0, 0, 0, WinApi.SWP_NOMOVE | WinApi.SWP_NOSIZE | WinApi.SWP_FRAMECHANGED);
		}
	}

	public void MoveWindowToMonitor(int monitorIndex)
	{
		if (_windowHandle == IntPtr.Zero)
		{
			Debug.LogError("TransparentWindow | Could not get window handle");
			return;
		}
		WinApi.WinRect monitorBounds = GetMonitorBounds(monitorIndex);
		if (monitorBounds.Width == 0 || monitorBounds.Height == 0)
		{
			Debug.LogError($"TransparentWindow | Invalid monitor bounds for monitor {monitorIndex}");
			return;
		}
		Debug.Log($"TransparentWindow | Moving window to monitor {monitorIndex} at position ({monitorBounds.Left}, {monitorBounds.Top}) with size {monitorBounds.Width}x{monitorBounds.Height}");
		WinApi.SetWindowPos(_windowHandle, _topmostHwnd, monitorBounds.Left, monitorBounds.Top - 1, monitorBounds.Width, monitorBounds.Height, WinApi.SWP_FRAMECHANGED | WinApi.SWP_SHOWWINDOW);
	}

	private WinApi.WinRect GetMonitorBounds(int monitorIndex)
	{
		List<WinApi.WinRect> monitors = new List<WinApi.WinRect>();
		WinApi.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr _, IntPtr _, ref WinApi.WinRect lprcMonitor, IntPtr _)
		{
			monitors.Add(lprcMonitor);
			return true;
		}, IntPtr.Zero);
		if (monitorIndex >= 0 && monitorIndex < monitors.Count)
		{
			Debug.Log($"TransparentWindow | Monitor {monitorIndex} bounds: {monitors[monitorIndex].Left}, {monitors[monitorIndex].Top}, {monitors[monitorIndex].Width}x{monitors[monitorIndex].Height}");
			return monitors[monitorIndex];
		}
		Debug.LogError($"TransparentWindow | Monitor index {monitorIndex} out of range. Found {monitors.Count} monitors.");
		return default(WinApi.WinRect);
	}

	public WinApi.WinRect GetCurrentWindowBounds()
	{
		if (_windowHandle == IntPtr.Zero)
		{
			return default(WinApi.WinRect);
		}
		WinApi.GetWindowRect(_windowHandle, out var windowRect);
		return windowRect;
	}

	public void SetUseColorKey(bool useColorKey)
	{
		if (_useColorKey && !useColorKey)
		{
			RestartApplication.RestartGameViaSteam();
			return;
		}
		_useColorKey = useColorKey;
		if (_useColorKey)
		{
			SetupColorKeyTransparency();
		}
		else if (!TrySetupDwmTransparency())
		{
			SetupColorKeyTransparency();
		}
	}
}
