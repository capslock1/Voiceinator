using System;
using System.Linq;
using SlopperEngine.Core;
using SlopperEngine.SceneObjects;

namespace Voiceinator;

public class TestInput : SceneObject
{
    [OnInputUpdate]
    void Input(InputUpdateArgs args)
	{
        var joystick = args.GamepadState.FirstOrDefault(a => a != null);
        if(joystick == null) return;

		Console.Write ("Axes: ");
		for (int a = 0; a < joystick.AxisCount; a++ )
			Console.Write($" A{a}:{joystick.GetAxis(a):0.0}");
		System.Console.WriteLine();
		
		Console.Write ("Buttons: ");
		for (int a = 0; a < joystick.ButtonCount; a++ )
			Console.Write($" B{a}:{joystick.IsButtonDown(a)}");
		System.Console.WriteLine();
	}
}
