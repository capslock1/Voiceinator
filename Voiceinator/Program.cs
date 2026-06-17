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
using Python.Runtime;

public class Program : ISlopModEvents
{
	public static void Main()
	{
		MainContext.Main();
	}

	public static void OnModLoad()
	{
		Runtime.PythonDLL = "python310.dll";
		PythonEngine.Initialize();
		using var _ = Py.GIL();
		dynamic moonshine = Py.Import("moonshine_voice");
		dynamic transcriber = moonshine.Transcriber(
			"C:/Users/cstor/AppData/Local/moonshine_voice/moonshine_voice/Cache/download.moonshine.ai/model/medium-streaming-en/quantized", 
			moonshine.string_to_model_arch("medium-streaming"));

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

		UIElement container = new();
		mainScene.Children.Add(container);
		/*TranscribeListener listener = new()
		{
			LocalShape = new(.5f,.5f,.5f,.5f)
		};
		container.UIChildren.Add(listener);
		container.UIChildren.Add(new VolumeDisplay{LocalShape = new(0,0,0.05f, 1)});*/

		container.UIChildren.Add(new ControllerListener());
	}
}
