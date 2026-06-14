
using System.Linq;
using OpenTK.Mathematics;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Display;

namespace Voiceinator;

public class ControllerListener : UIElement
{
    public static float Deadzone = 0.1f;
    public static float MoveSensitivity = 50;
    public static float ScrollSensitivity = 50;
    public static float ScrollDirectionDeadzone = 0.4f;

    ColorRectangle slider1;
    ColorRectangle slider2;
    Vector2 floatMousePos;
    Vector2 floatScrollPos;
    public ControllerListener()
    {
        UIChildren.Add(slider1 = new(new(0,0,.1f,.1f),new(1,1,0,0.2f)));
        UIChildren.Add(slider2 = new(new(0,0,.1f,.1f),new(1,0,1,0.2f)));
    }

    [OnInputUpdate]
    void Input(InputUpdateArgs args)
    {
        var joy = args.GamepadState.FirstOrDefault(a => a != null);

        if(joy == null) return;
        if(joy.AxisCount < 4) return;

        Vector2 axis1 = new(joy.GetAxis(0), -joy.GetAxis(1));
        Vector2 axis2 = new(joy.GetAxis(2), -joy.GetAxis(3));

        slider1.LocalShape.Center = .5f * (axis1 + Vector2.One);
        slider2.LocalShape.Center = .5f * (axis2 + Vector2.One);

        float moveMag = axis1.Length;
        if(moveMag > 1)
        {
            axis1.Normalize();
            moveMag = 1;
        }
        if(moveMag > Deadzone)
        {
            axis1 *= moveMag;
            axis1 *= MoveSensitivity;
            floatMousePos += axis1;
            Vector2i intMousePos = (Vector2i)floatMousePos;
            if(intMousePos != default)
            {
                floatMousePos -= intMousePos;
                SimulatedInput.MoveMouse(intMousePos.X, -intMousePos.Y);
            }
        }

        moveMag = axis2.Length;
        if(moveMag > 1)
        {
            axis2.Normalize();
            moveMag = 1;
        }
        if(moveMag > Deadzone)
        {
            float absX = float.Abs(axis2.X);
            float absY = float.Abs(axis2.Y);
            if(absX < absY * ScrollDirectionDeadzone) axis2.X = 0;
            if(absY < absX * ScrollDirectionDeadzone) axis2.Y = 0;
            axis2 *= moveMag;
            axis2 *= ScrollSensitivity;
            floatScrollPos += axis2;
            Vector2i intScrollPos = (Vector2i)floatScrollPos;
            if(intScrollPos != default)
            {
                floatScrollPos -= intScrollPos;
                SimulatedInput.Scroll(intScrollPos.X, intScrollPos.Y);
            }
        }

        if(joy.IsButtonPressed((int)ButtonMap.Left))
            SimulatedInput.Click(MouseButton.Left);
        if(joy.IsButtonReleased((int)ButtonMap.Left))
            SimulatedInput.Unclick(MouseButton.Left);
            
        if(joy.IsButtonPressed((int)ButtonMap.Bottom))
            SimulatedInput.Click(MouseButton.Middle);
        if(joy.IsButtonReleased((int)ButtonMap.Bottom))
            SimulatedInput.Unclick(MouseButton.Middle);
            
        if(joy.IsButtonPressed((int)ButtonMap.Right))
            SimulatedInput.Click(MouseButton.Right);
        if(joy.IsButtonReleased((int)ButtonMap.Right))
            SimulatedInput.Unclick(MouseButton.Right);
    }

    protected override UIElementSize GetSizeConstraints()
    {
        return new(Alignment.Middle, Alignment.Middle, 100, 100, 100, 100);
    }
}