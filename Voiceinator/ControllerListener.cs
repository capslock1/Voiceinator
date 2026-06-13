
using OpenTK.Mathematics;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Display;

namespace Voiceinator;

public class ControllerListener : UIElement
{
    public static float Deadzone = 0.1f;
    public static float Sensitivity = 50;

    ColorRectangle slider1;
    ColorRectangle slider2;
    Vector2 floatMousePos;
    public ControllerListener()
    {
        UIChildren.Add(slider1 = new(new(0,0,.1f,.1f),new(1,1,0,0.2f)));
        UIChildren.Add(slider2 = new(new(0,0,.1f,.1f),new(1,0,1,0.2f)));
    }

    [OnInputUpdate]
    void Input(InputUpdateArgs args)
    {
        foreach(var joy in args.GamepadState)
        {
            if(joy == null) continue;
            if(joy.AxisCount < 4) continue;

            Vector2 axis1 = new(joy.GetAxis(0), -joy.GetAxis(1));

            slider1.LocalShape.Center = .5f * (axis1 + Vector2.One);
            slider2.LocalShape.Center = .5f * (new Vector2(joy.GetAxis(2), -joy.GetAxis(3)) + Vector2.One);

            float moveMag = axis1.Length;
            if(moveMag > 1)
            {
                axis1.Normalize();
                moveMag = 1;
            }
            if(moveMag > Deadzone)
            {
                axis1 *= moveMag;
                axis1 *= Sensitivity;
                floatMousePos += axis1;
                Vector2i intMousePos = (Vector2i)floatMousePos;
                if(intMousePos != default)
                {
                    floatMousePos -= intMousePos;
                    SimulatedInput.MoveMouse(intMousePos.X, -intMousePos.Y);
                }
            }

            for(int i = 0; i<joy.ButtonCount; i++)
            {
                if(joy.IsButtonPressed(i))
                System.Console.WriteLine((ButtonMap)i);
            }

            break;
        }
    }

    protected override UIElementSize GetSizeConstraints()
    {
        return new(Alignment.Middle, Alignment.Middle, 100, 100, 100, 100);
    }
}