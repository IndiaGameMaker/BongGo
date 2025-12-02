using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BongoCat.Testing.Multiplayer;

public class BotManager : MonoBehaviour
{
	[SerializeField]
	private Transform _root;

	[SerializeField]
	private int _botNumber;

	[SerializeField]
	private CatBot _catBotPrefab;

	private List<CatBot> _catBots = new List<CatBot>();

	[ContextMenu("Spawn Cats")]
	public void SpawnCats()
	{
		StartCoroutine(SpawnCatsRoutine());
	}

	private IEnumerator SpawnCatsRoutine()
	{
		for (int i = 0; i < _botNumber; i++)
		{
			CatBot catBot = Object.Instantiate(_catBotPrefab);
			ReparentAndPositionCat(catBot, _root);
			_catBots.Add(catBot);
			yield return new WaitForSeconds(0.1f);
		}
	}

	public void ReparentAndPositionCat(CatBot cat, Transform parent)
	{
		List<RectTransform> otherCats = new List<RectTransform>();
		foreach (Transform child in parent)
		{
			otherCats.Add(child as RectTransform);
		}
		cat.transform.SetParent(parent);
		DisplayInfo mainWindow = Screen.mainWindowDisplayInfo;
		if (otherCats.Count > 0)
		{
			cat.transform.position = new Vector3(Random.Range(mainWindow.workArea.xMin, mainWindow.workArea.xMax), Random.Range(mainWindow.workArea.yMin, mainWindow.workArea.yMax), 0f);
		}
		MainCat mainCat = Object.FindAnyObjectByType<MainCat>();
		RectTransform mainCatTransform = mainCat.transform as RectTransform;
		if (!mainCatTransform)
		{
			cat.transform.position = new Vector3(Random.Range(mainWindow.workArea.xMin, mainWindow.workArea.xMax), Random.Range(mainWindow.workArea.yMin, mainWindow.workArea.yMax), 0f);
			return;
		}
		int catWidth = (int)(mainCatTransform.rect.width * SettingsManager.Instance.CatScaleSetting.GetRealScaleFactor());
		int catHeight = (int)(mainCatTransform.rect.height * SettingsManager.Instance.CatScaleSetting.GetRealScaleFactor());
		Vector3 mainCatPos = mainCat.transform.position;
		Queue<Vector2Int> unexplored = new Queue<Vector2Int>();
		unexplored.Enqueue(new Vector2Int((int)mainCatPos.x, (int)mainCatPos.y));
		HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
		RectTransform catTransform = cat.transform as RectTransform;
		Rect rect = default(Rect);
		Rect otherRect = default(Rect);
		Vector2Int node;
		while (unexplored.TryDequeue(out node))
		{
			rect.Set(node.x, node.y, catWidth, catHeight);
			bool overlapFound = false;
			foreach (RectTransform otherCat in otherCats)
			{
				otherRect.Set(otherCat.position.x, otherCat.position.y, catWidth, catHeight);
				if (rect.Overlaps(otherRect))
				{
					overlapFound = true;
					break;
				}
			}
			otherRect.Set(mainCatTransform.position.x, mainCatTransform.position.y, catWidth, catHeight);
			if (rect.Overlaps(otherRect))
			{
				overlapFound = true;
			}
			if (!overlapFound)
			{
				catTransform.position = new Vector3(node.x, node.y);
				return;
			}
			Vector2Int left = node + Vector2Int.left * catWidth;
			if (mainWindow.workArea.Contains(left) && !visited.Contains(left))
			{
				unexplored.Enqueue(left);
			}
			Vector2Int right = node + Vector2Int.right * catWidth;
			if (mainWindow.workArea.Contains(right) && !visited.Contains(right))
			{
				unexplored.Enqueue(right);
			}
			visited.Add(node);
		}
		cat.transform.position = new Vector3(Random.Range(mainWindow.workArea.xMin, mainWindow.workArea.xMax), Random.Range(mainWindow.workArea.yMin, mainWindow.workArea.yMax), 0f);
	}
}
