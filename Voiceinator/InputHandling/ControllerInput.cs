using System.Collections.Generic;
using System.Linq;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Text;

namespace Voiceinator.InputHandling;


public class ControllerInput : UIElement
{
	public readonly ControllerLayout.Full CurrentControllerLayout;
	Vector2 _stickMain;
	Vector2 _stickAux;
	ButtonState[] _buttons = new ButtonState[(int)NamedButton.BUTTONCOUNT];
	bool[] _nextButtons = new bool[(int)NamedButton.BUTTONCOUNT];

	int[] _disambiguatedControllers;
	TextBox _disambiguatorText;

	public ControllerInput(ControllerLayout.Full layout)
	{
		CurrentControllerLayout = layout;
		_disambiguatedControllers = new int[layout.Controllers.Length];
		for(int i = 0; i < _disambiguatedControllers.Length; i++) _disambiguatedControllers [i] = -1;
		
		UIChildren.Add(_disambiguatorText = new()
		{
			BackgroundColor = new(0,0,0,1),
			TextColor = new(1,1,1,1),
			Horizontal = Alignment.Middle,
			Vertical = Alignment.Middle,
			LocalShape = new(.5f,.5f,.5f,.5f),
			Scale = 1
		});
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


	[OnInputUpdate]
	void Input(InputUpdateArgs args)
	{
		var joy = args.GamepadState;
		if (!TryDisambiguate (joy))
			return;

		for (int i = 0; i < _nextButtons.Length; i++) _nextButtons [i] = false;
		_stickMain = default;
		_stickAux = default;

		for(int i = 0; i < CurrentControllerLayout.Controllers.Length; i++)
			ReadController (CurrentControllerLayout.Controllers.Span[i], joy[_disambiguatedControllers[i]]);
		
		for (int i = 0; i < _nextButtons.Length; i++)
		{
			var previous = _buttons [i].HasFlag (ButtonState.Down);
			var next = _nextButtons [i];
			_buttons [i] = (next ? ButtonState.Down : ButtonState.Up) | (next ^ previous ? ButtonState.Switched : default);
		}
		if (_stickMain.LengthSquared > 1) _stickMain.Normalize();
		if (_stickAux.LengthSquared > 1) _stickAux.Normalize();
	}

	bool TryDisambiguate (IReadOnlyList<JoystickState> joy)
	{
		var layoutJoy = CurrentControllerLayout.Controllers.Span;
		bool currentFits = true;
		for(int i = 0; i < _disambiguatedControllers.Length; i++)
		{
			ref int j = ref _disambiguatedControllers[i];

			if ((uint) j >= (uint) joy.Count
			|| joy[j] is null
			|| joy[j].Name != layoutJoy[i].Name
			|| joy[j].GUID != layoutJoy[i].GUID) 
			{
				currentFits = false;
				j = -1;
			}
		}
		if (currentFits) 
		{
			_disambiguatorText.Text = "";
			return true;
		}

		for(int i = 0; i < layoutJoy.Length; i++)
		{
			if(_disambiguatedControllers[i] != -1)
				continue;
				
			int formatAtICount = 0;
			for(int j = 0; j < layoutJoy.Length; j++)
				if (layoutJoy[i].GUID == layoutJoy[j].GUID && layoutJoy[i].Name == layoutJoy[j].Name)
					formatAtICount++;

			bool noSimilar = formatAtICount == 1;

			for(int j = 0; j < joy.Count; j++)
				if (layoutJoy[i].GUID == joy[j]?.GUID && layoutJoy[i].Name == joy[j]?.Name)
				{
					formatAtICount--;
					if (noSimilar) _disambiguatedControllers[i] = j;					
				}

			if (formatAtICount > 0)
			{
				_disambiguatorText.Text = 
$@"not enough controllers connected!
missing: '{(layoutJoy[i].DisambiguateName is not null ? $"{layoutJoy[i].DisambiguateName}'/'{layoutJoy[i].Name}" : layoutJoy[i].Name)}'
id: {layoutJoy[i].GUID}";
				return false;
			}
		}

		for(int i = 0; i < layoutJoy.Length; i++)
		{
			ref int j = ref _disambiguatedControllers[i];
			if (j != -1) continue;
			var loc = layoutJoy[i];

			for(int h = 0; h < joy.Count; h++)
			{
				var a = joy [h];
				if (loc.GUID != a?.GUID || loc.Name != a?.Name)
					continue;
				for(int b = 0; b < a.ButtonCount; b++)
					if (a.IsButtonReleased(b))
					{
						j = h;
						return false;
					}
			}

			string? name = loc.DisambiguateName;
			if (!loc.ButtonMap.IsEmpty) name ??= $"the controller with the '{loc.ButtonMap.Span[0].Button}' button";
			if (!loc.AxisMap.IsEmpty) name ??= $"the controller with the '{loc.AxisMap.Span[0].Stick}' button";
			if (!loc.AxisToButtonMap.IsEmpty) name ??= $"the controller with the '{loc.AxisToButtonMap.Span[0].Button}' button";
			name ??= "the useless controller";

			_disambiguatorText.Text =
@$"please press any button (not trigger)
on '{name}'";
			
			return false;
		}

		_disambiguatorText.Text = "something is wrong but i dont quite know what";
		return false;
	}

	void ReadController (ControllerLayout layout, JoystickState joy)
	{
		foreach (var (Button, IndexOnController) in layout.ButtonMap.Span)
		{
			if ((uint)Button >= (uint)_buttons.Length) continue;
			if ((uint)IndexOnController >= (uint)joy.ButtonCount) continue;
			
			_nextButtons[(int) Button] |= joy.IsButtonDown(IndexOnController);
		}
		foreach (var (Button, IndexOnController, Neutral, Range) in layout.AxisToButtonMap.Span)
		{
			if ((uint)Button >= (uint)_buttons.Length) continue;
			if ((uint)IndexOnController >= (uint)joy.AxisCount) continue;
			
			bool down = float.Abs (joy.GetAxis (IndexOnController) - Neutral) > Range;
			_nextButtons[(int) Button] |= down;
		}
		foreach (var direction in layout.AxisMap.Span)
		{
			if ((uint)direction.Index >= (uint)joy.AxisCount) continue;
			float value = joy.GetAxis(direction.Index) * (direction.Flip ? -1:1);
			if (direction.Stick.HasFlag(NamedStick.Main))
			{
				if (direction.IsVertical)
					_stickMain.Y = value;
				else _stickMain.X = value;
			}
			else
			{
				if (direction.IsVertical)
					_stickAux.Y = value;
				else _stickAux.X = value;
			}
		}
	}
}
