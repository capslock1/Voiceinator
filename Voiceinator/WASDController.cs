using OpenTK.Mathematics;
using SlopperEngine.SceneObjects;
using Voiceinator.InputHandling;

namespace Voiceinator;

public class WASDController : SceneObject, IInputState
{
	SimulatedInput.Keycodes _forward = SimulatedInput.Keycodes.A + 22;
	SimulatedInput.Keycodes _backward = SimulatedInput.Keycodes.A + 18;
	SimulatedInput.Keycodes _left = SimulatedInput.Keycodes.A + 0;
	SimulatedInput.Keycodes _right = SimulatedInput.Keycodes.A + 3;
	void IInputState.OnStateExit()
	{
		Destroy();
	}

	void IInputState.Update(MenuHandler handler)
	{
		if(handler.CheckMenuButtons()) return;
		if(handler.AnyMenuOpen) return;

        handler.SimulateMouseMovement();
		handler.SimulateMouseClicking();

        Vector2 input = handler.Controller.GetStick (NamedStick.MouseScroll);
		AxisToKeyboard(-input.Y, _backward);
		AxisToKeyboard(input.Y, _forward);
		AxisToKeyboard(input.X, _right);
		AxisToKeyboard(-input.X, _left);
	}

	void AxisToKeyboard(float direction, SimulatedInput.Keycodes code)
	{
		const float DeadZone = 0.2f;
		if (direction > DeadZone)
            SimulatedInput.StartKeystroke(code);
		else SimulatedInput.ReleaseKeystroke(code); 
	}
}
