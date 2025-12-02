using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace BongoCat;

public class Draggable : MonoBehaviour, IDragHandler, IEventSystemHandler, IBeginDragHandler, IEndDragHandler
{
	private static readonly HashSet<Draggable> _draggables = new HashSet<Draggable>();

	private Vector2 _initialDragOffset;

	private RectTransform _rectTransform;

	public UnityEvent OnDragStarted;

	public UnityEvent OnDragFinished;

	private float _relativeXPos;

	private float _relativeYPos;

	[SerializeField]
	private GameObject _requiredObject;

	private bool _ignoring;

	private void Awake()
	{
		_rectTransform = base.transform as RectTransform;
	}

	private IEnumerator Start()
	{
		yield return new WaitUntil(() => SettingsManager.Instance.MainScreenSetting.IsInitialized);
		_draggables.Add(this);
		FetchRelativePos();
		CheckBoundaries();
		HandleSnapping();
		SettingsManager.Instance.MainScreenSetting.ScreenSwitched += OnScreenSwitch;
		while (true)
		{
			yield return new WaitForSeconds(1f);
			CheckBoundaries();
		}
	}

	public void OnBeginDrag(PointerEventData eventData)
	{
		if ((bool)_requiredObject && !eventData.hovered.Contains(_requiredObject))
		{
			_ignoring = true;
		}
		else if (!SettingsManager.Instance.LockPosition.Value)
		{
			OnDemandRenderHelper.Instance.ResumeRendering();
			_initialDragOffset = new Vector2(base.transform.position.x, base.transform.position.y) - eventData.position;
			OnDragStarted?.Invoke();
		}
	}

	public void OnDrag(PointerEventData eventData)
	{
		if (!_ignoring && !SettingsManager.Instance.LockPosition.Value)
		{
			base.transform.position = eventData.position + _initialDragOffset;
			CheckBoundaries();
		}
	}

	public void OnEndDrag(PointerEventData eventData)
	{
		if (_ignoring)
		{
			_ignoring = false;
		}
		else if (!SettingsManager.Instance.LockPosition.Value)
		{
			HandleSnapping();
			FetchRelativePos();
			OnDragFinished?.Invoke();
			OnDemandRenderHelper.Instance.TryPauseRendering();
		}
	}

	private void CheckBoundaries()
	{
		Vector3[] rectCorners = new Vector3[4];
		_rectTransform.GetWorldCorners(rectCorners);
		if (rectCorners[0].x < (float)Screen.mainWindowDisplayInfo.workArea.xMin)
		{
			base.transform.position += Vector3.right * ((float)Screen.mainWindowDisplayInfo.workArea.xMin - rectCorners[0].x);
		}
		else if (rectCorners[3].x > (float)Screen.mainWindowDisplayInfo.workArea.xMax)
		{
			base.transform.position += Vector3.right * ((float)Screen.mainWindowDisplayInfo.workArea.xMax - rectCorners[3].x);
		}
		if (rectCorners[1].y > (float)Screen.mainWindowDisplayInfo.workArea.yMax)
		{
			base.transform.position += Vector3.up * ((float)Screen.mainWindowDisplayInfo.workArea.yMax - rectCorners[1].y);
		}
		else if (rectCorners[0].y < (float)Screen.mainWindowDisplayInfo.workArea.yMin)
		{
			base.transform.position += Vector3.up * ((float)Screen.mainWindowDisplayInfo.workArea.yMin - rectCorners[0].y);
		}
	}

	private void HandleSnapping()
	{
		if (SettingsManager.Instance.Snapping.Value)
		{
			float taskBarHeight = Screen.mainWindowDisplayInfo.height - Screen.mainWindowDisplayInfo.workArea.yMax;
			if (base.transform.position.y < taskBarHeight)
			{
				float yPos = taskBarHeight - 2f - 1f;
				base.transform.position = new Vector3(base.transform.position.x, yPos, base.transform.position.z);
			}
		}
		if (!SettingsManager.Instance.SnapCats.Value)
		{
			return;
		}
		foreach (Draggable draggable2 in (from draggable in _draggables
			where draggable != this && Vector3.Distance(base.transform.position, draggable.transform.position) < 1.5f * SettingsManager.Instance.CatScaleSetting.GetRealScaleFactor() * _rectTransform.rect.width
			orderby Vector3.Distance(base.transform.position, draggable.transform.position)
			select draggable).ToList())
		{
			if (Mathf.Abs(draggable2.transform.position.y - base.transform.position.y) < _rectTransform.rect.height * SettingsManager.Instance.CatScaleSetting.GetRealScaleFactor() / 2f)
			{
				base.transform.position = new Vector3(base.transform.position.x, draggable2.transform.position.y, base.transform.position.z);
				break;
			}
		}
	}

	public void FetchRelativePos()
	{
		DisplayInfo displayInfo = Screen.mainWindowDisplayInfo;
		_relativeXPos = base.transform.position.x / (float)displayInfo.width;
		_relativeYPos = base.transform.position.y / (float)displayInfo.height;
	}

	private void OnScreenSwitch()
	{
		DisplayInfo displayInfo = Screen.mainWindowDisplayInfo;
		base.transform.position = new Vector3(_relativeXPos * (float)displayInfo.width, _relativeYPos * (float)displayInfo.height);
		CheckBoundaries();
		HandleSnapping();
	}

	private void OnDestroy()
	{
		SettingsManager.Instance.MainScreenSetting.ScreenSwitched -= OnScreenSwitch;
		_draggables.Remove(this);
	}
}
