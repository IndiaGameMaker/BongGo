using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Steamworks;
using UnityEngine;

namespace BongoCat.Testing;

public class DeletionTesting : MonoBehaviour
{
	private struct InventorySaveData
	{
		public int ItemId;

		public int Quantity;
	}

	private SteamInventoryResult_t _resultHandle;

	private List<InventorySaveData> _savedInventory = new List<InventorySaveData>();

	private int _steamItemToGenerateId;

	private IEnumerator Start()
	{
		_resultHandle = SteamInventoryResult_t.Invalid;
		yield return new WaitUntil(() => CatInventory.Instance.WasLoadedFromSteam);
		SaveInventory();
	}

	private void OnInventoryResultReady(SteamInventoryResultReady_t result)
	{
		if (!(result.m_handle != _resultHandle) && result.m_result == EResult.k_EResultOK)
		{
			CatInventory.Instance.RestartRoutine();
			CleanupHandle();
		}
	}

	private void CleanupHandle()
	{
		if (_resultHandle != SteamInventoryResult_t.Invalid)
		{
			SteamInventory.DestroyResult(_resultHandle);
			_resultHandle = SteamInventoryResult_t.Invalid;
		}
	}

	public void OnEndEdit(string itemIdString)
	{
		int.TryParse(itemIdString, out _steamItemToGenerateId);
	}

	public void GenerateItem()
	{
		SteamItemDef_t[] itemToGenerate = new SteamItemDef_t[1]
		{
			new SteamItemDef_t(_steamItemToGenerateId)
		};
		uint[] quantities = new uint[1] { 1u };
		SteamInventory.GenerateItems(out _resultHandle, itemToGenerate, quantities, 1u);
	}

	public void SaveInventory()
	{
		_savedInventory.Clear();
		foreach (SteamItem item2 in CatInventory.Instance.Items.Where((SteamItem item) => item.ItemAmount > 0))
		{
			InventorySaveData inventorySaveData2 = default(InventorySaveData);
			inventorySaveData2.ItemId = item2.SteamItemDefId;
			inventorySaveData2.Quantity = item2.ItemAmount;
			InventorySaveData inventorySaveData = inventorySaveData2;
			_savedInventory.Add(inventorySaveData);
		}
	}

	public void RestoreInventory()
	{
		SteamItemDef_t[] itemsToRestore = new SteamItemDef_t[_savedInventory.Count];
		uint[] quantities = new uint[_savedInventory.Count];
		for (int i = 0; i < _savedInventory.Count; i++)
		{
			itemsToRestore[i] = new SteamItemDef_t(_savedInventory[i].ItemId);
			quantities[i] = (uint)_savedInventory[i].Quantity;
		}
		SteamInventory.GenerateItems(out _resultHandle, itemsToRestore, quantities, (uint)itemsToRestore.Length);
	}
}
