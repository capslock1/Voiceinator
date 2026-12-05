using System;
using OpenTK.Mathematics;
using SlopperEngine.UI.Base;
using Voiceinator.InputHandling;

namespace Voiceinator;

public static class Menus
{
    public static readonly Box2 MainMenuShape = new(0.3f,0.3f,0.7f,0.7f);
    public static readonly Box2 MainPlusAuxShape = new(.1f,.1f,.5f,.5f);
    public static readonly Box2 AuxMenuShape = new(.5f,.5f,.9f,.9f);
    public static readonly Box2 MainMenuShapeLow = new(0.05f,0.05f,0.45f,0.45f);
    public static readonly Box2 AuxMenuShapeLow = new(.55f,.05f,.95f,.45f);
	
    public static readonly Color4<Rgba> BackgrDisabled = new(0,0,0,0.5f);
    public static readonly Color4<Rgba> BackgrEnabled = new(0,0.7f,0,1f);
    public static readonly Color4<Rgba> ForegrDisabled = new (1,1,1,1f);
    public static readonly Color4<Rgba> ForegrEnabled = new (1,1,1,1);

    public static ControllerMenu MainMenu(MenuHandler listener)
    {
        return new(listener, [
                new("Close", a => a.ClearMenus()),
                new("Keyboard", a => SetKeyboard(false, false, SelectedKeys.Alphabet, a)),
                new("Keystroke", a => SetKeystroke(false, false, false, false, false, SimulatedInput.Keycodes.Backspace, a)),
                new("Quick Keystrokes", a => SetQuickKeystrokes(a)),
				new("Wordle", a => a.UIChildren.Add(new WordleSolver(a))),
				new("Disable program", a => {
					a.SetFallbackInputState(new DoNothing());
					a.ClearMenus();
				}),
				new(listener.FallbackInputState is null ? "wasd" : "normal", a => {
					a.SetFallbackInputState(listener.FallbackInputState is null ? new WASDController() : null);
					listener.SetMenu(MainMenu(listener));
				})
            ], MainMenuShape);
    }

    public static void SetKeyboard(bool uppercase, bool keyboardHalf, SelectedKeys keys, MenuHandler listener)
    {        
        listener.SetMenu(

        new(listener, keys switch {
            SelectedKeys.Numbers => NumbersKeyboard(),
            SelectedKeys.Punctuation => PunctuationKeyboard(),
            _ => AlphabetKeyboard(uppercase, keyboardHalf),
        }, MainPlusAuxShape), 

        new(listener, [
            new("Swap chars", a => SetKeyboard(uppercase, !keyboardHalf, keys, a)),
            new("enter", _ => SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Enter)),
            new(uppercase ? "lowercase" : "UPPERCASE", a => SetKeyboard(!uppercase, keyboardHalf, keys, a)),
            new("Chars", a => SetKeyboard(uppercase, keyboardHalf, SelectedKeys.Alphabet, a)),
            new("Nums", a => SetKeyboard(uppercase, keyboardHalf, SelectedKeys.Numbers, a)),
            new("Punct", a => SetKeyboard(uppercase, keyboardHalf, SelectedKeys.Punctuation, a)),
            new("space", a => SimulatedInput.SendString(" ")),
            new("backsp", _ => SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Backspace)),
            new("delete", _ => SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Delete)),
        ], AuxMenuShape));

        MenuItem[] NumbersKeyboard()
        {
            MenuItem[] butts = new MenuItem[14];
            butts[0] = new("Close", a => a.ClearMenus());
            for(int i = 0; i<13; i++)
            {
                char c1 = "`1234567890-="[i];
                char c2 = "~!@#$%^&*()_+"[i];
                char main = uppercase ^ keyboardHalf ? c2 : c1;
                butts[i+1] = new($"{main}-{c1}{c2}", _ => {SimulatedInput.SendString($"{main}");});
            }
            return butts;
        }

        MenuItem[] PunctuationKeyboard()
        {
            var butts = new MenuItem[9];
            butts[0] = new("Close", a => a.ClearMenus());
            for(int i = 0; i<8; i++)
            {
                char c1 = "[]\\;',./"[i];
                char c2 = "{}|:\"<>?"[i];
                char main = uppercase ^ keyboardHalf ? c2 : c1;
                butts[i+1] = new($"{main}-{c1}{c2}", _ => {SimulatedInput.SendString($"{main}");});
            }
            return butts;
        }
    }

    public static void SetKeystroke(bool keyboardHalf, bool controlHeld, bool altHeld, bool shiftHeld, bool superHeld, SimulatedInput.Keycodes letter, MenuHandler listener)
    {
		uint charIndex = (uint)(letter - SimulatedInput.Keycodes.A);
		string chara;
		if(charIndex < 26) chara = $"{(char)('a' + (short)charIndex)}";
		else chara = SimulatedInput.KeycodeToString(letter);
		string name = "Send keystroke: ";
		if(controlHeld) name += "ctrl + ";
		if(altHeld) name += "alt + ";
		if(shiftHeld) name += "shift + ";
		if(superHeld) name += "super + ";
		name += chara;
        listener.SetMenu(
            new(listener, AlphabetKeyboard(false, keyboardHalf, c => 
				SetKeystroke(keyboardHalf, controlHeld, altHeld, shiftHeld, superHeld, SimulatedInput.Keycodes.A + (short)(char.ToLower(c) - 'a'), listener)), MainPlusAuxShape),
            new(listener, [
                new(name, 
					_ => {
						SimulatedInput.ReleaseKeystroke(letter);
						if(superHeld)  SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Windows);
						if(shiftHeld)  SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Shift);
						if(altHeld)    SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Alt);
						if(controlHeld)SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
					}, 
					a => {
						if(controlHeld)SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
						if(altHeld)    SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Alt);
						if(shiftHeld)  SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Shift);
						if(superHeld)  SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Windows);
						SimulatedInput.StartKeystroke(letter);
					}),
                new("Swap chars", a => SetKeystroke(!keyboardHalf, controlHeld, altHeld, shiftHeld, superHeld, letter, listener)),
                new("ctrl", a => SetKeystroke(keyboardHalf, !controlHeld, altHeld, shiftHeld, superHeld, letter, listener)),
                new("alt", a => SetKeystroke(keyboardHalf, controlHeld, !altHeld, shiftHeld, superHeld, letter, listener)),
                new("shift", a => SetKeystroke(keyboardHalf, controlHeld, altHeld, !shiftHeld, superHeld, letter, listener)),
                new("super", a => SetKeystroke(keyboardHalf, controlHeld, altHeld, shiftHeld, !superHeld, letter, listener)),
                new("backsp", a => SetKeystroke(keyboardHalf, controlHeld, altHeld, shiftHeld, superHeld, SimulatedInput.Keycodes.Backspace, listener)),
                new("enter", a => SetKeystroke(keyboardHalf, controlHeld, altHeld, shiftHeld, superHeld, SimulatedInput.Keycodes.Enter, listener)),
                new("delete", a => SetKeystroke(keyboardHalf, controlHeld, altHeld, shiftHeld, superHeld, SimulatedInput.Keycodes.Delete, listener)),
                new("esc", a => SetKeystroke(keyboardHalf, controlHeld, altHeld, shiftHeld, superHeld, SimulatedInput.Keycodes.Escape, listener)),
                new("up", a => SetKeystroke(keyboardHalf, controlHeld, altHeld, shiftHeld, superHeld, SimulatedInput.Keycodes.UpArrow, listener)),
                new("down", a => SetKeystroke(keyboardHalf, controlHeld, altHeld, shiftHeld, superHeld, SimulatedInput.Keycodes.DownArrow, listener)),
                new("left", a => SetKeystroke(keyboardHalf, controlHeld, altHeld, shiftHeld, superHeld, SimulatedInput.Keycodes.LeftArrow, listener)),
                new("right", a => SetKeystroke(keyboardHalf, controlHeld, altHeld, shiftHeld, superHeld, SimulatedInput.Keycodes.RightArrow, listener)),
            ], AuxMenuShape)
        );
    }
	
	public static void SetQuickKeystrokes(MenuHandler listener)
	{
		listener.ClearMenus();
		listener.SetMenu(new(listener, [
			new("Close", _ => _.ClearMenus()),
			new("ctrl+s", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+18);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			new("ctrl+a", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			new("ctrl+x", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+23);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			new("ctrl+c", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+2);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			new("ctrl+v", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+21);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			new("ctrl+z", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+25);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			new("ctrl+sh+z", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Control);
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Shift);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+25);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Shift);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Control);
			}),
			new("enter",  _ => SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Enter)),
			new("tab",  _ => SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Tab)),
			new("shift tab",  _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Shift);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Tab);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Shift);
			}),
			new("Screenie", _ => {
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Windows);
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Shift);
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.A+18);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Shift);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Windows);
				_.ClearMenus();
			})
		], MainMenuShape));
	}

    public static MenuItem[] AlphabetKeyboard(bool uppercase, bool keyboardHalf, Action<char>? onSelectAction = null, MenuItem? middleButton = null)
    {
        var butts = new MenuItem[14];
        butts[0] = middleButton ?? new("Close", a => a.ClearMenus());
        int start = uppercase ? 'A' : 'a';
        for(int i = start; i<start+26; i+=2)
        {
            char c1 = (char)i;
            char c2 = (char)(i+1);
            char main = keyboardHalf ? c2 : c1;
            butts[(i-start)/2+1] = new($"{main}-{c1}{c2}", _ =>
			{
				if(onSelectAction == null) SimulatedInput.SendString($"{main}");
				else onSelectAction(main);
			});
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
