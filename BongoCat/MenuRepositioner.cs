using UnityEngine;

namespace BongoCat;

public class MenuRepositioner : MonoBehaviour
{
	[SerializeField]
	private float _topBorderPivotY;

	[SerializeField]
	private float _bottomBorderPivotY;

	[SerializeField]
	private float _leftBorderPivotX;

	[SerializeField]
	private float _rightBorderPivotX;

	[SerializeField]
	private Vector3 _topBorderLocalPosOffset;

	[SerializeField]
	private Vector3 _bottomBorderLocalPosOffset;

	[SerializeField]
	private Vector3 _leftBorderLocalPosOffset;

	[SerializeField]
	private Vector3 _rightBorderLocalPosOffset;

	private RectTransform _rectTransform;

	private Vector2 _defaultPivot;

	private Vector3 _defaultLocalPos;

	[SerializeField]
	private Vector3 _catOffset;

	[SerializeField]
	private RectTransform _catTransform;

	private void Awake()
	{
		_rectTransform = base.transform as RectTransform;
		_defaultPivot = _rectTransform.pivot;
		_defaultLocalPos = _rectTransform.localPosition;
	}

	private void LateUpdate()
	{
		_rectTransform.pivot = _defaultPivot;
		_rectTransform.localPosition = _defaultLocalPos;
		if ((bool)_catTransform)
		{
			_rectTransform.localPosition = _defaultLocalPos + Vector3.up * (_catTransform.rect.height * _catTransform.localScale.y);
		}
		Vector3[] rectCorners = new Vector3[4];
		_rectTransform.GetWorldCorners(rectCorners);
		Vector2 pivot = _defaultPivot;
		Vector3 localPos = _defaultLocalPos;
		bool isOffScreen = false;
		if (rectCorners[0].x < 0f)
		{
			pivot.x = _leftBorderPivotX;
			localPos += _leftBorderLocalPosOffset;
			isOffScreen = true;
		}
		else if (rectCorners[3].x > (float)Screen.mainWindowDisplayInfo.width)
		{
			pivot.x = _rightBorderPivotX;
			localPos += _rightBorderLocalPosOffset;
			isOffScreen = true;
		}
		if (rectCorners[1].y > (float)Screen.mainWindowDisplayInfo.height)
		{
			pivot.y = _topBorderPivotY;
			localPos += _topBorderLocalPosOffset;
			isOffScreen = true;
		}
		else if (rectCorners[0].y < (float)Screen.mainWindowDisplayInfo.workArea.yMin)
		{
			pivot.y = _bottomBorderPivotY;
			localPos += _bottomBorderLocalPosOffset;
			isOffScreen = true;
		}
		if (isOffScreen)
		{
			_rectTransform.pivot = pivot;
			_rectTransform.localPosition = localPos;
		}
	}
}
