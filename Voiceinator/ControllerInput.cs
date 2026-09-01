using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Voiceinator;

public class ControllerInput
{
	public readonly ControllerLayout Layout;
	Vector2 _stickMain;
	Vector2 _stickAux;
	ButtonState[] _buttons = new ButtonState[(int)NamedButton.BUTTONCOUNT];
	bool[] _nextButtons = new bool[(int)NamedButton.BUTTONCOUNT];

	public ControllerInput(ControllerLayout layout)
	{
		Layout = layout;
	}

	public ButtonState GetButton(NamedButton button)
	{
		if ((uint)button >= (uint)NamedButton.BUTTONCOUNT) return ButtonState.Undefined;
		return _buttons [(int) button];
	}

	public Vector2 GetStick(NamedStick stick)
	{
		// if (!Layout.SwapMouseStick || stick.HasFlag(NamedStick.Menu))
			return stick.HasFlag(NamedStick.Main) ? _stickMain : _stickAux;
		// return !stick.HasFlag(NamedStick.Main) ? _stickMain : _stickAux;
	}

	public void Update(JoystickState joy)
	{
		for (int i = 0; i < _nextButtons.Length; i++) _nextButtons [i] = false;
		foreach (var but in Layout.ButtonMap.Span)
		{
			if ((uint)but.Item1 >= (uint)_buttons.Length) continue;
			if ((uint)but.Item2 >= (uint)joy.ButtonCount) continue;
			_nextButtons[(int) but.Item1] |= joy.IsButtonDown(but.Item2);
		}
		foreach (var trigger in Layout.AxisToButtonMap.Span)
		{
			if ((uint)trigger.Item1 >= (uint)_buttons.Length) continue;
			if ((uint)trigger.Item2 >= (uint)joy.AxisCount) continue;
			bool down = float.Abs (joy.GetAxis (trigger.Item2) - trigger.Neutral) > trigger.Range;
			_nextButtons[(int) trigger.Item1] |= down;
		}
		for (int i = 0; i < _nextButtons.Length; i++)
		{
			var previous = _buttons [i].HasFlag (ButtonState.Down);
			var next = _nextButtons [i];
			_buttons [i] = (next ? ButtonState.Down : ButtonState.Up) | (next ^ previous ? ButtonState.Switched : default);
		}
		_stickMain.X = joy.GetAxis(Layout.MainStick.X);
		_stickMain.Y = -joy.GetAxis(Layout.MainStick.Y);
		_stickAux.X = joy.GetAxis(Layout.AuxStick.X);
		_stickAux.Y = -joy.GetAxis(Layout.AuxStick.Y);
		if (_stickMain.LengthSquared > 1) _stickMain.Normalize();
		if (_stickAux.LengthSquared > 1) _stickAux.Normalize();
	}
}
