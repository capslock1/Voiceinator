using System.Linq;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Text;

namespace Voiceinator;

public class TranscribeListener : UIElement
{
	public ButtonMap ListenButton = ButtonMap.BumpL;

	TextBox box;

	public TranscribeListener()
	{
		box = new()
		{
			Text = "buh",
			Scale = 1,
			BackgroundColor = new(0,0,0,.1f),
			TextColor = new(1,1,1,0.2f),
			Horizontal = Alignment.Middle
		};
		UIChildren.Add(box);
		RTTranscriber.TranscriptionFinished += v => {
			box.Text = string.IsNullOrEmpty(v) ? "gruh!" : v;
			SimulatedInput.SendString(v);
		};
	}

	[OnInputUpdate]
	void OnInput(InputUpdateArgs args)
	{
		if(RTTranscriber.Transcribing)
			box.TextColor = Color4.Yellow;
		else box.TextColor = Color4.Limegreen;
		box.TextColor = new(box.TextColor.X, box.TextColor.Y, box.TextColor.Z, 0.2f);

		var gamepad = args.GamepadState.FirstOrDefault(a => a is not null);
		if(gamepad == null) return;

		if(gamepad.IsButtonPressed((int)ListenButton))
		{
			System.Console.WriteLine("start listen");
			RTTranscriber.StartTranscribing();
		}

		if(RTTranscriber.Recording && gamepad.IsButtonReleased((int)ListenButton))
		{
			System.Console.WriteLine("end listen");
			RTTranscriber.StopTranscription();
		}
	}
}
