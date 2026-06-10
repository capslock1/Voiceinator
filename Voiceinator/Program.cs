namespace Voiceinator;

using SlopperEngine.Windowing;
using SlopperEngine.Core.Mods;
using SlopperEngine.SceneObjects;
using SlopperEngine.Rendering;
using SlopperEngine.Core.SceneComponents;
using SlopperEngine.UI.Base;

public class Program : ISlopModEvents
{
	public static void Main()
	{
		MainContext.Main();
	}

	public static void OnModLoad()
	{
		MainContext.MultithreadedFrameUpdate = false;

		Scene mainScene = Scene.CreateEmpty();
		UIRenderer rend = new()
		{
			ClearColor = default,
		};
		rend.Resize(new(500, 375));
		mainScene.Renderers.Add(rend);
		mainScene.Components.Add(new UpdateHandler());

		Window w = Window.Create(new(new(500, 375), Title: "Voiceinator", TransparentFrameBuffer:true));
		w.CenterWindow();
		w.Scene = mainScene;
		w.WindowTexture = mainScene.Renderers.FirstOfType<UIRenderer>()!.GetOutputTexture();
		w.Closing += c =>
		{
			// just nuke the whole program if main gets closed to be honest
			for(int i = Scene.ActiveScenes.Count-1; i >= 0; i--)
				Scene.ActiveScenes[i].Destroy();
			for(int i = Window.AllWindows.Count-1; i >= 0; i--)
				if(Window.AllWindows[i] != w)
					Window.AllWindows[i].Close();
		};

		UIElement container = new();
		mainScene.Children.Add(container);
		TranscribeListener listener = new()
		{
			LocalShape = new(.5f,.5f,.5f,.5f)
		};
		container.UIChildren.Add(listener);
		container.UIChildren.Add(new VolumeDisplay{LocalShape = new(0,0,0.05f, 1)});
	}
}
