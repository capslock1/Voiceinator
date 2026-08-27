using System;
using OpenTK.Mathematics;

namespace Voiceinator;

public readonly record struct ControllerLayout(
	ReadOnlyMemory<(NamedButton, int)> ButtonMap, 
	ReadOnlyMemory<(NamedButton, int)> AxisToButtonMap,
	Vector2i MainStick,
	Vector2i AuxStick,
	bool SwapMouseStick)
{
	public static readonly ControllerLayout Default = new(
		new (NamedButton, int)[] {
			(NamedButton.ClickLeft, 2),
			(NamedButton.ClickMiddle, 0),
			(NamedButton.ClickRight, 1),

			(NamedButton.DPadDown, 12),
			(NamedButton.DPadUp, 10),
			(NamedButton.DPadRight, 11),
			(NamedButton.DPadLeft, 13),

			(NamedButton.MainMenu, 6),
			(NamedButton.Undisable, 7),
			(NamedButton.VoiceMenu, 4),
			(NamedButton.VoiceMenuFindAuto, 0),

			(NamedButton.Control, 3),
		},
		new (NamedButton, int)[] {
			(NamedButton.Shift, 4),
			(NamedButton.Alt, 5),

			(NamedButton.MenuConfirmLeft, 4),
			(NamedButton.MenuConfirmRight, 5),
		},
		(0,1), (2,3), false
	);
}
