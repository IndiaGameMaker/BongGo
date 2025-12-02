using System.Collections;
using BongoCat;
using UnityEngine;

namespace Vfx;

public class UiScaler : MonoBehaviour
{
	private int _index;

	[SerializeField]
	private Transform _targetTransform;

	private Vector3 _originalScale = Vector3.negativeInfinity;

	public Vector3 OriginalScaleVector
	{
		get
		{
			if (_originalScale == Vector3.negativeInfinity)
			{
				_originalScale = _targetTransform.localScale;
			}
			return _originalScale;
		}
	}

	private IEnumerator Start()
	{
		yield return null;
		yield return null;
		_index = SettingsManager.Instance.UIScaleSetting.Index;
		UpdateScale();
		SettingsManager.Instance.UIScaleSetting.AddScaler(this);
	}

	private void OnDestroy()
	{
		SettingsManager.Instance.UIScaleSetting.RemoveScaler(this);
	}

	private void UpdateScale()
	{
		float scale = SettingsManager.Instance.UIScaleSetting.GetRealScaleFactor();
		_targetTransform.localScale = new Vector3(scale, scale, scale);
	}

	public void SetScale(int index)
	{
		_index = index;
		UpdateScale();
	}
}
