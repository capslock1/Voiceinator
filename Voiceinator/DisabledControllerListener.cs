using System.Linq;
using OpenTK.Mathematics;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Text;

namespace Voiceinator;

public class DisabledControllerListener : UIElement
{
	ControllerInput _controller = new (ControllerLayout.Default);
	TextBox? _holdingShareOptions;
	float _holdingTimer;

    [OnInputUpdate]
    void Input(InputUpdateArgs args)
    {
        var joy = args.GamepadState.FirstOrDefault(a => a != null);
        if(joy == null) return;

		_controller.Update(joy);

		if(_controller.GetButton(NamedButton.MainMenu).HasFlag(ButtonState.Down) && _controller.GetButton(NamedButton.Undisable).HasFlag(ButtonState.Down))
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
	}

	[OnFrameUpdate]
	void Update(FrameUpdateArgs args)
	{
		if(_holdingShareOptions != null)
		{
        	Program.ReFloatWindow();
			_holdingTimer += args.DeltaTime;
			float t = _holdingTimer / 3;
			_holdingShareOptions.TextColor = Color4.White.Multiply(float.Sqrt(t));
			if(t > 1)
			{
				(Parent as UIElement)!.UIChildren.Add(new ControllerListener());
				Destroy();
			}
		}
	}
}
