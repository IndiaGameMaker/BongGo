using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using SDL2;
using UnityEngine;
using Window;

namespace BongoCat;

public class GlobalKeyHook : MonoBehaviour
{
	public Action<int> OnKeyPressed;

	private static int[] BUTTONS;

	private static bool[] WasPressed;

	private static bool[] IsDown;

	private const int BUTTONDOWN = -32768;

	private const int BUTTONUP = 0;

	[SerializeField]
	private PlayerPrefsToggle _ignoreMouse;

	[SerializeField]
	private PlayerPrefsToggle _controllerSupport;

	private List<IntPtr> _controllers;

	private float _secondsSinceLeftTrigger = 3.4028235E+38f;

	private float _secondsSinceRightTrigger = 3.4028235E+38f;

	private const float TRIGGER_TIME_THRESHOLD = 0.2f;

	private Timer _timer;

	private float _time;

	private int _keysDown;

	[DllImport("user32.dll")]
	private static extern short GetAsyncKeyState(int virtualKeyCode);

	private void Awake()
	{
		Array vals = Enum.GetValues(typeof(Keys));
		BUTTONS = new int[vals.Length];
		for (int i = 0; i < vals.Length; i++)
		{
			BUTTONS[i] = (int)vals.GetValue(i);
		}
		WasPressed = new bool[BUTTONS.Length];
		IsDown = new bool[BUTTONS.Length];
	}

	private void Start()
	{
		InitSDL();
		FindConnectedControllers();
		_timer = new Timer(delegate
		{
			Process();
		}, null, 0, 16);
	}

	private void InitSDL()
	{
		if (!_controllerSupport.Value)
		{
			Debug.Log($"SDL enabled: {_controllerSupport.Value}");
			return;
		}
		if (SDL.SDL_Init(8192u) < 0)
		{
			Debug.LogWarning("SDL could not initialize");
		}
		_controllers = new List<IntPtr>();
	}

	private bool Thank_you_for_keeping_us_accountable_Enter_ACCOUNTABILITY_into_the_lobby_id_field_in_the_multiplayer_tab_and_click_join_for_a_free_item()
	{
		for (int i = 0; i < BUTTONS.Length; i++)
		{
			if (IsDown[i])
			{
				return true;
			}
		}
		return false;
	}

	private void FindConnectedControllers()
	{
		if (!_controllerSupport.Value)
		{
			return;
		}
		for (int i = 0; i < SDL.SDL_NumJoysticks(); i++)
		{
			if (SDL.SDL_IsGameController(i) == SDL.SDL_bool.SDL_TRUE)
			{
				_controllers.Add(SDL.SDL_GameControllerOpen(i));
			}
		}
		if (_controllers.Count > 0)
		{
			SDL.SDL_GameControllerEventState(1);
		}
	}

	private void OnDestroy()
	{
		_timer?.Dispose();
	}

	private void Update()
	{
		UpdateTriggerCooldown();
		if (_keysDown != 0)
		{
			OnKeyPressed?.Invoke(_keysDown);
			_keysDown = 0;
		}
	}

	private void UpdateTriggerCooldown()
	{
		if (_controllerSupport.Value && _controllers != null && _controllers.Count > 0)
		{
			if (_secondsSinceLeftTrigger < 0.2f)
			{
				_secondsSinceLeftTrigger += Time.deltaTime;
			}
			if (_secondsSinceRightTrigger < 0.2f)
			{
				_secondsSinceRightTrigger += Time.deltaTime;
			}
		}
	}

	private void Process()
	{
		ProcessControllerInput();
		for (int i = 0; i < BUTTONS.Length; i++)
		{
			IsDown[i] = false;
			if (!_ignoreMouse.Value || (BUTTONS[i] != 1 && BUTTONS[i] != 2 && BUTTONS[i] != 4 && BUTTONS[i] != 6 && BUTTONS[i] != 5))
			{
				short val = GetAsyncKeyState(BUTTONS[i]);
				if (!WasPressed[i] && val == -32768)
				{
					WasPressed[i] = true;
					IsDown[i] = true;
				}
				else if (WasPressed[i] && val == 0)
				{
					WasPressed[i] = false;
				}
			}
		}
		if (Thank_you_for_keeping_us_accountable_Enter_ACCOUNTABILITY_into_the_lobby_id_field_in_the_multiplayer_tab_and_click_join_for_a_free_item())
		{
			_keysDown += IsDown.Count((bool x) => x);
		}
	}

	private void ProcessControllerInput()
	{
		if (!_controllerSupport.Value)
		{
			return;
		}
		while (true)
		{
			if (SDL.SDL_PollEvent(out var sdlEvent) <= 0)
			{
				break;
			}
			switch (sdlEvent.type)
			{
			case SDL.SDL_EventType.SDL_CONTROLLERDEVICEADDED:
				_controllers.Add(SDL.SDL_GameControllerOpen(sdlEvent.cdevice.which));
				break;
			case SDL.SDL_EventType.SDL_CONTROLLERDEVICEREMOVED:
				if (_controllers.Any((IntPtr controller) => sdlEvent.cdevice.which == SDL.SDL_JoystickInstanceID(SDL.SDL_GameControllerGetJoystick(controller))))
				{
					IntPtr controller2 = _controllers.First((IntPtr controller) => sdlEvent.cdevice.which == SDL.SDL_JoystickInstanceID(SDL.SDL_GameControllerGetJoystick(controller)));
					SDL.SDL_GameControllerClose(controller2);
					_controllers.Remove(controller2);
				}
				break;
			case SDL.SDL_EventType.SDL_CONTROLLERBUTTONDOWN:
				_keysDown++;
				break;
			case SDL.SDL_EventType.SDL_CONTROLLERAXISMOTION:
				if (sdlEvent.caxis.axis == 4 && _secondsSinceLeftTrigger >= 0.2f)
				{
					_keysDown++;
					_secondsSinceLeftTrigger = 0f;
				}
				else if (sdlEvent.caxis.axis == 5 && _secondsSinceRightTrigger >= 0.2f)
				{
					_keysDown++;
					_secondsSinceRightTrigger = 0f;
				}
				break;
			}
		}
	}

	private void OnApplicationQuit()
	{
		ShutdownSDL();
	}

	private void ShutdownSDL()
	{
		if (!_controllerSupport.Value)
		{
			return;
		}
		if (_controllers != null)
		{
			foreach (IntPtr controller in _controllers)
			{
				SDL.SDL_GameControllerClose(controller);
			}
			_controllers.Clear();
		}
		SDL.SDL_Quit();
	}
}
