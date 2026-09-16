using System;

namespace Voiceinator;

public readonly record struct ControllerLayout(
	ReadOnlyMemory<(int ID, NamedButton Button, int IndexOnController)> ButtonMap, 
	ReadOnlyMemory<(int ID, NamedButton Button, int IndexOnController, float Neutral, float Range)> AxisToButtonMap,
	ControllerLayout.StickAxis MainHorizontal,
	ControllerLayout.StickAxis MainVertical,
	ControllerLayout.StickAxis AuxHorizontal,
	ControllerLayout.StickAxis AuxVertical,
	bool MainIsLeft = false
	)
{
	public readonly record struct StickAxis(int ID, int Index, bool Flip){} // Dead zone? Scroll dead zone?
}
