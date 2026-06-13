namespace Voiceinator;

using NAudio.Wave;
using System.IO;
using LMSupply.Transcriber;
using System.Threading.Tasks;
using System;

// https://github.com/iyulab/lm-supply
// this is the placer
public static class RTTranscriber
{
	public const int TranscriptionSampleRate = 16000;
	public static WaveFormat TranscriptionFormat = WaveFormat.CreateIeeeFloatWaveFormat(TranscriptionSampleRate, 1);
	public static ITranscriberModel Transcriber;
	public static WaveInEvent Recorder;
	public static float MicrophoneGain = 3f; 
	public static event Action<string>? TranscriptionFinished;
	public static bool Recording => recording;
	public static bool Transcribing => processings > 0;
	public static float CurrentVolume => soundMag;

	static volatile bool recording = false;
	static volatile int processings = 0;
	static volatile float soundMag = 0;
	static (MemoryStream mem, WaveFileWriter wav) buffer;

	static RTTranscriber()
	{
		var trans = LocalTranscriber.LoadAsync("default");
		Transcriber = trans.Result;

		Recorder = new WaveInEvent
		{
			DeviceNumber = 0, // indicates which microphone to use
			WaveFormat = TranscriptionFormat,
			BufferMilliseconds = 100
		};
	}

	public static void StartTranscribing()
	{
		recording = true;
		buffer.mem = new MemoryStream(TranscriptionSampleRate);
		buffer.wav = new WaveFileWriter(buffer.mem, TranscriptionFormat);
		Recorder.StartRecording();
		Recorder.DataAvailable += OnWave;
	}

	static unsafe void OnWave(object? sender, WaveInEventArgs args)
	{
		buffer.wav.Write(args.Buffer, 0, args.BytesRecorded);
		
		Span<float> checkMag;
		fixed(void* point = args.Buffer)
		{
			checkMag = new Span<float>(point, args.BytesRecorded / sizeof(float));
			float greatest = 0;
			for(int i = 0; i<checkMag.Length; i++)
			{
				ref float f = ref checkMag[i];
				f *= MicrophoneGain;
				greatest = float.Max(greatest, float.Abs(f));
			}
			soundMag = greatest;
		}
	}

	public static void StopTranscription()
	{
		recording = false;
		Recorder.StopRecording();
		Recorder.DataAvailable -= OnWave;
		buffer.wav.Flush();
		var memm = buffer.mem;
		processings++;
		Task.Run(ProcessBackBuffer);
		
		async void ProcessBackBuffer()
		{
			try
			{
				memm.Seek(0, SeekOrigin.Begin);
				var transcription = await Transcriber.TranscribeAsync(buffer.mem);
				TranscriptionFinished?.Invoke(transcription.Text);
			}
			catch(Exception e)
			{
				System.Console.WriteLine("error trying to process backbuffer");
				System.Console.WriteLine(e);
			}
			finally{processings--;}
		}
	}
}
