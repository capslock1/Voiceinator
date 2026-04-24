using System;
using System.IO;
using System.Threading.Tasks;
using NAudio.Wave;

namespace Voiceinator;

public class RealtimeTranscriber
{
	public event Action<string>? TranscriptionFinished;
	public bool IsProcessing => backBufferProcessing;

	volatile bool backBufferProcessing;
	(MemoryStream mem, WaveFileWriter wav) buffer;

	public RealtimeTranscriber()
	{
		buffer.mem = new MemoryStream(Program.TranscriptionSampleRate);
		buffer.wav = new WaveFileWriter(buffer.mem, Program.TranscriptionFormat);
	}

	public bool TryStartTranscription()
	{
		if(IsProcessing) return false;
		Program.Recorder.DataAvailable += OnWave;
		Program.Recorder.StartRecording();
		return true;
	}

	void OnWave(object? sender, WaveInEventArgs args)
	{
		buffer.wav.Write(args.Buffer, 0, args.Buffer.Length);
	}

	public void StopTranscription()
	{
		Program.Recorder.StopRecording();
		Task.Run(ProcessBackBuffer);
	}

	async void ProcessBackBuffer()
	{
		backBufferProcessing = true;
		try
		{
			System.Console.WriteLine("processing back buffer");
			buffer.wav.Dispose();
			buffer.mem.Seek(0, SeekOrigin.Begin);
			var transcription = await Program.Transcriber!.TranscribeAsync(buffer.mem);
			TranscriptionFinished?.Invoke(transcription.Text);
			buffer.mem.Seek(0, SeekOrigin.Begin);
			buffer.wav = new WaveFileWriter(buffer.mem, Program.TranscriptionFormat);
		}
		finally
		{
			backBufferProcessing = false;
		}
	}
}
