using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace BongoCat.SteamJsonParser;

public class SteamBundleExchange : ScriptableObject
{
	public int Id;

	[SerializeField]
	private string _name;

	[FormerlySerializedAs("_exchangeItems")]
	[SerializeField]
	private List<SteamItemUnity> _input;

	[FormerlySerializedAs("_bundleItems")]
	[SerializeField]
	private List<SteamItemUnity> _output;

	public List<SteamItemUnity> Output => _output;

	public List<SteamItemUnity> Input => _input;

	public SteamItemBackend ToSteamItemBackend()
	{
		string bundleIds = "";
		if (_output.Count > 0)
		{
			bundleIds += _output[0].Id;
			for (int j = 1; j < _output.Count; j++)
			{
				bundleIds += $";{_output[j].Id}";
			}
		}
		string exchangeItemIds = "";
		if (_input.Count > 0)
		{
			exchangeItemIds += _input[0].Id;
			for (int i = 1; i < _input.Count; i++)
			{
				exchangeItemIds += $",{_input[i].Id}";
			}
		}
		return new SteamItemBackend
		{
			itemdefid = Id,
			type = "bundle",
			bundle = bundleIds,
			name = _name,
			tradable = false,
			marketable = false,
			description = "",
			store_tags = "",
			exchange = exchangeItemIds,
			auto_stack = false
		};
	}
}
