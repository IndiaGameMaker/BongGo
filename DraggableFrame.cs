using System.Collections;
using System.Collections.Generic;
using BongoCat;
using Kirurobo;
using UnityEngine;
using UnityEngine.EventSystems;
using WindowsSpecific;

public class DraggableFrame : MonoBehaviour, IDragHandler, IEventSystemHandler, IEndDragHandler
{
	[SerializeField]
	private Vector2 _windowPos;

	[SerializeField]
	private UniWindowController _uniWindowController;

	[SerializeField]
	private PlayerPrefsToggle _lockPosition;

	[SerializeField]
	private PlayerPrefsToggle _snapping;

	public void OnDrag(PointerEventData eventData)
	{
		if (!_lockPosition.Value)
		{
			_windowPos += (Vector2)Input.mousePosition - new Vector2((float)Screen.width / 2f - 20f, 29f * RealWindowScale.Instance.RealScaling);
			if (!Application.isEditor && (!Mathf.Approximately(_uniWindowController.windowPosition.x, _windowPos.x) || !Mathf.Approximately(_uniWindowController.windowPosition.y, _windowPos.y)))
			{
				RealWindowScale.Instance.SetScale(RealWindowScale.Instance.Scaling);
			}
		}
	}

	private int GetCurrentDisplayNumber()
	{
		List<DisplayInfo> list = new List<DisplayInfo>();
		Screen.GetDisplayLayout(list);
		return list.IndexOf(Screen.mainWindowDisplayInfo);
	}

	public void OnEndDrag(PointerEventData eventData)
	{
		if (!_lockPosition.Value)
		{
			if (_snapping.Value && GetCurrentDisplayNumber() == 0 && _windowPos.y < (float)Taskbar.Instance.Height)
			{
				_windowPos.y = (float)Taskbar.Instance.Height - 29f * RealWindowScale.Instance.RealScaling;
			}
			if (!Application.isEditor && (!Mathf.Approximately(_uniWindowController.windowPosition.x, _windowPos.x) || !Mathf.Approximately(_uniWindowController.windowPosition.y, _windowPos.y)))
			{
				RealWindowScale.Instance.SetScale(RealWindowScale.Instance.Scaling);
			}
		}
	}

	private void BoundaryCheck()
	{
		DisplayInfo mainScreen = Screen.mainWindowDisplayInfo;
		Vector2 pos = Screen.mainWindowPosition;
		int windowWidth = Screen.width;
		int windowHeight = Screen.height;
		if (pos.x < (float)(-windowWidth) / 2f)
		{
			pos.x = (float)(-windowWidth) / 2f;
		}
		else if (pos.x > (float)mainScreen.width - (float)windowWidth / 2f)
		{
			pos.x = (float)mainScreen.width - (float)windowWidth / 2f;
		}
		if (pos.y < (float)(-windowHeight) * 0.9f)
		{
			pos.y = (float)(-windowHeight) * 0.9f;
		}
		else if (pos.y > (float)(mainScreen.height - windowHeight))
		{
			pos.y = mainScreen.height - windowHeight;
		}
	}

	private IEnumerator Start()
	{
		yield return null;
		_windowPos = new Vector2((float)Taskbar.Instance.Width / 2f, 0f);
		yield return null;
		BoundaryCheck();
	}
}
