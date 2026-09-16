namespace Voiceinator;

using SlopperEngine.Windowing;
using SlopperEngine.Core.Mods;
using SlopperEngine.SceneObjects;
using SlopperEngine.Rendering;
using SlopperEngine.Core.SceneComponents;
using SlopperEngine.UI.Base;
using OpenTK.Windowing.GraphicsLibraryFramework;
using Windo = SlopperEngine.Windowing.Window;
using OpenTK.Windowing.Desktop;

public class Program : ISlopModEvents
{
	static Windo? _mainWindow;
	public static void Main()
	{
		MainContext.Main();
	}

	public static void ReFloatWindow()
	{
		_mainWindow?.AlwaysOnTop = false;
		_mainWindow?.AlwaysOnTop = true;
	}

	public static void FocusWindow()
	{
		_mainWindow?.Focus();
	}

	public static void CloseProgram()
	{
		_mainWindow?.Close ();
	}

	public static void OnModLoad()
	{
		ParakeetListener.Initialize();

		MainContext.MultithreadedFrameUpdate = false;
		MainContext.Instance.UpdateFrequency = 60;

		Scene mainScene = Scene.CreateEmpty();
		UIRenderer rend = new()
		{
			ClearColor = default,
		};
		rend.Resize(new(512, 512));
		mainScene.Renderers.Add(rend);
		mainScene.Components.Add(new UpdateHandler());

		GLFWProvider.EnsureInitialized();
		GLFW.WindowHint(WindowHintBool.Floating, true);
		try{GLFW.WindowHint(WindowHintBool.MousePassthrough, true);}catch{System.Console.WriteLine("glfw version too low ):");throw;}
		Windo w = Windo.Create(new(new(512, 512), Title: "Voiceinator", TransparentFrameBuffer:true, Border: OpenTK.Windowing.Common.WindowBorder.Hidden));
		w.CenterWindow();
		w.Scene = mainScene;
		_mainWindow = w;
		w.WindowTexture = mainScene.Renderers.FirstOfType<UIRenderer>()!.GetOutputTexture();
		w.Closing += c =>
		{
			// just nuke the whole program if main gets closed to be honest
			for(int i = Scene.ActiveScenes.Count-1; i >= 0; i--)
				Scene.ActiveScenes[i].Destroy();
			for(int i = Windo.AllWindows.Count-1; i >= 0; i--)
				if(Windo.AllWindows[i] != w)
					Windo.AllWindows[i].Close();
		};

		// mainScene.Children.Add (new TestInput()); return;

		UIElement container = new();
		mainScene.Children.Add(container);
		container.UIChildren.Add(new ControllerLayoutDetector());
	}
}
