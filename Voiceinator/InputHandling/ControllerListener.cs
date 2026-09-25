
using System.Linq;
using OpenTK.Mathematics;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;

namespace Voiceinator.InputHandling;


public class ControllerListener : UIElement
{
    public static float Deadzone = 0.15f;
    public static float MoveSensitivity = 50;
    public static float ScrollSensitivity = 25f;
    public static float ScrollDirectionDeadzone = 0.4f;

	public readonly ControllerInput Controller;

    Vector2 _floatMousePos;
    Vector2 _floatScrollPos;
	bool _controlHeldNoTranscriber = false;
	bool _shiftHeldNoTranscriber = false;
	bool _altHeldNoTranscriber = false;

    ControllerMenu? _mainMenu;
    ControllerMenu? _auxMenu;
	TranscriberMenu? _transcriberMenu;

	public ControllerListener(ControllerInput controller)
	{
		Controller = controller;
	}

    public void SetMenu(ControllerMenu main, ControllerMenu? aux = null)
    {
        _mainMenu?.Destroy();
        _mainMenu = main;
        UIChildren.Add(main);
		if(Controller.CurrentControllerLayout.MainIsThrottle)
			main.ArrangeForThrottle();

        if(aux != null)
        {
            _auxMenu?.Destroy();
            _auxMenu = aux;
            UIChildren.Add(aux);

			if(!Controller.CurrentControllerLayout.MainStickIsLeft)
				(main.LocalShape, aux.LocalShape) = (aux.LocalShape, main.LocalShape);
			if(Controller.CurrentControllerLayout.AuxIsThrottle)
				aux.ArrangeForThrottle();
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

	[OnFrameUpdate]
	void OnFrame(FrameUpdateArgs args)
	{
        if (Controller.GetButton(NamedButton.MainMenu).HasFlag(ButtonState.Pressed))
        {
            ClearMenus();
            SetMenu(Menus.MainMenu(this), null);
        }

		if(Controller.GetButton(NamedButton.VoiceMenu).HasFlag(ButtonState.Pressed) && _transcriberMenu == null)
		{
			ClearMenus();
			_transcriberMenu = new(this);
			UIChildren.Add(_transcriberMenu);
		}

		if(_transcriberMenu == null)
		{
			if (Controller.GetButton(NamedButton.DPadUp).HasFlag(ButtonState.Pressed)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.UpArrow, true);
			if (Controller.GetButton(NamedButton.DPadLeft).HasFlag(ButtonState.Pressed)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.LeftArrow, true);
			if (Controller.GetButton(NamedButton.DPadDown).HasFlag(ButtonState.Pressed)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.DownArrow, true);
			if (Controller.GetButton(NamedButton.DPadRight).HasFlag(ButtonState.Pressed)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.RightArrow, true);
			
			if(Controller.GetButton(NamedButton.Control).HasFlag(ButtonState.Pressed))
			{
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				_controlHeldNoTranscriber = true;
			}
			if(Controller.GetButton(NamedButton.Control).HasFlag(ButtonState.Released))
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
            SimulateMouseInput();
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

        _mainMenu?.Update(Controller.GetStick(NamedStick.MenuMain), Controller.GetButton(NamedButton.MenuConfirmMain));
        _auxMenu?.Update(Controller.GetStick(NamedStick.MenuAux), Controller.GetButton(NamedButton.MenuConfirmAux));

		_transcriberMenu?.InputUpdate(Controller);
    }

    void SimulateMouseInput()
    {
        Vector2 axis1 = Controller.GetStick (NamedStick.MouseMove);
        Vector2 axis2 = Controller.GetStick (NamedStick.MouseScroll);

        float moveMag = axis1.Length;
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

        if(Controller.GetButton(NamedButton.ClickLeft).HasFlag(ButtonState.Pressed))
            SimulatedInput.Click(MouseButton.Left);
        if(Controller.GetButton(NamedButton.ClickLeft).HasFlag(ButtonState.Released))
            SimulatedInput.Unclick(MouseButton.Left);
            
        if(Controller.GetButton(NamedButton.ClickMiddle).HasFlag(ButtonState.Pressed))
            SimulatedInput.Click(MouseButton.Middle);
        if(Controller.GetButton(NamedButton.ClickMiddle).HasFlag(ButtonState.Released))
            SimulatedInput.Unclick(MouseButton.Middle);
            
        if(Controller.GetButton(NamedButton.ClickRight).HasFlag(ButtonState.Pressed))
            SimulatedInput.Click(MouseButton.Right);
        if(Controller.GetButton(NamedButton.ClickRight).HasFlag(ButtonState.Released))
            SimulatedInput.Unclick(MouseButton.Right);

        if(Controller.GetButton(NamedButton.Shift).HasFlag(ButtonState.Down) && !_shiftHeldNoTranscriber)
        {
            SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Shift);
            _shiftHeldNoTranscriber = true;
        }
        if(!Controller.GetButton(NamedButton.Shift).HasFlag(ButtonState.Down) && _shiftHeldNoTranscriber)
        {
            _shiftHeldNoTranscriber = false;
            SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Shift);
        }
        if(Controller.GetButton(NamedButton.Alt).HasFlag(ButtonState.Down) && !_altHeldNoTranscriber)
        {
            SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Alt);
            _altHeldNoTranscriber = true;
        }
        if(!Controller.GetButton(NamedButton.Alt).HasFlag(ButtonState.Down) && _altHeldNoTranscriber)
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
