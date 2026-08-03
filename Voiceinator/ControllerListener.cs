
using System.Linq;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;

namespace Voiceinator;

public class ControllerListener : UIElement
{
    public static float Deadzone = 0.2f;
    public static float MoveSensitivity = 50;
    public static float ScrollSensitivity = 12.5f;
    public static float ScrollDirectionDeadzone = 0.4f;

    Vector2 _floatMousePos;
    Vector2 _floatScrollPos;
	bool _controlHeldNoTranscriber = false;
	bool _shiftHeldNoTranscriber = false;
	bool _altHeldNoTranscriber = false;

    ControllerMenu? _mainMenu;
    ControllerMenu? _auxMenu;
	TranscriberMenu? _transcriberMenu;

    public void SetMenu(ControllerMenu main, ControllerMenu? aux = null)
    {
        Program.ReFloatWindow();

        _mainMenu?.Destroy();
        _mainMenu = main;
        UIChildren.Add(main);

        if(aux != null)
        {
            _auxMenu?.Destroy();
            _auxMenu = aux;
            UIChildren.Add(aux);
        } 
    }

    public void ClearMenus()
    {
        _mainMenu?.Destroy();
        _auxMenu?.Destroy();
		_transcriberMenu?.Destroy();
        _mainMenu = null;
        _auxMenu = null;
		_transcriberMenu = null;
    }

    [OnInputUpdate]
    void Input(InputUpdateArgs args)
    {
        var joy = args.GamepadState.FirstOrDefault(a => a != null);

        if(joy == null) return;
        if(joy.AxisCount < 6) return;

        if (joy.IsButtonPressed((int)ButtonMap.Share))
        {
            ClearMenus();
            SetMenu(Menus.MainMenu(this), null);
        }

		if (joy.IsButtonPressed((int)ButtonMap.BumpR))
		{
			SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
			SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.A+3);
		}
		if (joy.IsButtonReleased((int)ButtonMap.BumpR))
		{
			SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.A+3);
			SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
		}

		if(joy.IsButtonReleased((int)ButtonMap.BumpL))
		{
			ClearMenus();
			_transcriberMenu ??= new(this);
			UIChildren.Add(_transcriberMenu);
		}

		if(_transcriberMenu == null)
		{
			if (joy.IsButtonPressed((int)ButtonMap.DpadU)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.UpArrow);
			if (joy.IsButtonPressed((int)ButtonMap.DpadL)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.LeftArrow);
			if (joy.IsButtonPressed((int)ButtonMap.DpadD)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.DownArrow);
			if (joy.IsButtonPressed((int)ButtonMap.DpadR)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.RightArrow);
			
			if(joy.IsButtonPressed((int)ButtonMap.Top))
			{
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				_controlHeldNoTranscriber = true;
			}
			if(joy.IsButtonReleased((int)ButtonMap.Top))
			{
				_controlHeldNoTranscriber = false;
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}
		}
		else 
        {
            if (_controlHeldNoTranscriber)
            {
                _controlHeldNoTranscriber = false;
                SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
            }
        }


        if(_mainMenu == null && _transcriberMenu == null)
        {
            SimulateMouseInput(joy);
            return;
        }
		else 
        {
            if (_shiftHeldNoTranscriber)
            {
                _shiftHeldNoTranscriber = false;
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Shift);
            }
            if (_altHeldNoTranscriber)
            {
                _altHeldNoTranscriber = false;
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Alt);
            }
        }

        Vector2 axis1 = new(joy.GetAxis(0), -joy.GetAxis(1));
        Vector2 axis2 = new(joy.GetAxis(2), -joy.GetAxis(3));

        if(axis1.LengthSquared > 1) axis1.Normalize();
        if(axis2.LengthSquared > 1) axis2.Normalize();

        _mainMenu?.Update(axis1, joy.GetAxis(4));
        _auxMenu?.Update(axis2, joy.GetAxis(5));

		_transcriberMenu?.InputUpdate(joy);
    }

    void SimulateMouseInput(JoystickState joy)
    {
        Vector2 axis1 = new(joy.GetAxis(0), -joy.GetAxis(1));
        Vector2 axis2 = new(joy.GetAxis(2), -joy.GetAxis(3));

        float moveMag = axis1.Length;
        if(moveMag > 1)
        {
            axis1.Normalize();
            moveMag = 1;
        }
        if(moveMag > Deadzone)
        {
            axis1 *= moveMag - Deadzone;
			axis1 /= 1 - Deadzone;
            axis1 *= MoveSensitivity;
            _floatMousePos += axis1;
            Vector2i intMousePos = (Vector2i)_floatMousePos;
            if(intMousePos != default)
            {
                _floatMousePos -= intMousePos;
                SimulatedInput.MoveMouse(intMousePos.X, -intMousePos.Y);
            }
        }

        moveMag = axis2.Length;
        if(moveMag > 1)
        {
            axis2.Normalize();
            moveMag = 1;
        }
        if(moveMag > Deadzone)
        {
            float absX = float.Abs(axis2.X);
            float absY = float.Abs(axis2.Y);
            if(absX < absY * ScrollDirectionDeadzone) axis2.X = 0;
            if(absY < absX * ScrollDirectionDeadzone) axis2.Y = 0;
            axis2 *= moveMag;
            axis2 *= ScrollSensitivity;
            _floatScrollPos += axis2;
            Vector2i intScrollPos = (Vector2i)_floatScrollPos;
            if(intScrollPos != default)
            {
                _floatScrollPos -= intScrollPos;
                SimulatedInput.Scroll(intScrollPos.X, intScrollPos.Y);
            }
        }

        if(joy.IsButtonPressed((int)ButtonMap.Left))
            SimulatedInput.Click(MouseButton.Left);
        if(joy.IsButtonReleased((int)ButtonMap.Left))
            SimulatedInput.Unclick(MouseButton.Left);
            
        if(joy.IsButtonPressed((int)ButtonMap.Bottom))
            SimulatedInput.Click(MouseButton.Middle);
        if(joy.IsButtonReleased((int)ButtonMap.Bottom))
            SimulatedInput.Unclick(MouseButton.Middle);
            
        if(joy.IsButtonPressed((int)ButtonMap.Right))
            SimulatedInput.Click(MouseButton.Right);
        if(joy.IsButtonReleased((int)ButtonMap.Right))
            SimulatedInput.Unclick(MouseButton.Right);

        if(joy.GetAxis(4) > 0 && !_shiftHeldNoTranscriber)
        {
            SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Shift);
            _shiftHeldNoTranscriber = true;
        }
        if(joy.GetAxis(4) <= 0 && _shiftHeldNoTranscriber)
        {
            _shiftHeldNoTranscriber = false;
            SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Shift);
        }
        if(joy.GetAxis(5) > 0 && !_altHeldNoTranscriber)
        {
            SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Alt);
            _altHeldNoTranscriber = true;
        }
        if(joy.GetAxis(5) <= 0 && _altHeldNoTranscriber)
        {
            _altHeldNoTranscriber = false;
            SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Alt);
        }
    }

    // protected override UIElementSize GetSizeConstraints()
    // {
    //     return new(Alignment.Middle, Alignment.Middle, 100, 100, 100, 100);
    // }
}
