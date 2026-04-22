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
}
