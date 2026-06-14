using System;
using System.Runtime.InteropServices;

namespace Voiceinator;

/// <summary>
/// all stolen from PInvoke.net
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
    internal static extern uint SendInput(
        uint nInputs,
        [MarshalAs(UnmanagedType.LPArray), In] INPUT[] pInputs,
        int cbSize);


    // Declare the INPUT struct
    [StructLayout(LayoutKind.Sequential)]
    public struct INPUT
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
    public struct InputUnion
    {
        [FieldOffset(0)]
        internal MOUSEINPUT mi;
        [FieldOffset(0)]
        internal KEYBDINPUT ki;
        [FieldOffset(0)]
        internal HARDWAREINPUT hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct MOUSEINPUT
    {
        internal int dx;
        internal int dy;
        internal MouseEventDataXButtons mouseData;
        internal MOUSEEVENTF dwFlags;
        internal uint time;
        internal UIntPtr dwExtraInfo;
    }

    [Flags]
    public enum MouseEventDataXButtons : uint
    {
        Nothing = 0x00000000,
        XBUTTON1 = 0x00000001,
        XBUTTON2 = 0x00000002
    }

    [Flags]
    public enum MOUSEEVENTF : uint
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
    public struct KEYBDINPUT
    {
        internal short wVk; // enum removed cuz too big
        internal short wScan; // enum removed cuz too big
        internal KEYEVENTF dwFlags;
        internal int time;
        internal UIntPtr dwExtraInfo;
    }

    [Flags]
    public enum KEYEVENTF : uint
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
    public struct HARDWAREINPUT
    {
        internal int uMsg;
        internal short wParamL;
        internal short wParamH;
    }
}
