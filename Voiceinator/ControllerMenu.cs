using System;
using OpenTK.Mathematics;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Display;
using SlopperEngine.UI.Text;

namespace Voiceinator;

public class ControllerMenu : UIElement
{
    static readonly Color4<Rgba> backgrDisabled = new(0,0,0,0.3f);
    static readonly Color4<Rgba> backgrEnabled = new(0,0.7f,0,1f);
    static readonly Color4<Rgba> foregrDisabled = new (1,1,1,0.3f);
    static readonly Color4<Rgba> foregrEnabled = new (1,1,1,1);

    readonly UIElement _holder;
    readonly (string, Action<ControllerListener>)[] _options;
    readonly TextBox[] _optionDisplays;
    readonly ControllerListener _owner;
    readonly UIElement _cursor;

    float _triggerLastFrame = -1;
    bool _middleHeld;
    Action<ControllerListener>? _middleInstantAction;

    public ControllerMenu(ControllerListener owner, (string, Action<ControllerListener>)[] options, Box2 shape, Action<ControllerListener>? middleInstantAction = null) : base(shape)
    {
        _options = options;
        _owner = owner;
        _optionDisplays = new TextBox[options.Length];
        _middleInstantAction = middleInstantAction;
        UIChildren.Add(_holder = new());
        UIChildren.Add(_cursor = new ControllerCursor());

        for(int i = 0; i<options.Length; i++)
        {
            var butt = new TextBox(options[i].Item1)
            {
                BackgroundColor = backgrDisabled,
                TextColor = foregrDisabled,
                Horizontal = Alignment.Middle,
                Vertical = Alignment.Middle,
                Scale = 1,
                LocalShape = default
            };
            TextShadow shadow = new(butt);
            _holder.UIChildren.Add(shadow);
            _holder.UIChildren.Add(butt);
            _optionDisplays[i] = butt;
            if(i != 0)
            {
                float radian = i / (float)(options.Length-1);
                radian *= float.Tau;
                butt.LocalShape.Center = (Vector2.One + new Vector2(float.Sin(radian), float.Cos(radian))) * .5f;
            }
            else butt.LocalShape.Center = Vector2.One * .5f;
            shadow.LocalShape.Center = butt.LocalShape.Center;
        }
    }

    public void Update(Vector2 stick, float trigger)
    {
        var UIPos = (Vector2.One + stick) * .5f;
        _cursor.LocalShape.Center = UIPos;

        int indexOfClosest = 0;
        float distOfClosest = 10000;
        for(int i = 0; i<_optionDisplays.Length; i++)
        {
            _optionDisplays[i].BackgroundColor = backgrDisabled;
            _optionDisplays[i].TextColor = foregrDisabled;
            float dist = Vector2.Distance(UIPos, _optionDisplays[i].LocalShape.Center);
            if(dist < distOfClosest)
            {
                indexOfClosest = i;
                distOfClosest = dist;
            }
        }
        _optionDisplays[indexOfClosest].BackgroundColor = trigger > 0 ? foregrEnabled : backgrEnabled;
        _optionDisplays[indexOfClosest].TextColor = trigger > 0 ? backgrEnabled : foregrEnabled;

        if(_triggerLastFrame < 0 && trigger >= 0 && _middleInstantAction != null)
        {
            _middleInstantAction.Invoke(_owner);
            _middleHeld = true;
        }
        if(_triggerLastFrame > 0 && trigger <= 0)
        {
            if(_middleHeld)
            {
                _middleHeld = false;
                _options[0].Item2?.Invoke(_owner);
            }
            else _options[indexOfClosest].Item2?.Invoke(_owner);
        }
        _triggerLastFrame = trigger;
    }

    class TextShadow : UIElement
    {
        UIElement shadower;
        public TextShadow(UIElement shadower)
        {
            this.shadower = shadower;
            UIChildren.Add(new ColorRectangle(new(0,0,1,1), new(0,0,0,0.7f)));
        }

        protected override UIElementSize GetSizeConstraints()
        {
            var size = shadower.LastGlobalShape.Size / LastRenderer!.GetPixelScale();
            return new(Alignment.Middle, Alignment.Middle, (int)size.X+4, (int)size.Y+4, (int)size.X+4, (int)size.Y+4);
        }
    }

    class ControllerCursor : UIElement
    {
        public ControllerCursor()
        {
            UIChildren.Add(new ColorRectangle(new(.2f,.2f,.8f,.8f), new(0,0,0,0.8f)));
            UIChildren.Add(new ColorRectangle(new(.4f,0,.6f,1), new(1,1,1,0.8f)));
            UIChildren.Add(new ColorRectangle(new(0,.4f,1,.6f), new(1,1,1,0.8f)));
        }

        protected override UIElementSize GetSizeConstraints()
        {
            return new(Alignment.Middle, Alignment.Middle, 16, 16, 16, 16);
        }
    }
}