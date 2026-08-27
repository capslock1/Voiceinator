using System;

namespace Voiceinator;

[Flags]
public enum NamedStick
{
	Main = 0b1,
	Menu = 0b10,
	MouseMove = Main,
	MouseScroll = 0,
	MenuMain = Main|Menu,
	MenuAux = Menu,
}
