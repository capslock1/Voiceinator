using System;
using System.Diagnostics;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NAudio.Wave;
using Python.Runtime;
using SlopperEngine.Core;
using System.IO;

namespace Voiceinator;

public static class ParakeetListener
{
	public static ListenerState LoadState {get; private set;} = ListenerState.WaitingPython;
	public static ConcurrentQueue<string> VoiceOutput = new();
    static dynamic? _model;
	public static bool Recording => _recording;
	static volatile bool _recording;
	static List<float> _samples = [];
	static float _maxAmp = 0;

	public static IWaveIn Recorder = new WaveInEvent
	{
		DeviceNumber = 0, // indicates which microphone to use
		WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(SampleFrequency, 1),
		BufferMilliseconds = 100
	};
	const int SampleFrequency = 16000;

    public static void Initialize()
    {
		new Thread(Init){IsBackground = true}.Start();
    }
    
	static void Init()
	{
		try
		{
			Runtime.PythonDLL = "python310.dll";
			PythonEngine.Initialize();
			PythonEngine.BeginAllowThreads();
		}
		catch
		{
			LoadState = ListenerState.ErrorPython;
			return;			
		}
        
		var _ = Py.GIL();
		LoadState = ListenerState.WaitingModel;

		try
		{
			dynamic onnx = Py.Import("onnx_asr");
			dynamic vad = onnx.load_vad("silero");
			_model = onnx.load_model("nemo-parakeet-tdt-0.6b-v3").with_vad(vad);
		}
		catch
		{
			LoadState = ListenerState.ErrorModel;
			return;
		}

        //https://istupakov.github.io/onnx-asr/usage/#tensorrt

		LoadState = ListenerState.Ready;

		_.Dispose();
		Thread.Sleep(Timeout.Infinite);
    }
	public static void StartListen()
	{
		if(_model == null) return;
		lock(_model!)
		{
			using var _ = Py.GIL();
			Recorder.DataAvailable += OnWave;
			Recorder.StartRecording();
			_recording = true;
		}
	}

	public static void StopListen()
	{
		if(_model == null) return;
		List<float> l;
		float amp;
		lock(_model!)
		{
			using var _ = Py.GIL();
			Recorder.DataAvailable -= OnWave;
			Recorder.StopRecording();
			_recording = false;
			l = _samples;
			amp = _maxAmp;
			_samples = new();
			_maxAmp = 0;
		}
		Task.Run(() => Transcribe(l, amp));
	}

	static void Transcribe(List<float> l, float amplitude)
	{
		for (int i = 0; i < 1000; i++)
			l.Add(0);
		lock(_model!)
		{
			using var _ = Py.GIL();
			Asset wav = Asset.GetFile("ParakeetInput.wav", System.IO.FileMode.Create, System.IO.FileAccess.Write, System.IO.FileShare.None);
			using(var s = wav.GetStream())
			using(var w = new WaveFileWriter(s, new(SampleFrequency, 16, 1)))
			{
				foreach(var f in l)
					w.WriteSample(float.Clamp(f/amplitude,-1,1));
			}

			foreach(dynamic s in _model.recognize(wav.FullFilePath))
			{
				VoiceOutput.Enqueue((string)s.text);
			}
		}
	}

	unsafe static void OnWave(object? sender, WaveInEventArgs args)
	{
		lock(_model!)
		{
			using var _ = Py.GIL();
			fixed(void* point = args.Buffer)
			{
				var checkMag = new Span<float>(point, args.BytesRecorded / sizeof(float));
				for(int i = 0; i<checkMag.Length; i++)
				{
					float f = checkMag[i];
					_maxAmp = float.Max(_maxAmp, float.Abs(f));
					_samples.Add(f);
				}
			}
		}
	}

	public enum ListenerState
	{
		WaitingPython,
		WaitingModel,
		ErrorPython,
		ErrorModel,
		Ready
	}
}
