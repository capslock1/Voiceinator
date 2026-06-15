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
                ("Keyboard", a => SetKeyboard(false, false, SelectedKeys.Alphabet, a)),
                ("Keystroke", a => SetKeystroke(false, false, false, false, false, 's', a)),
                ("Quick Keystrokes", a => SetQuickKeystrokes(a)),
            ], MainMenuShape);
    }

    public static void SetKeyboard(bool uppercase, bool keyboardHalf, SelectedKeys keys, ControllerListener listener)
    {        
        listener.SetMenu(

        new(listener, keys switch {
            SelectedKeys.Numbers => NumbersKeyboard(),
            SelectedKeys.Punctuation => PunctuationKeyboard(),
            _ => AlphabetKeyboard(uppercase, keyboardHalf),
        }, MainPlusAuxShape), 

        new(listener, [
            ("Swap chars", a => SetKeyboard(uppercase, !keyboardHalf, keys, a)),
            (uppercase ? "lowercase" : "UPPERCASE", a => SetKeyboard(!uppercase, keyboardHalf, keys, a)),
            ("Chars", a => SetKeyboard(uppercase, keyboardHalf, SelectedKeys.Alphabet, a)),
            ("Nums", a => SetKeyboard(uppercase, keyboardHalf, SelectedKeys.Numbers, a)),
            ("Punct", a => SetKeyboard(uppercase, keyboardHalf, SelectedKeys.Punctuation, a)),
            ("space", a => SimulatedInput.SendString(" ")),
            ("backsp", _ => SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Backspace)),
            ("delete", _ => SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Delete)),
            ("enter", _ => SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Enter)),
        ], AuxMenuShape));

        (string, Action<ControllerListener>)[] NumbersKeyboard()
        {
            (string, Action<ControllerListener>)[] butts = new (string, Action<ControllerListener>)[14];
            butts[0] = ("Close", a => a.ClearMenus());
            for(int i = 0; i<13; i++)
            {
                char c1 = "`1234567890-="[i];
                char c2 = "~!@#$%^&*()_+"[i];
                char main = uppercase ^ keyboardHalf ? c2 : c1;
                butts[i+1] = ($"{main}-{c1}{c2}", _ => {SimulatedInput.SendString($"{main}");});
            }
            return butts;
        }

        (string, Action<ControllerListener>)[] PunctuationKeyboard()
        {
            (string, Action<ControllerListener>)[] butts = new (string, Action<ControllerListener>)[9];
            butts[0] = ("Close", a => a.ClearMenus());
            for(int i = 0; i<8; i++)
            {
                char c1 = "[]\\;',./"[i];
                char c2 = "{}|:\"<>?"[i];
                char main = uppercase ^ keyboardHalf ? c2 : c1;
                butts[i+1] = ($"{main}-{c1}{c2}", _ => {SimulatedInput.SendString($"{main}");});
            }
            return butts;
        }
    }

    public static void SetKeystroke(bool keyboardHalf, bool controlHeld, bool altHeld, bool shiftHeld, bool superHeld, char letter, ControllerListener listener)
    {
        listener.SetMenu(
            new(listener, AlphabetKeyboard(false, keyboardHalf), MainPlusAuxShape),
            new(listener, [
                ("Send keystroke", _ => SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.A)),
                ("Swap chars", a => SetKeystroke(!keyboardHalf, controlHeld, altHeld, shiftHeld, superHeld, letter, listener))
            ], AuxMenuShape,
            a => SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.A + (short)(char.ToLower(letter) - 'a')))
        );
    }
	
	public static void SetQuickKeystrokes(ControllerListener listener)
	{
		listener.ClearMenus();
		listener.SetMenu(new(listener, [
			("Close", _ => _.ClearMenus()),
			("ctrl+s", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+18);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			("ctrl+a", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			("ctrl+x", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+23);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			("ctrl+c", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+2);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			("ctrl+v", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+21);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			("Screenie", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Windows);
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Shift);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+18);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Shift);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Windows);
				_.ClearMenus();
			})
		], MainMenuShape));
	}

    static (string, Action<ControllerListener>)[] AlphabetKeyboard(bool uppercase, bool keyboardHalf)
    {
        (string, Action<ControllerListener>)[] butts = new (string, Action<ControllerListener>)[14];
        butts[0] = ("Close", a => a.ClearMenus());
        int start = uppercase ? 'A' : 'a';
        for(int i = start; i<start+26; i+=2)
        {
            char c1 = (char)i;
            char c2 = (char)(i+1);
            char main = keyboardHalf ? c2 : c1;
            butts[(i-start)/2+1] = ($"{main}-{c1}{c2}", _ => {SimulatedInput.SendString($"{main}");});
        }
        return butts;
    }


    public enum SelectedKeys
    {
        Alphabet = 0,
        Numbers = 1,
        Punctuation = 2,
    }
}
