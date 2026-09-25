using System;
using Voiceinator.InputHandling;

namespace Voiceinator;

public record struct MenuItem(string Name, Action<ControllerListener> OnSelect, Action<ControllerListener>? OnStartSelect = null)
{
	
}
