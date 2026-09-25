using System;

namespace Voiceinator.InputHandling;


public readonly record struct ControllerLayout(
	string Name,
	string GUID,
	string? DisambiguateName,
	ReadOnlyMemory<(NamedButton Button, int IndexOnController)> ButtonMap, 
	ReadOnlyMemory<(NamedButton Button, int IndexOnController, float Neutral, float Range)> AxisToButtonMap,
	ReadOnlyMemory<ControllerLayout.StickAxis> AxisMap
	)
{
	public readonly record struct StickAxis(NamedStick Stick, bool IsVertical, int Index, bool Flip, float DeadZone){} 
	public readonly record struct Full(ReadOnlyMemory<ControllerLayout> Controllers, bool MainStickIsLeft, bool MainIsThrottle, bool AuxIsThrottle){}
}
