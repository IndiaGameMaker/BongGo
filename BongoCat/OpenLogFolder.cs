using System.Diagnostics;
using UnityEngine;

namespace BongoCat;

public class OpenLogFolder : MonoBehaviour
{
	public void OpenInExplorer()
	{
		Process.Start("explorer.exe", "/select, \"" + Application.persistentDataPath.Replace('/', '\\') + "\\Player.log\"");
	}
}
