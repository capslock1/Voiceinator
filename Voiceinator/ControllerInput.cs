using System.Collections.Generic;
using System.Linq;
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

	public void Update(IReadOnlyList<JoystickState> joy)
	{
		var defaultJoy = joy.FirstOrDefault ();
		if (defaultJoy is null) return;

		JoystickState GetJoy (int id) => joy.FirstOrDefault(a => a.Id == id) ?? defaultJoy;

		for (int i = 0; i < _nextButtons.Length; i++) _nextButtons [i] = false;
		foreach (var (ID, Button, IndexOnController) in Layout.ButtonMap.Span)
		{
			if ((uint)Button >= (uint)_buttons.Length) continue;
			if ((uint)IndexOnController >= (uint)GetJoy (ID).ButtonCount) continue;
			
			_nextButtons[(int) Button] |= GetJoy (ID).IsButtonDown(IndexOnController);
		}
		foreach (var (ID, Button, IndexOnController, Neutral, Range) in Layout.AxisToButtonMap.Span)
		{
			if ((uint)Button >= (uint)_buttons.Length) continue;
			if ((uint)IndexOnController >= (uint)GetJoy (ID).AxisCount) continue;
			
			bool down = float.Abs (GetJoy (ID).GetAxis (IndexOnController) - Neutral) > Range;
			_nextButtons[(int) Button] |= down;
		}

		for (int i = 0; i < _nextButtons.Length; i++)
		{
			var previous = _buttons [i].HasFlag (ButtonState.Down);
			var next = _nextButtons [i];
			_buttons [i] = (next ? ButtonState.Down : ButtonState.Up) | (next ^ previous ? ButtonState.Switched : default);
		}
		_stickMain.X = GetJoy (Layout.MainHorizontal.ID).GetAxis(Layout.MainHorizontal.Index) * (Layout.MainHorizontal.Flip ? -1:1);
		_stickMain.Y = GetJoy (Layout.MainVertical.ID).GetAxis(Layout.MainVertical.Index) * (Layout.MainVertical.Flip ? -1:1);
		_stickAux.X = GetJoy (Layout.AuxHorizontal.ID).GetAxis(Layout.AuxHorizontal.Index) * (Layout.AuxHorizontal.Flip ? -1:1);
		_stickAux.Y = GetJoy (Layout.AuxVertical.ID).GetAxis(Layout.AuxVertical.Index) * (Layout.AuxVertical.Flip ? -1:1);
		
		if (_stickMain.LengthSquared > 1) _stickMain.Normalize();
		if (_stickAux.LengthSquared > 1) _stickAux.Normalize();
	}
}
