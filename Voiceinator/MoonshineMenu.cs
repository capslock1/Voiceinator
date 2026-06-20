using System;
using System.Collections.Generic;
using System.Text;
using OpenTK.Mathematics;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Layout;
using SlopperEngine.UI.Text;

namespace Voiceinator;

public class MoonshineMenu : UIElement
{
	UIElement wordsHolder = new();
	List<TextBox> currentSentence = new();
	UIElement? waitingForMoonshine;

	public MoonshineMenu()
	{
		UIChildren.Add(waitingForMoonshine = new TextBox("waiting for moonshine...", Color4.White, Color4.Black){Scale = 1});
		wordsHolder.Layout.Value = new LinearArrangedLayout
		{
			ChildAlignment = Alignment.Max,
			IsLayoutHorizontal = true,
			StartAtMax = false,
			Wrap = true
		};
		UIChildren.Add(wordsHolder);
	}

	[OnFrameUpdate]
	void Update(FrameUpdateArgs args)
	{
		if(!MoonshineListener.FinishedLoading)
			return;

		waitingForMoonshine?.Destroy();
		waitingForMoonshine = null;
		
		if(!MoonshineListener.Recording)
		{
			MoonshineListener.StartListen();
			System.Console.WriteLine("start listen");
		}

		if(!MoonshineListener.VoiceOutput.TryDequeue(out var t))
			return;
		
		switch(t.Item1)
		{
			default:
			case MoonshineListener.SentenceEventType.NewSentene:
			case MoonshineListener.SentenceEventType.SentenceEdited:
			ParseSentence(t.Item2);
			break;
			case MoonshineListener.SentenceEventType.SentenceFinished:
			ParseSentence(t.Item2);
			currentSentence.Clear();
			break;
		}
	}

	void ParseSentence(string text)
	{
		foreach(var j in currentSentence)
			j.Destroy();
		currentSentence.Clear();

		var words = text.Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		foreach(var word in words)
		{
			var trueWord = RemovePunct(word.ToLower());
			if(string.IsNullOrEmpty(trueWord)) continue;

			var n = new TextBox(trueWord, Menus.foregrEnabled, Menus.backgrDisabled){Scale = 1};
			wordsHolder.UIChildren.Add(n);
			currentSentence.Add(n);
		}
	}

	static string RemovePunct(string str)
	{
		StringBuilder? build = null;
		for(int i = 0; i<str.Length; i++)
		{
			var c = str[i];
			if(isPunct(c))
			{
				if(build == null)
				{
					build = new(str.Length);
					if(i != 0)
					build.Append(str.AsSpan().Slice(0, i));
				}
			}
			else build?.Append(c);
		}
		return build?.ToString() ?? str;

		bool isPunct(char c)
		{
			switch(c)
			{
				default:return false;
				case ',':return true;
				case '!':return true;
				case '?':return true;
				case ';':return true;
				case '\'':return true;
				case '"':return true;
				case ':':return true;
				case '.':return true;
			}
		}
	}
}
