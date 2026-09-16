using System.Collections.Generic;
using System.Linq;
using OpenTK.Windowing.GraphicsLibraryFramework;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Text;

namespace Voiceinator;

public class ControllerLayoutDetector : UIElement
{
	SlopConfig.Node _config;
	TextBox _warningDisplay;

	public ControllerLayoutDetector()
	{
		Asset layoutSettings = Asset.GetFile("controller layout.secfg", System.IO.FileMode.OpenOrCreate, System.IO.FileAccess.Read, System.IO.FileShare.None);
		layoutSettings.GetStream ().Dispose ();
		_config = SlopConfig.Parse(layoutSettings);
		UIChildren.Add(_warningDisplay = new()
		{
			BackgroundColor = new(0,0,0,1),
			TextColor = new(1,1,1,1),
			Horizontal = Alignment.Middle,
			Vertical = Alignment.Middle,
			LocalShape = new(.5f,.5f,.5f,.5f),
		});
	}

    [OnInputUpdate]
    void Input(InputUpdateArgs args)
	{
		if(args.GamepadState.FirstOrDefault(a => a != null) == null)
		{
			_warningDisplay.Text = 
@"No controller / gamepad connected.
Please connect one to use voiceinator,
Or press '1' on your keyboard
to quit the program.";		
			if (args.KeyboardState.IsKeyPressed(Keys.D1))
				Program.CloseProgram();
			return;
		}
		else _warningDisplay.Text = "";

		if (ControllersMatchUpWithConfig(args.GamepadState))
		{
			(Parent as UIElement)!.UIChildren.Add(new ControllerListener());
			Destroy();
			return;
		}
	}

	bool ControllersMatchUpWithConfig(IReadOnlyList<JoystickState> args)
	{
		List<(string guid, string name)> configControllers = new();
		foreach(var c in args)
		{
			
		}
	}

	static (ControllerLayout layout, bool configMalformed) Deserialize (SlopConfig.Node layout)
	{
		List<(int ID, NamedButton Button, int IndexOnController)> ButtonMap = new (); 
		List<(int ID, NamedButton Button, int IndexOnController, float Neutral, float Range)> AxisToButtonMap = new ();
		bool MainIsLeft = false;

		bool malformed = false;
		if(layout.TryGetNode("buttons", out var buttons))
			foreach(var button in buttons)
			{
				if (!button.Value.TryGetAsNode(out var buttonNode) || !TryButton (buttonNode))
					malformed = true;
			}
		else malformed = true;

		if (!layout.TryGetString("main is left", out var mainLeftText)) malformed = true;
		if (mainLeftText == "true") MainIsLeft = true;
		else if (mainLeftText != "false") malformed = true;

		return (new (
			ButtonMap.ToArray (),
			AxisToButtonMap.ToArray (), 
			TryAxis ("main horizontal"), 
			TryAxis ("main vertical"), 
			TryAxis ("aux horizontal"), 
			TryAxis ("aux vertical"), 
			MainIsLeft), malformed);

		bool TryButton (SlopConfig.Node node)
		{
			if (node.TryGetString("id", out string? idText) || !int.TryParse(idText, out int ID)
			|| node.TryGetString("namedButton", out string? namedText) || !int.TryParse(namedText, out int ButtonName)
			|| node.TryGetString("indexOnController", out string? indexControllerText) || !int.TryParse(indexControllerText, out int IndexOnController)
			|| node.TryGetString("isAxis", out string? isAxis))
			return false;

			if (isAxis == "false")
			{
				ButtonMap.Add((ID, (NamedButton)ButtonName, IndexOnController));
				return true;
			}
			if (isAxis != "true") return false;

			if (!node.TryGetString("neutral", out string? neutralText) || !float.TryParse(neutralText, out float Neutral)
			|| !node.TryGetString("range", out string? rangeText) || !float.TryParse(rangeText, out float Range))
				return false;
			
			AxisToButtonMap.Add((ID, (NamedButton)ButtonName, IndexOnController, Neutral, Range));
			return true;
		}
		
		ControllerLayout.StickAxis TryAxis(string name)
		{
			if(!layout.TryGetNode(name, out var stick)
			|| !stick.TryGetString("id", out string? idText) || !int.TryParse(idText, out int ID)
			|| !stick.TryGetString("index", out string? indexText) || !int.TryParse(indexText, out int Index)
			|| !stick.TryGetString("flip", out string? flipText))
			{
				malformed = true;
				return new (-1, -1, false);
			}

			if (flipText == "false") return new (ID, Index, false);
			if (flipText == "true") return new (ID, Index, true);
			malformed = true;
			return new (-1, -1, false);
		}
	}
}
