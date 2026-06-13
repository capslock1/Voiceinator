
using OpenTK.Mathematics;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Display;

namespace Voiceinator;

public class ControllerListener : UIElement
{
    public static readonly string[] ManualButtonMap =
    {
        "Bottom",
        "Right",
        "Left",
        "Top",
        "BumpL",
        "BumpR",
        "Share",
        "Options",
        "StickL",
        "StickR",
        "DpadU",
        "DpadR",
        "DpadD",
        "DpadL",
    };

    ColorRectangle slider1;
    ColorRectangle slider2;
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

            slider1.LocalShape.Center = .5f * (new Vector2(joy.GetAxis(0), -joy.GetAxis(1)) + Vector2.One);
            slider2.LocalShape.Center = .5f * (new Vector2(joy.GetAxis(2), -joy.GetAxis(3)) + Vector2.One);

            for(int i = 0; i<joy.ButtonCount; i++)
            {
                if(joy.IsButtonPressed(i))
                System.Console.WriteLine(ManualButtonMap[i]);
            }

            break;
        }
    }

    protected override UIElementSize GetSizeConstraints()
    {
        return new(Alignment.Middle, Alignment.Middle, 100, 100, 100, 100);
    }
}