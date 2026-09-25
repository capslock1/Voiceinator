using System.Collections.Generic;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Display;
using SlopperEngine.UI.Text;

namespace Voiceinator.InputHandling;


public class TestInput : UIElement
{
	static Color4<Rgba> _black = new(0,0,0,1);
	static Color4<Rgba> _white = new(1,1,1,1);

	public int ControllerIndex = 0;
	public float ActualHeight {get; private set;}

	TextBox _label;
	List<TextBox> _buttons = new ();
	List<(TextBox, UIElement)> _axes = new ();
	Vector2 _pixelScale;

	public TestInput ()
	{
		UIChildren.Add (_label = new()
		{
			BackgroundColor = _black,
			TextColor = _white,
			Horizontal = Alignment.Max,
			Vertical = Alignment.Min,
			LocalShape = new(0,1,0,1),
			Scale = 1
		});
	}

    [OnInputUpdate]
    void Input(InputUpdateArgs args)
	{
		JoystickState joystick;
		if ((uint) ControllerIndex >= (uint) args.GamepadState.Count
		|| (joystick = args.GamepadState[ControllerIndex]) is null)
		{
			_label.Text = $"no controller {ControllerIndex}";
			return;
		}

		_label.Text = $"controller {ControllerIndex} '{joystick.Name}'";
		Format (joystick);

		for (int a = 0; a < joystick.AxisCount; a++)
		{
			float val = joystick.GetAxis(a) * 0.5f + 0.5f;
			_axes [a].Item1.LocalShape = new (val,0.5f,val,0.5f);
		}
		
		for (int a = 0; a < joystick.ButtonCount; a++)
		{
			_buttons [a].TextColor = !joystick.IsButtonDown(a) ? _white : _black;
			_buttons [a].BackgroundColor = joystick.IsButtonDown(a) ? _white : _black;
		}
	}

	void Format (JoystickState joystick)
	{
		int differenceButtons = joystick.ButtonCount - _buttons.Count;
		int differenceAxes = joystick.AxisCount - _axes.Count;
		Vector2 pixelScale = LastRenderer?.GetPixelScale() ?? (0,0) * LastGlobalShape.Size;

		if (differenceButtons == 0 && differenceAxes == 0 && pixelScale == _pixelScale)
			return;

		_pixelScale = pixelScale;
			
		for(int i = 0; i < differenceButtons; i++)
		{
			TextBox t = new()
			{
				Text = $"bn{_buttons.Count}",
				BackgroundColor = _black,
				TextColor = _white,
				Horizontal = Alignment.Middle,
				Vertical = Alignment.Middle,
				LocalShape = new(.5f,.5f,.5f,.5f),
				Scale = 1
			};
			_buttons.Add(t);
			UIChildren.Add(t);
		}
		for(int i = 0; i < -differenceButtons; i++)
		{
			_buttons[^1].Destroy();
			_buttons.RemoveAt(_buttons.Count-1);
		}
			
		for(int i = 0; i < differenceAxes; i++)
		{
			ColorRectangle s = new (default, new (.5f,.5f,.5f,1));
			TextBox t = new()
			{
				Text = $"xs{_axes.Count}",
				BackgroundColor = _black,
				TextColor = _white,
				Horizontal = Alignment.Middle,
				Vertical = Alignment.Middle,
				LocalShape = new(.5f,.5f,.5f,.5f),
				Scale = 1
			};
			_axes.Add((t, s));
			s.UIChildren.Add(t);
			UIChildren.Add(s);
		}
		for(int i = 0; i < -differenceAxes; i++)
		{
			_axes[^1].Item2.Destroy();
			_axes.RemoveAt(_axes.Count-1);
		}

		Vector2 pad = _pixelScale * 8;
		pad.Y *= -1;
		Vector2 position = new (pad.X, 1 + pad.Y * 3);
		for (int a = 0; a < joystick.AxisCount; a++)
		{
			Vector2 size = pad * (8,-1);
			if (position.X + size.X > 1) position = new (pad.X, position.Y + pad.Y * 1.5f);
			_axes [a].Item2.LocalShape = new (Vector2.ComponentMin (position, position + size), Vector2.ComponentMax (position, position + size));
			position.X += size.X + pad.X;
		}
		for (int a = 0; a < joystick.ButtonCount; a++)
		{
			Vector2 size = pad * (1.5f,-1);
			if (position.X + size.X > 1) position = new (pad.X, position.Y + pad.Y * 1.5f);
			_buttons [a].LocalShape = new (Vector2.ComponentMin (position, position + size), Vector2.ComponentMax (position, position + size));
			position.X += size.X + pad.X;
		}
		ActualHeight = 1 - pad.Y - position.Y;
	}

	public class All : UIElement
	{
		List<TestInput> _displays = new ();

		[OnInputUpdate]
		void Input(InputUpdateArgs args)
		{
			int currentDisplayIndex = 0;
			float currentHeight = 1;
			foreach (var joy in args.GamepadState)
			{
				if (joy is null) continue;
				if (currentDisplayIndex >= _displays.Count) 
				{
					TestInput t = new ();
					_displays.Add (t);
					UIChildren.Add(t);
				}

				var current = _displays [currentDisplayIndex];
				currentDisplayIndex ++;
				current.ControllerIndex = joy.Id;
				current.LocalShape = new (0,currentHeight-1,1,currentHeight);
				currentHeight -= current.ActualHeight;
			}
			for(int i = 0; i < _displays.Count - currentDisplayIndex; i++)
			{
				_displays[^1].Destroy();
				_displays.RemoveAt(_displays.Count-1);
			}
		}
	}
}
