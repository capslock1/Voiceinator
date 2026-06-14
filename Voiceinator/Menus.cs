using System;
using OpenTK.Mathematics;

namespace Voiceinator;

public static class Menus
{
    public static readonly Box2 MainMenuShape = new(0.3f,0.3f,0.7f,0.7f);
    public static readonly Box2 MainPlusAuxShape = new(.1f,.1f,.5f,.5f);
    public static readonly Box2 AuxMenuShape = new(.5f,.5f,.9f,.9f);

    public static ControllerMenu MainMenu(ControllerListener listener)
    {
        return new(listener, [
                ("Close", a => a.ClearMenus()),
                ("Keyboard", a => {SetKeyboard(false, a);}),
                (":D", a => {})
            ], MainMenuShape);
    }

    public static void SetKeyboard(bool uppercase, ControllerListener listener)
    {
        (string, Action<ControllerListener>)[] butts = new (string, Action<ControllerListener>)[27];
        butts[0] = ("Close", a => a.ClearMenus());
        int start = uppercase ? 'A' : 'a';
        for(int i = start; i<start+26; i++)
        {
            string val = new string((char)i, 1);
            butts[i-start+1] = (val, _ => {SimulatedInput.SendString(val);});
        }
        
        listener.SetMenu(new(listener, butts, MainPlusAuxShape), new(listener, [
            ("Close", a => a.ClearMenus()),
            (uppercase ? "lowercase" : "UPPERCASE", a => {SetKeyboard(!uppercase, a);}),
            ("space", a => SimulatedInput.SendString(" ")),
            (".", _ => SimulatedInput.SendString(".")),
            (",", _ => SimulatedInput.SendString(",")),
            ("backsp", _ => SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Backspace)),
            ("enter", _ => SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Enter)),
        ], AuxMenuShape));
    }
}