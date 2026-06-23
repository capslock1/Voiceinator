using System;
using System.Collections.Generic;
using System.Text;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Layout;
using SlopperEngine.UI.Text;

namespace Voiceinator;

public class MoonshineMenu : UIElement
{
	UIElement wordsHolder = new();
	UIElement whitespace = new(new(0,0,1,0.01f));
	List<TextBox> resultText = new();
	List<TextBox> currentSentence = new();
	UIElement? waitingForMoonshine;
	List<string> sentence = new();
	List<VoiceCommands.OutputAction> actions = new();
	VoiceCommands commandsState = new();

	public MoonshineMenu(ControllerListener owner)
	{
		if(!MoonshineListener.FinishedLoading)
			UIChildren.Add(waitingForMoonshine = new TextBox("waiting for moonshine...", Color4.White, Color4.Black){Scale = 1});
		
		wordsHolder.Layout.Value = new LinearArrangedLayout
		{
			ChildAlignment = Alignment.Max,
			IsLayoutHorizontal = true,
			StartAtMax = false,
			Wrap = true
		};
		UIChildren.Add(wordsHolder);

		owner.SetMenu(new(owner, [
			new("Cancel", a => a.ClearMenus()),
			new("Send", a => {
				VoiceCommands.RunCommands(actions);
				ClearMenus();
			}),
			new("Send (no clear)", a => VoiceCommands.RunCommands(actions)),
			new("Clear", a => ClearMenus()),
		], Menus.MainPlusAuxShape));
	}

	void ClearMenus()
	{
		sentence.Clear();
		actions.Clear();
		currentSentence.Clear();
		whitespace.Remove();
		foreach(var obj in resultText) obj.Destroy();
		resultText.Clear();

		// I love juggling
		var layout = wordsHolder.Layout.Value;
		layout.Remove();
		wordsHolder.Destroy();
		UIChildren.Add(wordsHolder = new());
		wordsHolder.Layout.Value = layout;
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

		actions.Clear();
		foreach(var w in sentence)
			commandsState.NextWord(w, actions);
		commandsState.WordsRanOut(actions);

		whitespace.Remove();
		wordsHolder.UIChildren.Add(whitespace);
		foreach(var obj in resultText) obj.Destroy();
			resultText.Clear();
		foreach (var word in VoiceCommands.CommandsToString(actions).Split(" "))
		{
			var wordd = new TextBox(word){Scale = 1, BackgroundColor = Menus.backgrDisabled, TextColor = Menus.foregrDisabled};
			wordsHolder.UIChildren.Add(wordd);
			resultText.Add(wordd);
		}
	}

	public void InputUpdate(JoystickState joy)
	{
		// navigate sentence with dpad
	}

	protected override void OnDestroyed()
	{
		if(MoonshineListener.FinishedLoading && MoonshineListener.Recording)
		{
			MoonshineListener.StopListen();
			System.Console.WriteLine("stop listen");
		}
	}

	void ParseSentence(string text)
	{
		if(currentSentence.Count > 0)
			sentence.RemoveRange(sentence.Count - currentSentence.Count, currentSentence.Count);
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
			sentence.Add(trueWord);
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
