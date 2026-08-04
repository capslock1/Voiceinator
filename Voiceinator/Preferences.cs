
using System.Text.Json;
using SlopperEngine.Core;

namespace Voiceinator;

public static class Preferences
{
	public static string? MoonshineFilePath
	{
		get
		{
			if(JsonDocument.Parse(_json.ReadAllText()).RootElement.TryGetProperty(nameof(MoonshineFilePath), out var res))
				return res.GetString();
			return null;
		}
		set
		{
			_json.GetStream();
		}
	}
	static Asset _json;
	public static void Initialize()
	{
		if(_json.AssetExists) return;
		if (!Asset.TryGetFile("preferences.json", out var asset, System.IO.FileMode.OpenOrCreate, System.IO.FileAccess.ReadWrite, System.IO.FileShare.None))
		{
			System.Console.WriteLine("couldnt get preferences file for some reason :(");
			return;
		}
		_json = asset.Value;
	}
}
