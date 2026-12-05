using OpenTK.Mathematics;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Text;
using Voiceinator.InputHandling;

namespace Voiceinator;

public class MenuHandler : UIElement
{
    public static float Deadzone = 0.15f;
    public static float MoveSensitivity = 50;
    public static float ScrollSensitivity = 25f;
    public static float ScrollDirectionDeadzone = 0.4f;

	public readonly ControllerInput Controller;
	public IInputState? InputState {get; private set;}
	public IInputState? FallbackInputState {get; private set;}

	public bool AnyMenuOpen => (_mainMenu ?? _auxMenu) is not null;

    Vector2 _floatMousePos;
    Vector2 _floatScrollPos;
	bool _controlHeldNoTranscriber = false;
	bool _shiftHeldNoTranscriber = false;
	bool _altHeldNoTranscriber = false;

    ControllerMenu? _mainMenu;
    ControllerMenu? _auxMenu;

	TextBox? _returnToMainLayout;
	float _returnMainLayoutTimer;

	public MenuHandler(ControllerInput controller)
	{
		Controller = controller;
	}

	public void SetInputState(IInputState? newState)
	{
		InputState?.OnStateExit();
		InputState = newState;
	}
	public void SetFallbackInputState(IInputState? newState)
	{
		FallbackInputState?.OnStateExit();
		FallbackInputState = newState;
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
        _mainMenu = null;
        _auxMenu = null;
		SetInputState(null);
    }

	[OnFrameUpdate]
	void OnFrame(FrameUpdateArgs args)
	{
        _mainMenu?.Update(Controller.GetStick(NamedStick.MenuMain), Controller.GetButton(NamedButton.MenuConfirmMain));
        _auxMenu?.Update(Controller.GetStick(NamedStick.MenuAux), Controller.GetButton(NamedButton.MenuConfirmAux));

		var state = InputState ?? FallbackInputState;
		if(state is not null) 
		{
			state.Update(this);
			CheckReturnToMainLayout(Controller, args.DeltaTime);
			return;
		}

		if(CheckMenuButtons()) return;

		SimulateTextNavigation();
        if(_mainMenu == null)
        {
            SimulateMouseMovement();
			SimulateMouseScrolling();
			SimulateMouseClicking();
        }
    }

	public bool CheckMenuButtons()
	{
        if (Controller.GetButton(NamedButton.MainMenu).HasFlag(ButtonState.Pressed))
        {
            ClearMenus();
            SetMenu(Menus.MainMenu(this), null);
			return true;
        }

		if(Controller.GetButton(NamedButton.VoiceMenu).HasFlag(ButtonState.Pressed))
		{
			ClearMenus();
			UIChildren.Add(new TranscriberMenu(this));
			SimulateTextNavigation(true);
			return true;
		}
		return false;
	}

    public void SimulateMouseMovement()
    {
        Vector2 axis1 = Controller.GetStick (NamedStick.MouseMove);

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
	}

	public void SimulateMouseScrolling()
	{
        Vector2 axis2 = Controller.GetStick (NamedStick.MouseScroll);

        float moveMag = axis2.Length;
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
	}

	public void SimulateMouseClicking()
	{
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
	}

	public void SimulateTextNavigation(bool forceReleaseAll = false)
	{
        if((!Controller.GetButton(NamedButton.Shift).HasFlag(ButtonState.Down) || forceReleaseAll) && _shiftHeldNoTranscriber)
        {
            _shiftHeldNoTranscriber = false;
            SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Shift);
        }
        if((!Controller.GetButton(NamedButton.Alt).HasFlag(ButtonState.Down) || forceReleaseAll) && _altHeldNoTranscriber)
        {
            _altHeldNoTranscriber = false;
            SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Alt);
        }
		if((!Controller.GetButton(NamedButton.Control).HasFlag(ButtonState.Down) || forceReleaseAll) && _controlHeldNoTranscriber)
		{
			_controlHeldNoTranscriber = false;
			SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
		}

		if(forceReleaseAll) return;

		if (Controller.GetButton(NamedButton.DPadUp).HasFlag(ButtonState.Pressed)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.UpArrow, true);
		if (Controller.GetButton(NamedButton.DPadLeft).HasFlag(ButtonState.Pressed)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.LeftArrow, true);
		if (Controller.GetButton(NamedButton.DPadDown).HasFlag(ButtonState.Pressed)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.DownArrow, true);
		if (Controller.GetButton(NamedButton.DPadRight).HasFlag(ButtonState.Pressed)) SimulatedInput.SendSpecial(SimulatedInput.Keycodes.RightArrow, true);

        if(Controller.GetButton(NamedButton.Alt).HasFlag(ButtonState.Down) && !_altHeldNoTranscriber)
        {
            SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Alt);
            _altHeldNoTranscriber = true;
        }
        if(Controller.GetButton(NamedButton.Shift).HasFlag(ButtonState.Down) && !_shiftHeldNoTranscriber)
        {
            SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Shift);
            _shiftHeldNoTranscriber = true;
        }
		if(Controller.GetButton(NamedButton.Control).HasFlag(ButtonState.Pressed) && !_controlHeldNoTranscriber)
		{
			SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
			_controlHeldNoTranscriber = true;
		}
    }

	void CheckReturnToMainLayout(ControllerInput controller, float deltaTime)
	{
		if (controller.GetButton(NamedButton.Undisable1).HasFlag(ButtonState.Down) && controller.GetButton(NamedButton.Undisable2).HasFlag(ButtonState.Down))
		{
			if (_returnToMainLayout == null)
			{
				_returnToMainLayout = new("hold for main layout :>");
				UIChildren.Add(_returnToMainLayout);
			}
		}
		else Stop();
		
		if (_returnToMainLayout != null)
		{
			Program.ReFloatWindow();
			_returnMainLayoutTimer += deltaTime;
			float t = _returnMainLayoutTimer / 3;
			_returnToMainLayout.TextColor = Color4.White.Multiply(t);
			_returnToMainLayout.BackgroundColor = Color4.Black.Multiply(t);
			if (t > 1) 
			{
				Stop();
				SetInputState(null);
				SetFallbackInputState(null);
				ClearMenus();
			}
		}

		void Stop()
		{
			_returnToMainLayout?.Destroy();
			_returnToMainLayout = null;
			_returnMainLayoutTimer = 0;
		}
	}
}
