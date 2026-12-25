using System.Collections.Generic;
using System.IO;
using MiniJSON;
using UnityEngine;

public class HelpDataManager : DataManager<HelpEntry>
{
	private static HelpDataManager _instance;

	public static HelpDataManager Instance
	{
		get
		{
			if (_instance == null)
			{
				string path = Path.Combine(SQSettings.CDN_URL, "Blueprints", "db_Help.json");
				_instance = new HelpDataManager(path);
			}
			return _instance;
		}
	}

	public HelpDataManager(string path)
	{
		base.FilePath = path;
	}

	/// The English manual ships with the game (Resources/GameManual). Other languages keep the server's translated help.
	protected override void ParseRows(List<object> jlist)
	{
		TextAsset manual = (Language.CurrentLanguage() != LanguageCode.EN) ? null : Resources.Load<TextAsset>("GameManual/db_Help");
		base.ParseRows((manual == null) ? jlist : ((List<object>)Json.Deserialize(manual.text)));
	}
}
