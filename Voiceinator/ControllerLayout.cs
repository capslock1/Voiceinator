using System;
using OpenTK.Mathematics;

namespace Voiceinator;

public readonly record struct ControllerLayout(
	ReadOnlyMemory<(NamedButton, int)> ButtonMap, 
	ReadOnlyMemory<(NamedButton, int, float Neutral, float Range)> AxisToButtonMap,
	Vector2i MainStick,
	Vector2i AuxStick,
	bool SwapMenuPositions = false,
	bool AuxIsThrottle = false)
{
	public static readonly ControllerLayout Xbox = new(
		new (NamedButton, int)[] {
			(NamedButton.ClickLeft, 2),
			(NamedButton.ClickMiddle, 0),
			(NamedButton.ClickRight, 1),

			(NamedButton.DPadDown, 12),
			(NamedButton.DPadUp, 10),
			(NamedButton.DPadRight, 11),
			(NamedButton.DPadLeft, 13),

			(NamedButton.MainMenu, 6),
			(NamedButton.Undisable1, 6),
			(NamedButton.Undisable2, 7),
			(NamedButton.VoiceMenu, 4),

			(NamedButton.VoiceMenuFindAuto, 0),
			(NamedButton.VoiceMenuControl, 3),
			(NamedButton.VoiceMenuShift, 2),

			(NamedButton.Control, 3),
		},
		new (NamedButton, int, float, float)[] {
			(NamedButton.Shift, 4, -1, 1),
			(NamedButton.Alt, 5, -1, 1),

			(NamedButton.MenuConfirmLeft, 4, -1, 1),
			(NamedButton.MenuConfirmRight, 5, -1, 1),
		},
		(0,1), (2,3)
	);
	public static readonly ControllerLayout FlightStick = new(
		new (NamedButton, int)[] {
			(NamedButton.ClickLeft, 0),
			(NamedButton.ClickMiddle, 1),
			(NamedButton.ClickRight, 3),

			(NamedButton.MenuConfirmLeft, 0),
			(NamedButton.MenuConfirmRight, 8),

			(NamedButton.MainMenu, 2),
			(NamedButton.Undisable1, 10),
			(NamedButton.Undisable2, 11),
			(NamedButton.VoiceMenu, 9),

			(NamedButton.VoiceMenuControl, 4),
			(NamedButton.VoiceMenuShift, 5),
			(NamedButton.VoiceMenuFindAuto, 6),

			(NamedButton.Control, 12),
			(NamedButton.Shift, 13),
			(NamedButton.Alt, 14),

			(NamedButton.Control, 4),
			(NamedButton.Shift, 5),
			(NamedButton.Alt, 6),
			
			(NamedButton.DPadUp, 15),
			(NamedButton.DPadRight, 16),
			(NamedButton.DPadDown, 17),
			(NamedButton.DPadLeft, 18),
		},
		new (NamedButton, int, float, float)[] {
			// (NamedButton.DPadUp, 9, -1, .3f),
			// (NamedButton.DPadRight, 9, -.42f, .3f),
			// (NamedButton.DPadDown, 9, .14f, .3f),
			// (NamedButton.DPadLeft, 9, .71f, .3f),
			// (NamedButton.DPadUp, 9, 1, .2f),
		},
		(0,1), (5,2), true, true
	);
}
