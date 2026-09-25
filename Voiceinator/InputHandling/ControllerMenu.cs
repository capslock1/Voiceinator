using OpenTK.Mathematics;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Display;
using SlopperEngine.UI.Text;

namespace Voiceinator.InputHandling;

public class ControllerMenu : UIElement
{

    readonly UIElement _holder;
    readonly MenuItem[] _options;
    readonly TextBox[] _optionDisplays;
    readonly ControllerListener _owner;
    readonly UIElement _cursor;

	int _indexForceHold = -1;

    public ControllerMenu(ControllerListener owner, MenuItem[] options, Box2 shape) : base(shape)
    {
        _options = options;
        _owner = owner;
        _optionDisplays = new TextBox[options.Length];
        UIChildren.Add(_holder = new());
        UIChildren.Add(_cursor = new ControllerCursor());

        for(int i = 0; i<options.Length; i++)
        {
            var butt = new TextBox(options[i].Name)
            {
                BackgroundColor = Menus.BackgrDisabled,
                TextColor = Menus.ForegrDisabled,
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
                float radian = (i-1) / (float)(options.Length-1);
                radian *= float.Tau;
                butt.LocalShape.Center = (Vector2.One + new Vector2(float.Sin(radian), float.Cos(radian))) * .5f;
            }
            else butt.LocalShape.Center = Vector2.One * .5f;
            shadow.LocalShape.Center = butt.LocalShape.Center;
        }
    }

	public void ArrangeForThrottle()
	{
		const int ElementsMiddle = 5;
		const int ElementsSide = 4;
		const float SideLength = 0.7f;
		const float SideMargin = (1-SideLength) / 2;

		int middle = int.Min(ElementsMiddle, _optionDisplays.Length);
		float middleAlign = middle - 2;
		for (int i = 1; i < middle; i++) // skipping the first one because its centered
			_optionDisplays[i].LocalShape.Center = new (0.5f, (i-1) / middleAlign);

		int leftOver = _optionDisplays.Length - middle;
		int left = leftOver > ElementsSide ? leftOver/2 : leftOver;
		for (int i = middle; i < middle + left; i++)
			_optionDisplays[i].LocalShape.Center = new (1, (i - middle) / (float)(left-1) * SideLength + SideMargin);

		int right = middle + left;
		leftOver -= left;
		for (int i = right; i < _optionDisplays.Length; i++)
			_optionDisplays[i].LocalShape.Center = new (0, (i - right) / (float)(leftOver-1) * SideLength + SideMargin);

		foreach (var friend in _holder.UIChildren.AllOfType<TextShadow>())
			friend.Recenter();
	}

    public void Update(Vector2 stick, ButtonState button)
    {
        Program.ReFloatWindow();
		
        var UIPos = (Vector2.One + stick) * .5f;
        _cursor.LocalShape.Center = UIPos;

        int indexOfClosest = 0;
        float distOfClosest = 10000;
        for(int i = 0; i<_optionDisplays.Length; i++)
        {
            _optionDisplays[i].BackgroundColor = Menus.BackgrDisabled;
            _optionDisplays[i].TextColor = Menus.ForegrDisabled;
            float dist = Vector2.Distance(UIPos, _optionDisplays[i].LocalShape.Center);
            if(dist < distOfClosest)
            {
                indexOfClosest = i;
                distOfClosest = dist;
            }
        }
		if(_indexForceHold > -1) indexOfClosest = _indexForceHold;
        _optionDisplays[indexOfClosest].BackgroundColor = button.HasFlag (ButtonState.Down) ? Menus.ForegrEnabled : Menus.BackgrEnabled;
        _optionDisplays[indexOfClosest].TextColor = button.HasFlag (ButtonState.Down) ? Menus.BackgrEnabled : Menus.ForegrEnabled;

        if(button.HasFlag (ButtonState.Pressed) && _options[indexOfClosest].OnStartSelect != null)
        {
            _options[indexOfClosest].OnStartSelect!(_owner);
			_indexForceHold = indexOfClosest;
        }
        if(button.HasFlag (ButtonState.Released))
        {
            _options[indexOfClosest].OnSelect?.Invoke(_owner);
			_indexForceHold = -1;
        }
    }

	protected override void OnDestroyed()
	{
		if(_indexForceHold < 0) return;
		_options[_indexForceHold].OnSelect(_owner);
		_indexForceHold = -1;
	}

    class TextShadow : UIElement
    {
        UIElement shadower;
        public TextShadow(UIElement shadower)
        {
            this.shadower = shadower;
            UIChildren.Add(new ColorRectangle(new(0,0,1,1), new(0,0,0,0.7f)));
        }
		
		public void Recenter()
		{
			LocalShape.Center = shadower.LocalShape.Center;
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
