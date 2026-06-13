using System.Linq;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Text;

namespace Voiceinator;

public class TranscribeListener : UIElement
{
	public int ControllerButtonListenIndex;

	TextBox box;

	public TranscribeListener()
	{
		box = new()
		{
			Text = "buh",
			Scale = 1,
			BackgroundColor = Color4.Black,
			Horizontal = Alignment.Middle
		};
		UIChildren.Add(box);
		RTTranscriber.TranscriptionFinished += v => {
			box.Text = string.IsNullOrEmpty(v) ? "gruh!" : v;
			SimulatedKeyboard.SendString(v);
		};
	}

	[OnInputUpdate]
	void OnInput(InputUpdateArgs args)
	{
		if(RTTranscriber.Transcribing)
			box.TextColor = Color4.Yellow;
		else box.TextColor = Color4.Limegreen;

		var gamepad = args.GamepadState.First(a => a is not null);

		if(gamepad.IsButtonPressed(ControllerButtonListenIndex))
		{
			System.Console.WriteLine("start listen");
			RTTranscriber.StartTranscribing();
		}

		if(RTTranscriber.Recording && gamepad.IsButtonReleased(ControllerButtonListenIndex))
		{
			System.Console.WriteLine("end listen");
			RTTranscriber.StopTranscription();
		}
	}
}
