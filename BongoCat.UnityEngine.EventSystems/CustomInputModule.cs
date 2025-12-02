using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Pool;
using UnityEngine.Serialization;

namespace BongoCat.UnityEngine.EventSystems;

public class CustomInputModule : PointerInputModule
{
	private float m_PrevActionTime;

	private Vector2 m_LastMoveVector;

	private int m_ConsecutiveMoveCount;

	private Vector2 m_LastMousePosition;

	private Vector2 m_MousePosition;

	private GameObject m_CurrentFocusedGameObject;

	private readonly Dictionary<int, PointerEventData> m_InputPointerEvents = new Dictionary<int, PointerEventData>();

	[SerializeField]
	[FormerlySerializedAs("m_AllowActivationOnMobileDevice")]
	private bool m_ForceModuleActive;

	public static CustomInputModule Instance;

	protected override void Awake()
	{
		base.Awake();
		Instance = this;
	}

	private bool ShouldIgnoreEventsOnNoFocus()
	{
		return true;
	}

	public override void UpdateModule()
	{
		if (!base.eventSystem.isFocused && ShouldIgnoreEventsOnNoFocus())
		{
			ReleasePointerDrags();
			return;
		}
		m_LastMousePosition = m_MousePosition;
		m_MousePosition = base.input.mousePosition;
	}

	private void ReleasePointerDrags()
	{
		List<int> pointerIds;
		using (CollectionPool<List<int>, int>.Get(out pointerIds))
		{
			foreach (int key in m_InputPointerEvents.Keys)
			{
				pointerIds.Add(key);
			}
			foreach (int pointerId in pointerIds)
			{
				if (m_InputPointerEvents.TryGetValue(pointerId, out var inputPointerEvent) && inputPointerEvent != null && inputPointerEvent.pointerDrag != null && inputPointerEvent.dragging)
				{
					ReleaseMouse(inputPointerEvent, inputPointerEvent.pointerCurrentRaycast.gameObject);
				}
			}
		}
		m_InputPointerEvents.Clear();
	}

	private void ReleaseMouse(PointerEventData pointerEvent, GameObject currentOverGo)
	{
		ExecuteEvents.Execute(pointerEvent.pointerPress, pointerEvent, ExecuteEvents.pointerUpHandler);
		GameObject pointerClickHandler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(currentOverGo);
		if (pointerEvent.pointerClick == pointerClickHandler && pointerEvent.eligibleForClick)
		{
			ExecuteEvents.Execute(pointerEvent.pointerClick, pointerEvent, ExecuteEvents.pointerClickHandler);
		}
		if (pointerEvent.pointerDrag != null && pointerEvent.dragging)
		{
			ExecuteEvents.ExecuteHierarchy(currentOverGo, pointerEvent, ExecuteEvents.dropHandler);
		}
		pointerEvent.eligibleForClick = false;
		pointerEvent.pointerPress = null;
		pointerEvent.rawPointerPress = null;
		pointerEvent.pointerClick = null;
		if (pointerEvent.pointerDrag != null && pointerEvent.dragging)
		{
			ExecuteEvents.Execute(pointerEvent.pointerDrag, pointerEvent, ExecuteEvents.endDragHandler);
		}
		pointerEvent.dragging = false;
		pointerEvent.pointerDrag = null;
		if (currentOverGo != pointerEvent.pointerEnter)
		{
			HandlePointerExitAndEnter(pointerEvent, null);
			HandlePointerExitAndEnter(pointerEvent, currentOverGo);
		}
		m_InputPointerEvents[pointerEvent.pointerId] = pointerEvent;
	}

	public override bool ShouldActivateModule()
	{
		if (!base.ShouldActivateModule())
		{
			return false;
		}
		bool shouldActivate = m_ForceModuleActive;
		shouldActivate |= (m_MousePosition - m_LastMousePosition).sqrMagnitude > 0f;
		shouldActivate |= base.input.GetMouseButtonDown(0);
		if (base.input.touchCount > 0)
		{
			shouldActivate = true;
		}
		return shouldActivate;
	}

	public override void ActivateModule()
	{
		if (base.eventSystem.isFocused || !ShouldIgnoreEventsOnNoFocus())
		{
			base.ActivateModule();
			m_MousePosition = base.input.mousePosition;
			m_LastMousePosition = base.input.mousePosition;
			GameObject toSelect = base.eventSystem.currentSelectedGameObject;
			if (toSelect == null)
			{
				toSelect = base.eventSystem.firstSelectedGameObject;
			}
			base.eventSystem.SetSelectedGameObject(toSelect, GetBaseEventData());
		}
	}

	public override void DeactivateModule()
	{
		base.DeactivateModule();
		ClearSelection();
	}

	public override void Process()
	{
		if (base.eventSystem.isFocused || !ShouldIgnoreEventsOnNoFocus())
		{
			bool usedEvent = SendUpdateEventToSelectedObject();
			if (!ProcessTouchEvents() && base.input.mousePresent)
			{
				ProcessMouseEvent();
			}
			if (base.eventSystem.sendNavigationEvents && !usedEvent)
			{
				SendSubmitEventToSelectedObject();
			}
		}
	}

	private bool ProcessTouchEvents()
	{
		for (int i = 0; i < base.input.touchCount; i++)
		{
			Touch touch = base.input.GetTouch(i);
			if (touch.type != TouchType.Indirect)
			{
				bool pressed;
				bool released;
				PointerEventData pointer = GetTouchPointerEventData(touch, out pressed, out released);
				ProcessTouchPress(pointer, pressed, released);
				if (!released)
				{
					ProcessMove(pointer);
					ProcessDrag(pointer);
				}
				else
				{
					RemovePointerData(pointer);
				}
			}
		}
		return base.input.touchCount > 0;
	}

	protected void ProcessTouchPress(PointerEventData pointerEvent, bool pressed, bool released)
	{
		GameObject currentOverGo = pointerEvent.pointerCurrentRaycast.gameObject;
		if (pressed)
		{
			pointerEvent.eligibleForClick = true;
			pointerEvent.delta = Vector2.zero;
			pointerEvent.dragging = false;
			pointerEvent.useDragThreshold = true;
			pointerEvent.pressPosition = pointerEvent.position;
			pointerEvent.pointerPressRaycast = pointerEvent.pointerCurrentRaycast;
			DeselectIfSelectionChanged(currentOverGo, pointerEvent);
			if (pointerEvent.pointerEnter != currentOverGo)
			{
				HandlePointerExitAndEnter(pointerEvent, currentOverGo);
				pointerEvent.pointerEnter = currentOverGo;
			}
			pointerEvent.clickCount = 0;
			GameObject newPressed = ExecuteEvents.ExecuteHierarchy(currentOverGo, pointerEvent, ExecuteEvents.pointerDownHandler);
			GameObject newClick = ExecuteEvents.GetEventHandler<IPointerClickHandler>(currentOverGo);
			if (newPressed == null)
			{
				newPressed = newClick;
			}
			float time = Time.unscaledTime;
			pointerEvent.clickCount = 1;
			if (newPressed == pointerEvent.lastPress)
			{
				pointerEvent.clickTime = time;
			}
			pointerEvent.pointerPress = newPressed;
			pointerEvent.rawPointerPress = currentOverGo;
			pointerEvent.pointerClick = newClick;
			pointerEvent.clickTime = time;
			pointerEvent.pointerDrag = ExecuteEvents.GetEventHandler<IDragHandler>(currentOverGo);
			if (pointerEvent.pointerDrag != null)
			{
				ExecuteEvents.Execute(pointerEvent.pointerDrag, pointerEvent, ExecuteEvents.initializePotentialDrag);
			}
		}
		if (released)
		{
			ExecuteEvents.Execute(pointerEvent.pointerPress, pointerEvent, ExecuteEvents.pointerUpHandler);
			GameObject pointerClickHandler = ExecuteEvents.GetEventHandler<IPointerClickHandler>(currentOverGo);
			if (pointerEvent.pointerClick == pointerClickHandler && pointerEvent.eligibleForClick)
			{
				ExecuteEvents.Execute(pointerEvent.pointerClick, pointerEvent, ExecuteEvents.pointerClickHandler);
			}
			if (pointerEvent.pointerDrag != null && pointerEvent.dragging)
			{
				ExecuteEvents.ExecuteHierarchy(currentOverGo, pointerEvent, ExecuteEvents.dropHandler);
			}
			pointerEvent.eligibleForClick = false;
			pointerEvent.pointerPress = null;
			pointerEvent.rawPointerPress = null;
			pointerEvent.pointerClick = null;
			if (pointerEvent.pointerDrag != null && pointerEvent.dragging)
			{
				ExecuteEvents.Execute(pointerEvent.pointerDrag, pointerEvent, ExecuteEvents.endDragHandler);
			}
			pointerEvent.dragging = false;
			pointerEvent.pointerDrag = null;
			ExecuteEvents.ExecuteHierarchy(pointerEvent.pointerEnter, pointerEvent, ExecuteEvents.pointerExitHandler);
			pointerEvent.pointerEnter = null;
		}
		m_InputPointerEvents[pointerEvent.pointerId] = pointerEvent;
	}

	protected bool SendSubmitEventToSelectedObject()
	{
		if (base.eventSystem.currentSelectedGameObject == null)
		{
			return false;
		}
		return GetBaseEventData().used;
	}

	protected void ProcessMouseEvent()
	{
		ProcessMouseEvent(0);
	}

	protected void ProcessMouseEvent(int id)
	{
		MouseState mouseData = GetMousePointerEventData(id);
		MouseButtonEventData leftButtonData = mouseData.GetButtonState(PointerEventData.InputButton.Left).eventData;
		m_CurrentFocusedGameObject = leftButtonData.buttonData.pointerCurrentRaycast.gameObject;
		ProcessMousePress(leftButtonData);
		ProcessMove(leftButtonData.buttonData);
		ProcessDrag(leftButtonData.buttonData);
		ProcessMousePress(mouseData.GetButtonState(PointerEventData.InputButton.Right).eventData);
		ProcessDrag(mouseData.GetButtonState(PointerEventData.InputButton.Right).eventData.buttonData);
		ProcessMousePress(mouseData.GetButtonState(PointerEventData.InputButton.Middle).eventData);
		ProcessDrag(mouseData.GetButtonState(PointerEventData.InputButton.Middle).eventData.buttonData);
		if (!Mathf.Approximately(leftButtonData.buttonData.scrollDelta.sqrMagnitude, 0f))
		{
			ExecuteEvents.ExecuteHierarchy(ExecuteEvents.GetEventHandler<IScrollHandler>(leftButtonData.buttonData.pointerCurrentRaycast.gameObject), leftButtonData.buttonData, ExecuteEvents.scrollHandler);
		}
	}

	protected bool SendUpdateEventToSelectedObject()
	{
		if (base.eventSystem.currentSelectedGameObject == null)
		{
			return false;
		}
		BaseEventData data = GetBaseEventData();
		ExecuteEvents.Execute(base.eventSystem.currentSelectedGameObject, data, ExecuteEvents.updateSelectedHandler);
		return data.used;
	}

	protected void ProcessMousePress(MouseButtonEventData data)
	{
		PointerEventData pointerEvent = data.buttonData;
		GameObject currentOverGo = pointerEvent.pointerCurrentRaycast.gameObject;
		if (data.PressedThisFrame())
		{
			pointerEvent.eligibleForClick = true;
			pointerEvent.delta = Vector2.zero;
			pointerEvent.dragging = false;
			pointerEvent.useDragThreshold = true;
			pointerEvent.pressPosition = pointerEvent.position;
			pointerEvent.pointerPressRaycast = pointerEvent.pointerCurrentRaycast;
			DeselectIfSelectionChanged(currentOverGo, pointerEvent);
			pointerEvent.clickCount = 0;
			GameObject newPressed = ExecuteEvents.ExecuteHierarchy(currentOverGo, pointerEvent, ExecuteEvents.pointerDownHandler);
			GameObject newClick = ExecuteEvents.GetEventHandler<IPointerClickHandler>(currentOverGo);
			if (newPressed == null)
			{
				newPressed = newClick;
			}
			float time = Time.unscaledTime;
			pointerEvent.clickCount = 1;
			if (newPressed == pointerEvent.lastPress)
			{
				pointerEvent.clickTime = time;
			}
			pointerEvent.pointerPress = newPressed;
			pointerEvent.rawPointerPress = currentOverGo;
			pointerEvent.pointerClick = newClick;
			pointerEvent.clickTime = time;
			pointerEvent.pointerDrag = ExecuteEvents.GetEventHandler<IDragHandler>(currentOverGo);
			if (pointerEvent.pointerDrag != null)
			{
				ExecuteEvents.Execute(pointerEvent.pointerDrag, pointerEvent, ExecuteEvents.initializePotentialDrag);
			}
			m_InputPointerEvents[pointerEvent.pointerId] = pointerEvent;
		}
		if (data.ReleasedThisFrame())
		{
			ReleaseMouse(pointerEvent, currentOverGo);
		}
	}

	public GameObject GetCurrentFocusedGameObject()
	{
		return m_CurrentFocusedGameObject;
	}
}
