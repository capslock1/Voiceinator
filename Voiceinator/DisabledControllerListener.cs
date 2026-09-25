using System.Linq;
using OpenTK.Mathematics;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Text;
using Voiceinator.InputHandling;

namespace Voiceinator;

public class DisabledControllerListener(ControllerInput Controller) : UIElement
{
	TextBox? _holdingShareOptions;
	float _holdingTimer;

	[OnFrameUpdate]
	void OnFrame(FrameUpdateArgs args)
	{
		if (Controller.GetButton(NamedButton.Undisable1).HasFlag(ButtonState.Down) && Controller.GetButton(NamedButton.Undisable2).HasFlag(ButtonState.Down))
		{
			if (_holdingShareOptions == null)
			{
				_holdingShareOptions = new("keep holding :>");
				UIChildren.Add(_holdingShareOptions);
			}
		}
		else
		{
			_holdingShareOptions?.Destroy();
			_holdingShareOptions = null;
			_holdingTimer = 0;
		}
		
		if (_holdingShareOptions != null)
		{
			Program.ReFloatWindow();
			_holdingTimer += args.DeltaTime;
			float t = _holdingTimer / 3;
			_holdingShareOptions.TextColor = Color4.White.Multiply(float.Sqrt(t));
			if (t > 1)
			{
				(Parent as UIElement)!.UIChildren.Add(new ControllerListener(Controller));
				Destroy();
			}
		}
	}
}
