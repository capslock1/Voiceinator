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
using Voiceinator.InputHandling;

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

		// mainScene.Children.Add (new TestInput.All()); return;

		UIElement container = new();
		ControllerInput input = new(new (new ControllerLayout []
		{
			new ("T.16000M", 
				"030000004f0400000ab1000000000000",
				"right controller",
				new (NamedButton, int) []
				{
					(NamedButton.ClickLeft, 0),
					(NamedButton.ClickMiddle, 1),
					(NamedButton.ClickRight, 3),
					(NamedButton.MainMenu, 2),

					(NamedButton.Control, 4),
					(NamedButton.Alt, 5),
					(NamedButton.Shift, 6),
					(NamedButton.VoiceMenuControl, 4),
					(NamedButton.VoiceMenuFindAuto, 5),
					(NamedButton.VoiceMenuShift, 6),

					(NamedButton.DPadDown, 18),
					(NamedButton.DPadUp, 16),
					(NamedButton.DPadRight, 17),
					(NamedButton.DPadLeft, 19),
			
					(NamedButton.MenuConfirmMain, 0),
					(NamedButton.Undisable1, 7),
				},
				new (NamedButton, int, float, float) []
				{
					(NamedButton.MenuConfirmMain, 2, 0, 0.5f)
				},
				new ControllerLayout.StickAxis []
				{
					new(NamedStick.Main, false, 0, false, 0),
					new(NamedStick.Main, true, 1, true, 0),
				}),
			new ("T.16000M", 
				"030000004f0400000ab1000000000000",
				"left controller",
				new (NamedButton, int) []
				{
					(NamedButton.VoiceMenu, 3),

					(NamedButton.Control, 4),
					(NamedButton.Alt, 5),
					(NamedButton.Shift, 6),
					(NamedButton.VoiceMenuControl, 4),
					(NamedButton.VoiceMenuFindAuto, 5),
					(NamedButton.VoiceMenuShift, 6),

					(NamedButton.DPadDown, 18),
					(NamedButton.DPadUp, 16),
					(NamedButton.DPadRight, 17),
					(NamedButton.DPadLeft, 19),
			
					(NamedButton.MenuConfirmAux, 0),
					(NamedButton.Undisable2, 7),
				},
				new (NamedButton, int, float, float) [] 
				{
					(NamedButton.MenuConfirmAux, 2, 0, 0.5f)
				},
				new ControllerLayout.StickAxis [] 
				{
					new(NamedStick.MenuAux, false, 0, false, 0),
					new(NamedStick.MenuAux, true, 1, true, 0),
				}),
		}, false, false, false));
		mainScene.Children.Add(container);
		mainScene.Children.Add(input);
		container.UIChildren.Add(new ControllerListener(input));
	}
}
