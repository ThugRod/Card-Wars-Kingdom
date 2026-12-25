using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

/// Heroes that ship inside the game instead of coming from the server's blueprints (Resources/BundledHeroes).
/// A bundled row replaces a server row with the same ID, so everyone on the same version has the same hero.
public static class BundledData
{
	public static List<object> Merge(List<object> serverRows, string fileName)
	{
		TextAsset asset = Resources.Load<TextAsset>("BundledHeroes/" + fileName);
		if (asset == null)
		{
			Debug.LogError("Bundled data missing: " + fileName);
			return serverRows;
		}
		List<object> bundled = (List<object>)Json.Deserialize(asset.text);
		HashSet<string> ids = new HashSet<string>();
		foreach (object row in bundled)
		{
			ids.Add(GetID(row));
		}
		List<object> merged = serverRows.FindAll((object row) => !ids.Contains(GetID(row)));
		merged.AddRange(bundled);
		return merged;
	}

	private static string GetID(object row)
	{
		return TFUtils.LoadString((Dictionary<string, object>)row, "ID", string.Empty);
	}
}
