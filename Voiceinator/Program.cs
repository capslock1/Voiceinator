namespace Voiceinator;

using ManySpeech.MoonshineAsr.Model;
using ManySpeech.MoonshineAsr;
using SlopperEngine.Windowing;
using SlopperEngine.Core.Mods;
using System.Reflection;
using NAudio.Wave;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using LMSupply.Transcriber;
using System.Runtime.CompilerServices;
using System.Diagnostics;

public class Program : ISlopModEvents
{
	public static void Main()
	{
		MainContext.Main();
	}

	public static void OnModLoad()
	{
		// https://github.com/iyulab/lm-supply
		// this is the placer
		if(!SlopModInfo.TryGetInfo(Assembly.GetExecutingAssembly(), out var thisMod))
			throw new System.Exception("sell everything");

		var trans = LocalTranscriber.LoadAsync("default");
		var transcriber = trans.Result;
		
		string ModelPath = thisMod.AssetFolderPath + "/moonshine-base-en-onnx";
		float[] samples;
		int sampleRate;
		using(var audioFile = new AudioFileReader(ModelPath + "/test_wavs/0.wav"))
		{
			sampleRate = audioFile.WaveFormat.SampleRate;
			samples = new float[audioFile.Length/4];
			audioFile.Read(samples,0,samples.Length);
		}

		var wavStream = new MemoryStream(samples.Length);
		WaveFileWriter writer = new(wavStream, WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1));
		writer.WriteSamples(samples, 0, samples.Length);
		writer.Flush();
		wavStream.Seek(0, SeekOrigin.Begin);

		Stopwatch watch = new();
		watch.Start();
		var transcription = transcriber.TranscribeAsync(wavStream);
		System.Console.WriteLine(transcription.Result.Text);
		System.Console.WriteLine(watch.Elapsed);
	}

	static void TestWithManySpeech()
	{
		// https://github.com/manyeyes/ManySpeech/blob/master/examples/ManySpeech.MoonshineAsr.Examples/OfflineRecognizer.cs
		// this is the place
		if(!SlopModInfo.TryGetInfo(Assembly.GetExecutingAssembly(), out var thisMod))
			throw new System.Exception("sell everything");

		string ModelPath = thisMod.AssetFolderPath + "/moonshine-base-en-onnx";
		string VadPath = thisMod.AssetFolderPath + "/alifsmnvad-onnx";
		OnlineVadRecognizer recognizer = new( 
			ModelPath + "/preprocess.int8.onnx",
            ModelPath + "/encode.int8.onnx",
            ModelPath + "/cached_decode.int8.onnx",
            ModelPath + "/uncached_decode.int8.onnx",
            ModelPath + "/conf.json",
            ModelPath + "/tokens.txt",
			VadPath + "/model.int8.onnx",
			VadPath + "/vad.mvn",
			VadPath + "/vad.json",
			1
		);

		var sampleStream = recognizer.CreateOnlineVadStream();
		System.Console.WriteLine("created vad stream");

		//using(var audioFile = new AudioFileReader(ModelPath + "/test_wavs/0.wav"))
		//{
		//	float[] samples = new float[audioFile.Length/4];
		//	audioFile.Read(samples,0,samples.Length);
		//	sampleStream.AddSamples(samples);
		//}

		TimeSpan duration = TimeSpan.Zero;
		List<float[]> samples = GetMediaChunkSamples(ModelPath + "/test_wavs/0.wav", ref duration, chunkSize: 160*6);
		System.Console.WriteLine("created samples");

		for(int i = 0; i<samples.Count; i++)
		{
			sampleStream.AddSamples(samples[i]);
			var result = recognizer.GetResult(sampleStream);
			if(result == null)
			{
				System.Console.WriteLine("result null");
				continue;
			}

			var seg = result.Segments.Last();
			if(seg.Text.Length > 0)
			{
				System.Console.WriteLine(seg.Text);
			}
		}
		// does nothing?
		//var result = recognizer.GetResult(sampleStream);
		//System.Console.WriteLine(result.Text);
		System.Console.WriteLine("end program");
		Console.ReadLine();
	}

	static float[]? GetMediaSample(string mediaFilePath, ref TimeSpan duration)
	{
		float[]? wavdata = null;
		try
		{
			if (!File.Exists(mediaFilePath))
			{
				return wavdata;
			}
			using (MediaFoundationReader _mediaFileReader = new MediaFoundationReader(mediaFilePath))
			{
				WaveFormat OLDfmt = _mediaFileReader.WaveFormat;
				int channels = 1;
				int bitsPerSample = 32;
				int newSampleRate = 16000;
				var targetFormat = new WaveFormat(newSampleRate, bitsPerSample, channels);
				using (var _mediaFileReaderResampler = new MediaFoundationResampler(_mediaFileReader, targetFormat))
				{
					_mediaFileReaderResampler.ResamplerQuality = 60; 
					int bytesPerFrame = _mediaFileReaderResampler.WaveFormat.BitsPerSample / 8 * OLDfmt.Channels;
					int bufferedFrames = (int)Math.Ceiling(_mediaFileReader.Length / bytesPerFrame
						* ((float)targetFormat.SampleRate / (float)OLDfmt.SampleRate)
						* ((float)targetFormat.Channels / OLDfmt.Channels)
						* (targetFormat.BitsPerSample / OLDfmt.BitsPerSample));
					ISampleProvider? samples = _mediaFileReaderResampler.ToSampleProvider();
					wavdata = new float[bufferedFrames * bytesPerFrame / sizeof(float)];
					samples.Read(wavdata, 0, wavdata.Length);
					duration = _mediaFileReader.TotalTime;
				}
			}
		}
		catch (Exception ex)
		{
			throw new Exception("Get media sample failed", ex);
		}
		return wavdata;
	}
	
	public static List<float[]> GetMediaChunkSamples(string mediaFilePath, ref TimeSpan duration, int chunkSize = 160 * 6 * 10)
	{
		List<float[]> wavdatas = new List<float[]>();
		List<TimeSpan> durations = new List<TimeSpan>();
		if (!File.Exists(mediaFilePath))
		{
			wavdatas.Add(new float[1]);
			return wavdatas;
		}
		using (MediaFoundationReader _mediaFileReader = new MediaFoundationReader(mediaFilePath))
		{
			var OLDfmt = _mediaFileReader.WaveFormat;
			var ieeeFloatWaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(16000, 1); // mono
			using (var _mediaFileReaderResampler = new MediaFoundationResampler(_mediaFileReader, ieeeFloatWaveFormat))
			{
				int bytesPerFrame = _mediaFileReader.WaveFormat.BitsPerSample / 8 * _mediaFileReader.WaveFormat.Channels; // 100 millsec 1 frames
				int bufferedFrames = (int)Math.Ceiling(_mediaFileReader.Length / bytesPerFrame * ((float)ieeeFloatWaveFormat.SampleRate / (float)OLDfmt.SampleRate / OLDfmt.Channels));
				ISampleProvider? _samples = _mediaFileReaderResampler.ToSampleProvider();
				int chunkNum = (int)Math.Floor((double)bufferedFrames / chunkSize);
				for (int i = 0; i < chunkNum; i++)
				{
					int offset = 0;
					int dataCount = 0;
					if (Math.Abs(bufferedFrames - i * chunkSize) > chunkSize)
					{
						offset = i * chunkSize;
						dataCount = chunkSize;
					}
					else
					{
						offset = i * chunkSize;
						dataCount = bufferedFrames - i * chunkSize;
					}
					float[] _frames = new float[dataCount];
					if (i >= chunkNum - 1)
					{
						_frames = new float[chunkSize];
					}
					_samples.Read(_frames, 0, dataCount);

					//_mediaFileReader.Read(datas, offset, dataCount);
					TimeSpan curDuration = TimeSpan.FromMilliseconds(dataCount / 2 * 1000 / 16000);
					durations.Add(curDuration);
					wavdatas.Add(_frames);
				}
			}
		}
		duration = durations.Aggregate(TimeSpan.Zero, (currentTotal, nextDuration) => currentTotal + nextDuration);
		return wavdatas;
	}
}
