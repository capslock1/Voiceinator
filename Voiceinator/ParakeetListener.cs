using System.Threading;
using NAudio.Wave;
using Python.Runtime;

namespace Voiceinator;

public static class ParakeetListener
{
	public static bool FinishedLoading => _model != null; 
    static dynamic? _model;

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
		System.Console.WriteLine("Parakeet test");
		Runtime.PythonDLL = "C:/Users/cstor/AppData/Local/Python/pythoncore-3.14-64/python314.dll";
		PythonEngine.Initialize();
		PythonEngine.BeginAllowThreads();
        
		var _ = Py.GIL();
		System.Console.WriteLine("python imported");
		dynamic onnx = Py.Import("onnx_asr");
        dynamic vad = onnx.load_vad("silero");
        _model = onnx.load_model("nemo-parakeet-tdt-0.6b-v3").with_vad(vad);

        //https://istupakov.github.io/onnx-asr/usage/#tensorrt

		System.Console.WriteLine("Model loaded");


		_.Dispose();
		Thread.Sleep(Timeout.Infinite);
    }
}