using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Voiceinator;

public class ControllerInput
{
	public readonly ControllerLayout Layout;
	Vector2 _stickMain;
	Vector2 _stickAux;
	ButtonState[] _buttons = new ButtonState[(int)NamedButton.BUTTONCOUNT];
	float[] _previousButtonAxes;

	public ControllerInput(ControllerLayout layout)
	{
		Layout = layout;
		_previousButtonAxes = new float [layout.AxisToButtonMap.Length];
	}

	public ButtonState GetButton(NamedButton button)
	{
		if ((uint)button >= (uint)NamedButton.BUTTONCOUNT) return ButtonState.Undefined;
		return _buttons [(int) button];
	}

	public Vector2 GetStick(NamedStick stick)
	{
		if (!Layout.SwapMouseStick || stick.HasFlag(NamedStick.Menu))
			return stick.HasFlag(NamedStick.Main) ? _stickMain : _stickAux;
		return !stick.HasFlag(NamedStick.Main) ? _stickMain : _stickAux;
	}

	public void Update(JoystickState joy)
	{
		foreach (var but in Layout.ButtonMap.Span)
		{
			if ((uint)but.Item1 >= (uint)_buttons.Length) continue;
			var res = joy.IsButtonDown(but.Item2) ? ButtonState.Down : ButtonState.Up;
			if (joy.IsButtonPressed (but.Item2)) res = ButtonState.Pressed;
			if (joy.IsButtonReleased (but.Item2)) res = ButtonState.Released;
			_buttons[(int) but.Item1] = res;
		}
		for(int i = 0; i < Layout.AxisToButtonMap.Span.Length; i++)
		{
			var trigger = Layout.AxisToButtonMap.Span[i];
			if ((uint)trigger.Item1 >= (uint)_buttons.Length) continue;
			var triggerValue = joy.GetAxis(trigger.Item2);
			var res = triggerValue > 0 ? ButtonState.Down : ButtonState.Up;
			if (_previousButtonAxes[i] < 0 && triggerValue >= 0) res |= ButtonState.Pressed;
			if (_previousButtonAxes[i] > 0 && triggerValue <= 0) res |= ButtonState.Released;
			_previousButtonAxes[i] = triggerValue;
			_buttons[(int) trigger.Item1] = res;
		}
		_stickMain.X = joy.GetAxis(Layout.MainStick.X);
		_stickMain.Y = -joy.GetAxis(Layout.MainStick.Y);
		_stickAux.X = joy.GetAxis(Layout.AuxStick.X);
		_stickAux.Y = -joy.GetAxis(Layout.AuxStick.Y);
		if (_stickMain.LengthSquared > 1) _stickMain.Normalize();
		if (_stickAux.LengthSquared > 1) _stickAux.Normalize();
	}
}
