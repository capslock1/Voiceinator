using Python.Runtime;
using System;
using System.Threading;
using NAudio.Wave;
using System.Collections.Concurrent;
using NAudio.CoreAudioApi;

namespace Voiceinator;

class MoonshineListener
{
	public enum SentenceEventType
	{
		NewSentene,
		SentenceEdited,
		SentenceFinished
	}

	public static bool FinishedLoading => doneLoad; 
	static volatile bool doneLoad;

	public static bool Recording => recording;
	static volatile bool recording;

	public static ConcurrentQueue<(SentenceEventType, string)> VoiceOutput = new();

	public static void MoonshineInitialize()
	{
		new Thread(Init){IsBackground = true}.Start();
	}

	public static IWaveIn Recorder;
	static dynamic? transcriber;
	const int SampleFrequency = 41000;

	static MoonshineListener()
	{
		// MMDeviceEnumerator enumerator = new MMDeviceEnumerator();
		// var devices = enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);            
		// foreach (var device in devices)
		// {
		// 	System.Console.WriteLine(device.FriendlyName);
		// 	System.Console.WriteLine(device.DeviceTopology.DeviceId);
		// 	System.Console.WriteLine(device.InstanceId);
		// 	WasapiCapture g = new(device);
		// 	g.WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(41000, 1);
		// 	g.DataAvailable += OnWave;
		// }
		Recorder = new WaveInEvent
		{
			DeviceNumber = 0, // indicates which microphone to use
			WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(SampleFrequency, 1),
			BufferMilliseconds = 100
		};
	}

	static void Init()
	{
		System.Console.WriteLine("moonshine test");
		Runtime.PythonDLL = "python310.dll";
		PythonEngine.Initialize();
		PythonEngine.BeginAllowThreads();
		var _ = Py.GIL();

		dynamic moonshine = Py.Import("moonshine_voice");
		System.Console.WriteLine("python imported");
		transcriber = moonshine.Transcriber(
			"C:/Users/cstor/AppData/Local/moonshine_voice/moonshine_voice/Cache/download.moonshine.ai/model/medium-streaming-en/quantized", 
			moonshine.string_to_model_arch("medium-streaming"));

		System.Console.WriteLine("moonshine loaded");
		
		using var scope = Py.CreateScope();
		scope.Set("my_cool_transcriber", transcriber);
		scope.Set("my_cool_onlinestart", new Action<dynamic>(on_line_started).ToPython());
		scope.Set("my_cool_onlinechange", new Action<dynamic>(on_line_text_changed).ToPython());
		scope.Set("my_cool_onlinecomplete", new Action<dynamic>(on_line_completed).ToPython());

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
		_.Dispose();

		doneLoad = true;

		Thread.Sleep(Timeout.Infinite);
	}

	public static void StartListen()
	{
		lock(transcriber)
		{
			using var _ = Py.GIL();
			transcriber.start();
			System.Console.WriteLine( " here");
			Recorder.DataAvailable += OnWave;
			Recorder.StartRecording();
			recording = true;
		}
	}

	public static void StopListen()
	{
		lock(transcriber)
		{
			using var _ = Py.GIL();
			transcriber.stop();
			Recorder.DataAvailable -= OnWave;
			Recorder.StopRecording();
			recording = false;
		}
	}

	unsafe static void OnWave(object? sender, WaveInEventArgs args)
	{
		lock(transcriber)
		{
			using var _ = Py.GIL();
			PyList list = new();
			fixed(void* point = args.Buffer)
			{
				var checkMag = new Span<float>(point, args.BytesRecorded / sizeof(float));
				for(int i = 0; i<checkMag.Length; i++)
				{
					float f = checkMag[i] * 5;
					list.Append(f.ToPython());
				}
			}
			try
			{
				transcriber.add_audio(list, SampleFrequency);
			}catch{}
		}
	}

	static void on_line_started(dynamic @event)
	{
		VoiceOutput.Enqueue((SentenceEventType.NewSentene, @event.line.text));
	}

	static void on_line_text_changed(dynamic @event)
	{
		VoiceOutput.Enqueue((SentenceEventType.SentenceEdited, @event.line.text));
	}

	static void on_line_completed(dynamic @event)
	{
		VoiceOutput.Enqueue((SentenceEventType.SentenceFinished, @event.line.text));
	}
}
