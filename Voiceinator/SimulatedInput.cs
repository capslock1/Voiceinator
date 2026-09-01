using System;
using System.Runtime.InteropServices;
using System.Threading;

namespace Voiceinator;

/// <summary>
/// mostly stolen from PInvoke.net
/// </summary>
public static class SimulatedInput
{
	public static void SendString(string s)
	{
		if(s.Length <= 0) return;

        INPUT[] Inputs = new INPUT[s.Length*2];
		int inputIndex = 0;
		foreach(char c in s)
		{
			INPUT Input = new INPUT();
			Input.type = 1; // 1 = Keyboard Input
			Input.U.ki.wScan = (short)c;
			Input.U.ki.dwFlags = KEYEVENTF.UNICODE;
			Inputs[inputIndex] = Input;

			Input.U.ki.dwFlags |= KEYEVENTF.KEYUP;
			Inputs[inputIndex + 1] = Input;

			inputIndex += 2;
		}
        SendInput((uint)Inputs.Length, Inputs, INPUT.Size);
	}

    public static void SendSpecial(Keycodes keycode, bool waitBetween = false)
    {
		if (waitBetween)
		{
			StartKeystroke (keycode);
			Thread.Sleep(33);
			ReleaseKeystroke (keycode);
			return;
		}
        INPUT[] inputs = [KeycodeInput(keycode, false), KeycodeInput(keycode, true)];
		SendInput(2, inputs, INPUT.Size);
    }

    public static void StartKeystroke(Keycodes code)
    {
        INPUT[] puts = [KeycodeInput(code, false)];
		SendInput(1, puts, INPUT.Size);
    }

    public static void ReleaseKeystroke(Keycodes code)
    {
        INPUT[] puts = [KeycodeInput(code, true)];
		SendInput(1, puts, INPUT.Size);
    }

	public static string KeycodeToString(Keycodes letter)
	{
		return letter switch
		{
			Keycodes.Backspace => "backsp",
			Keycodes.Enter => "enter",
			Keycodes.Delete => "delete",
			Keycodes.Escape => "esc",

			Keycodes.UpArrow => "up",
			Keycodes.DownArrow => "down",
			Keycodes.LeftArrow => "left",
			Keycodes.RightArrow => "right",

			Keycodes.Shift => "shift",
			Keycodes.Control => "control",
			Keycodes.Alt => "alt",
			Keycodes.Windows => "super",
			_ => "unknown",
		};
	}

	static INPUT KeycodeInput(Keycodes code, bool up)
	{
		INPUT res = default;
		res.type = 1; // keyboa
		res.U.ki.wVk = (short)code;
		if(up) res.U.ki.dwFlags = KEYEVENTF.KEYUP;
		return res;
	}

    public static void MoveMouse(int dx, int dy)
    {
        INPUT[] inputs = new INPUT[1];
        ref var input = ref inputs[0];
        input.type = 0; // 0 = mouse input
        input.U.mi.dx = dx;
        input.U.mi.dy = dy;
        input.U.mi.dwFlags = MOUSEEVENTF.MOVE;
        SendInput(1, inputs, INPUT.Size);
    }

    public static void Click(MouseButton mouseButton)
    {
        INPUT[] inputs = new INPUT[1];
        ref var input = ref inputs[0];
        input.type = 0; // 0 = mouse input
        switch(mouseButton)
        {
            case MouseButton.Left:
            input.U.mi.dwFlags = MOUSEEVENTF.LEFTDOWN;
            break;
            case MouseButton.Middle:
            input.U.mi.dwFlags = MOUSEEVENTF.MIDDLEDOWN;
            break;
            case MouseButton.Right:
            input.U.mi.dwFlags = MOUSEEVENTF.RIGHTDOWN;
            break;
            case MouseButton.Extra1:
            input.U.mi.dwFlags = MOUSEEVENTF.XDOWN;
            input.U.mi.mouseData = MouseEventDataXButtons.XBUTTON1;
            break;
            case MouseButton.Extra2:
            input.U.mi.dwFlags = MOUSEEVENTF.XDOWN;
            input.U.mi.mouseData = MouseEventDataXButtons.XBUTTON2;
            break;
        }
        SendInput(1, inputs, INPUT.Size);
    }
    
    public static void Unclick(MouseButton mouseButton)
    {
        INPUT[] inputs = new INPUT[1];
        ref var input = ref inputs[0];
        input.type = 0; // 0 = mouse input
        switch(mouseButton)
        {
            case MouseButton.Left:
            input.U.mi.dwFlags = MOUSEEVENTF.LEFTUP;
            break;
            case MouseButton.Middle:
            input.U.mi.dwFlags = MOUSEEVENTF.MIDDLEUP;
            break;
            case MouseButton.Right:
            input.U.mi.dwFlags = MOUSEEVENTF.RIGHTUP;
            break;
            case MouseButton.Extra1:
            input.U.mi.dwFlags = MOUSEEVENTF.XUP;
            input.U.mi.mouseData = MouseEventDataXButtons.XBUTTON1;
            break;
            case MouseButton.Extra2:
            input.U.mi.dwFlags = MOUSEEVENTF.XUP;
            input.U.mi.mouseData = MouseEventDataXButtons.XBUTTON2;
            break;
        }
        SendInput(1, inputs, INPUT.Size);
    }

    public static void Scroll(int horizontal, int vertical)
    {
        INPUT[] inputs = new INPUT[2];
        inputs[0].type = 0; // 0 = mouse input
        inputs[0].U.mi.dwFlags = MOUSEEVENTF.HWHEEL;
        inputs[0].U.mi.mouseData = (MouseEventDataXButtons)horizontal;
        inputs[1].type = 0; // 0 = mouse input
        inputs[1].U.mi.dwFlags = MOUSEEVENTF.WHEEL;
        inputs[1].U.mi.mouseData = (MouseEventDataXButtons)vertical;
        SendInput(2, inputs, INPUT.Size);
    }

    /// <summary>
    /// Declaration of external SendInput method
    /// </summary>
    [DllImport("user32.dll")]
    static extern uint SendInput(
        uint nInputs,
        [MarshalAs(UnmanagedType.LPArray), In] INPUT[] pInputs,
        int cbSize);


    // Declare the INPUT struct
    [StructLayout(LayoutKind.Sequential)]
    struct INPUT
    {
        public uint type;
        public InputUnion U;
        public static int Size
        {
            get { return Marshal.SizeOf(typeof(INPUT)); }
        }
    }

    // Declare the InputUnion struct
    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion
    {
        [FieldOffset(0)]
        internal MOUSEINPUT mi;
        [FieldOffset(0)]
        internal KEYBDINPUT ki;
        [FieldOffset(0)]
        internal HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT
    {
        internal int dx;
        internal int dy;
        internal MouseEventDataXButtons mouseData;
        internal MOUSEEVENTF dwFlags;
        internal uint time;
        internal UIntPtr dwExtraInfo;
    }

    [Flags]
    enum MouseEventDataXButtons : uint
    {
        Nothing = 0x00000000,
        XBUTTON1 = 0x00000001,
        XBUTTON2 = 0x00000002
    }

    [Flags]
    enum MOUSEEVENTF : uint
    {
        ABSOLUTE = 0x8000,
        HWHEEL = 0x01000,
        MOVE = 0x0001,
        MOVE_NOCOALESCE = 0x2000,
        LEFTDOWN = 0x0002,
        LEFTUP = 0x0004,
        RIGHTDOWN = 0x0008,
        RIGHTUP = 0x0010,
        MIDDLEDOWN = 0x0020,
        MIDDLEUP = 0x0040,
        VIRTUALDESK = 0x4000,
        WHEEL = 0x0800,
        XDOWN = 0x0080,
        XUP = 0x0100
    }

    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT
    {
        internal short wVk; // enum removed cuz too big
        internal short wScan; // enum removed cuz too big
        internal KEYEVENTF dwFlags;
        internal int time;
        internal UIntPtr dwExtraInfo;
    }

    [Flags]
    enum KEYEVENTF : uint
    {
        EXTENDEDKEY = 0x0001,
        KEYUP = 0x0002,
        SCANCODE = 0x0008,
        UNICODE = 0x0004
    }

    /// <summary>
    /// Define HARDWAREINPUT struct
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    struct HARDWAREINPUT
    {
        internal int uMsg;
        internal short wParamL;
        internal short wParamH;
    }

    public enum Keycodes : short
    {
        // https://learn.microsoft.com/en-us/windows/win32/inputdev/virtual-key-codes
        Backspace = 0x08,
        Tab = 0x09,
        // gap
        Enter = 0x0D,
        // gap
        Shift = 0x10,
        Control = 0x11,
        Alt = 0x12,
        // gap
        CapsLock = 0x14,
        // gap
        Escape = 0x1B,
        // gap
        LeftArrow = 0x25,
        UpArrow = 0x26,
        RightArrow = 0x27,
        DownArrow = 0x28,
        // gap
        Insert = 0x2D,
        Delete = 0x2E,
        // gap
        A = 0x41,
        // gap
        Windows = 0x5B,
    }
}
