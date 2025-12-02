using System.Collections;
using BongoCat;
using UnityEngine;

namespace WindowsSpecific;

public class CursorVisible : MonoBehaviour
{
	public static CursorVisible Instance;

	public bool IsVisible;

	private void Awake()
	{
		Instance = this;
	}

	private IEnumerator Start()
	{
		while (true)
		{
			IsVisible = CursorExtensions.IsVisible();
			yield return new WaitForSeconds(0.25f);
		}
	}
}
