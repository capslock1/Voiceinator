using System.Drawing;
using OpenTK.Windowing.GraphicsLibraryFramework;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Text;

namespace Voiceinator;

public class TranscribeListener : UIElement
{
	TextBox box;

	public TranscribeListener()
	{
		box = new();
		UIChildren.Add(box);
		RTTranscriber.TranscriptionFinished += v => {
			box.Text = v;
			SimulatedKeyboard.SendString(v);
		};
		box.Text = "buh";
		box.Scale = 1;
		box.BackgroundColor = Color.Black;
	}

	[OnInputUpdate]
	void OnInput(InputUpdateArgs args)
	{
		if(RTTranscriber.Transcribing)
			box.TextColor = Color.Yellow;
		else box.TextColor = Color.LimeGreen;

		if(args.KeyboardState.IsKeyPressed(Keys.L) && args.KeyboardState.IsKeyDown(Keys.LeftControl))
		{
			System.Console.WriteLine("start listen");
			RTTranscriber.StartTranscribing();
		}

		if(RTTranscriber.Recording && args.KeyboardState.IsKeyReleased(Keys.L))
		{
			System.Console.WriteLine("end listen");
			RTTranscriber.StopTranscription();
		}
	}
}
