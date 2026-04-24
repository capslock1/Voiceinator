namespace Voiceinator;

using SlopperEngine.Windowing;
using SlopperEngine.Core.Mods;
using NAudio.Wave;
using LMSupply.Transcriber;
using SlopperEngine.SceneObjects;
using SlopperEngine.Rendering;
using SlopperEngine.Core.SceneComponents;
using System.Threading;

public class Program : ISlopModEvents
{
	public const int TranscriptionSampleRate = 16000;
	public static WaveFormat TranscriptionFormat = WaveFormat.CreateIeeeFloatWaveFormat(TranscriptionSampleRate, 1);
	public static ITranscriberModel? Transcriber;
	public static WaveInEvent? Recorder;

	public static void Main()
	{
		MainContext.Main();
	}

	public static void OnModLoad()
	{
		MainContext.MultithreadedFrameUpdate = false;

		Scene mainScene = Scene.CreateEmpty();
		UIRenderer rend = new();
		rend.Resize(new(500, 375));
		mainScene.Renderers.Add(rend);
		mainScene.Components.Add(new UpdateHandler());

		Window w = Window.Create(new(new(500, 375), Title: "Voiceinator"));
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

		// https://github.com/iyulab/lm-supply
		// this is the placer
		var trans = LocalTranscriber.LoadAsync("default");
		Transcriber = trans.Result;

		Recorder = new WaveInEvent
		{
			DeviceNumber = 0, // indicates which microphone to use
			WaveFormat = Program.TranscriptionFormat,
			BufferMilliseconds = 1000
		};

		RealtimeTranscriber transcribinator = new();
		System.Console.WriteLine("start transcription");
		transcribinator.TryStartTranscription();
		Thread.Sleep(10000);
		transcribinator.TranscriptionFinished += a => System.Console.WriteLine($"done: {a}");
		transcribinator.StopTranscription();

		
		/*
		float[] samples;
		int sampleRate;
		using(var audioFile = new AudioFileReader(ModelPath + "/test_wavs/0.wav"))
		{
			sampleRate = audioFile.WaveFormat.SampleRate;
			samples = new float[audioFile.Length/4];
			audioFile.Read(samples,0,samples.Length);
		}

		var wavStream = new MemoryStream(samples.Length);
		using( WaveFileWriter writer = new(wavStream, WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1)) )
			writer.WriteSamples(samples, 0, samples.Length);
		wavStream.Seek(0, SeekOrigin.Begin);

		Stopwatch watch = new();
		watch.Start();
		var transcription = transcriber.TranscribeAsync(wavStream);
		System.Console.WriteLine(transcription.Result.Text);
		System.Console.WriteLine(watch.Elapsed);//*/
	}
}
