namespace Voiceinator;

using NAudio.Wave;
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
using System;
using System.Threading;

public class Program : ISlopModEvents
{
	public static void Main()
	{
		MainContext.Main();
	}

	public static void OnModLoad()
	{
		TestMoonshine();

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

	static void TestMoonshine()
	{
		System.Console.WriteLine("moonshine test");
		Runtime.PythonDLL = "python310.dll";
		PythonEngine.Initialize();
		PythonEngine.BeginAllowThreads();
		var _ = Py.GIL();
		using var scope = Py.CreateScope();

		dynamic moonshine = Py.Import("moonshine_voice");
		System.Console.WriteLine("python imported");
		dynamic transcriber = moonshine.Transcriber(
			"C:/Users/cstor/AppData/Local/moonshine_voice/moonshine_voice/Cache/download.moonshine.ai/model/medium-streaming-en/quantized", 
			moonshine.string_to_model_arch("medium-streaming"));

		System.Console.WriteLine("moonshine loaded");
		
		var listen = new MoonshineListener(transcriber);

		scope.Set("my_cool_transcriber", transcriber);
		scope.Set("my_cool_onlinestart", new Action<dynamic>(listen.on_line_started).ToPython());
		scope.Set("my_cool_onlinechange", new Action<dynamic>(listen.on_line_text_changed).ToPython());
		scope.Set("my_cool_onlinecomplete", new Action<dynamic>(listen.on_line_completed).ToPython());

scope.Exec(
@"
from moonshine_voice import (
    Transcriber,
    TranscriptEventListener
)

class TestListener(TranscriptEventListener):
	def on_line_started(self, event):
		my_cool_onlinestart(event)

	def on_line_text_changed(self, event):
		my_cool_onlinechange(event)

	def on_line_completed(self, event):
		my_cool_onlinecomplete(event)

my_cool_listener = TestListener()
my_cool_transcriber.add_listener(my_cool_listener)
");
		transcriber.start();
		_.Dispose();
		listen.StartListen();

		while(true)
		{
			System.Console.WriteLine(listen);
			Thread.Sleep(10000);
		}
	}

	class MoonshineListener
	{
		public WaveInEvent Recorder;
		dynamic transcriber;

		public MoonshineListener(dynamic transcriber)
		{
			this.transcriber = transcriber;
			Recorder = new WaveInEvent
			{
				DeviceNumber = 0, // indicates which microphone to use
				WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(16000, 1),
				BufferMilliseconds = 100
			};
		}

		public void StartListen()
		{
			Recorder.StartRecording();
			Recorder.DataAvailable += OnWave;
		}

		unsafe void OnWave(object? sender, WaveInEventArgs args)
		{
			using var _ = Py.GIL();
			PyList list = new();
			fixed(void* point = args.Buffer)
			{
				var checkMag = new Span<float>(point, args.BytesRecorded / sizeof(float));
				for(int i = 0; i<checkMag.Length; i++)
				{
					ref float f = ref checkMag[i];
					list.Append(f.ToPython());
				}
			}
			transcriber.add_audio(list, 16000);
		}

		public void on_line_started(dynamic @event)
		{
			System.Console.WriteLine(@event.line.text);
		}

		public void on_line_text_changed(dynamic @event)
		{
			System.Console.WriteLine(@event.line.text);
		}

		public void on_line_completed(dynamic @event)
		{
			System.Console.WriteLine(@event.line.text);
		}
	}
}
