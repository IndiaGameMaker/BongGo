using System;
using System.Collections;
using BongoCat.Multiplayer;
using IroxGames.StoreFronts.Steam;
using UnityEngine;

namespace BongoCat;

public class MainCat : MonoBehaviour
{
	[SerializeField]
	private Draggable _draggable;

	[SerializeField]
	private PlayerPrefsToggle _lockPosition;

	[SerializeField]
	private Cat _cat;

	private Pets _pets;

	private SteamMultiplayer _steamMultiplayer;

	private const string MENU_POS_X_REL = "BongoMenuPosXRel";

	private const string MENU_POS_Y_REL = "BongoMenuPosYRel";

	private IEnumerator Start()
	{
		_pets = global::UnityEngine.Object.FindAnyObjectByType<Pets>();
		_steamMultiplayer = global::UnityEngine.Object.FindAnyObjectByType<SteamMultiplayer>();
		GlobalKeyHook globalKeyHook = global::UnityEngine.Object.FindAnyObjectByType<GlobalKeyHook>();
		globalKeyHook.OnKeyPressed = (Action<int>)Delegate.Combine(globalKeyHook.OnKeyPressed, new Action<int>(_cat.Tap));
		_cat.OnTap.AddListener(HandleTap);
		yield return null;
		if (PlayerPrefs.HasKey("BongoMenuPosXRel") && PlayerPrefs.HasKey("BongoMenuPosYRel"))
		{
			float relPosX = PlayerPrefs.GetFloat("BongoMenuPosXRel");
			relPosX = Mathf.Clamp(relPosX, 0f, 1f);
			float relPosY = PlayerPrefs.GetFloat("BongoMenuPosYRel");
			relPosY = Mathf.Clamp(relPosY, 0f, 1f);
			DisplayInfo displayInfo = Screen.mainWindowDisplayInfo;
			_draggable.transform.position = new Vector3(relPosX * (float)displayInfo.width, relPosY * (float)displayInfo.height);
		}
		else
		{
			ResetPosition();
		}
		_draggable.FetchRelativePos();
		CheckBoundaries();
		SavePosition();
		_draggable.OnDragFinished.AddListener(SavePosition);
		StartCoroutine(CheckCatIsOnScreenRoutine());
	}

	private void CheckBoundaries()
	{
		RectTransform obj = _draggable.transform as RectTransform;
		Vector3[] rectCorners = new Vector3[4];
		obj.GetWorldCorners(rectCorners);
		if (rectCorners[0].x < 0f || rectCorners[3].x > (float)Screen.mainWindowDisplayInfo.width || rectCorners[1].y > (float)Screen.mainWindowDisplayInfo.height || rectCorners[0].y < 0f)
		{
			ResetPosition();
		}
	}

	private IEnumerator CheckCatIsOnScreenRoutine()
	{
		WaitForSeconds waitFor30Seconds = new WaitForSeconds(30f);
		while (true)
		{
			yield return waitFor30Seconds;
			CheckBoundaries();
		}
	}

	private void HandleTap(int amount)
	{
		_pets.AddPet(amount);
		_steamMultiplayer.TapsToSend += amount;
	}

	private void SavePosition()
	{
		DisplayInfo displayInfo = Screen.mainWindowDisplayInfo;
		PlayerPrefs.SetFloat("BongoMenuPosXRel", _draggable.transform.position.x / (float)displayInfo.width);
		PlayerPrefs.SetFloat("BongoMenuPosYRel", _draggable.transform.position.y / (float)displayInfo.height);
		PlayerPrefs.Save();
	}

	private void OnDestroy()
	{
		_draggable.OnDragFinished.RemoveListener(SavePosition);
	}

	private void Update()
	{
		if (Input.GetKeyDown(KeyCode.F1))
		{
			ResetPosition();
			SettingsManager.Instance.CatScaleSetting.ResetScale();
			SettingsManager.Instance.UIScaleSetting.ResetScale();
		}
	}

	private void ResetPosition()
	{
		PlayerPrefs.DeleteKey("BongoMenuPosXRel");
		PlayerPrefs.DeleteKey("BongoMenuPosYRel");
		_lockPosition.Value = false;
		_draggable.transform.position = new Vector2((float)Screen.mainWindowDisplayInfo.width / 2f, (float)Screen.mainWindowDisplayInfo.height / 2f);
		_draggable.FetchRelativePos();
		Debug.Log("Resetting position to center of screen: " + _draggable.transform.position.ToString());
	}

	public void OnApplicationQuit()
	{
		if (SteamManager.s_EverInitialized)
		{
			SavePosition();
		}
	}
}
