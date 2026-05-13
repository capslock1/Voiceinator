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
	public static event Action<string>? TranscriptionFinished;
	public static bool Recording => recording;

	static volatile bool recording = false;
	static (MemoryStream mem, WaveFileWriter wav) buffer;

	static RTTranscriber()
	{
		var trans = LocalTranscriber.LoadAsync("default");
		Transcriber = trans.Result;

		Recorder = new WaveInEvent
		{
			DeviceNumber = 0, // indicates which microphone to use
			WaveFormat = TranscriptionFormat,
			BufferMilliseconds = 1000
		};
	}

	public static void StartTranscribing()
	{
		recording = true;
		Recorder.StartRecording();
		Recorder.DataAvailable += OnWave;
		buffer.mem = new MemoryStream(TranscriptionSampleRate);
		buffer.wav = new WaveFileWriter(buffer.mem, TranscriptionFormat);
	}

	static void OnWave(object? sender, WaveInEventArgs args)
	{
		buffer.wav.Write(args.Buffer, 0, args.BytesRecorded);
	}

	public static void StopTranscription()
	{
		recording = false;
		Recorder.StopRecording();
		Recorder.DataAvailable -= OnWave;
		buffer.wav.Dispose();
		var memm = buffer.mem;
		Task.Run(ProcessBackBuffer);
		
		async void ProcessBackBuffer()
		{
			memm.Seek(0, SeekOrigin.Begin);
			var transcription = await Transcriber.TranscribeAsync(buffer.mem);
			TranscriptionFinished?.Invoke(transcription.Text);
		}
	}
}
