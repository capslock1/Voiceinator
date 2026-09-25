using System;

namespace Voiceinator.InputHandling;

[Flags]
public enum ButtonState
{
	Undefined = 0,
	Down = 0b1, 
	Up = 0b10, 
	Switched = 0b100,
	Pressed = 0b101, 
	Released = 0b110
}
