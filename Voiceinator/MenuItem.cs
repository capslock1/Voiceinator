using System;
using Voiceinator.InputHandling;

namespace Voiceinator;

public record struct MenuItem(string Name, Action<MenuHandler> OnSelect, Action<MenuHandler>? OnStartSelect = null)
{
	
}
