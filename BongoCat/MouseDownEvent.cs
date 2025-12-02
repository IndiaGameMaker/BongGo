using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

namespace BongoCat;

public class MouseDownEvent : MonoBehaviour, IPointerDownHandler, IEventSystemHandler
{
	[SerializeField]
	private UnityEvent _onMouseDown;

	public void OnPointerDown(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Left)
		{
			_onMouseDown.Invoke();
		}
	}
}
