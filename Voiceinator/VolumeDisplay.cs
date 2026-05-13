using OpenTK.Mathematics;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Display;

namespace Voiceinator;

public class VolumeDisplay : UIElement
{
	bool shown = false;
	ColorRectangle background;
	ColorRectangle foreground;

	public VolumeDisplay()
	{
		background = new(new(0,0,1,1), Color4.DarkBlue);
		foreground = new(new(0,0,1,1), Color4.LightBlue);
	}

	[OnFrameUpdate]
	void Update(FrameUpdateArgs args)
	{
		bool show = RTTranscriber.Recording;

		if(show && !shown)
		{
			shown = true;
			UIChildren.Add(background);
			UIChildren.Add(foreground);
		}
		if(shown)
		{
			if(!show)
			{
				shown = false;
				background.Remove();
				foreground.Remove();
				return;
			}
			var curShape = foreground.LocalShape;
			curShape.Max = new(1, RTTranscriber.CurrentVolume);
			foreground.LocalShape = curShape;
		}
	}
}
