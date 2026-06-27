using System;
using System.Collections.Generic;
using System.Text;
using OpenTK.Core.Native;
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
	List<UIElement> resultText = new();
	UIElement? waitingForMoonshine;
	List<string> sentence = new();
	int currentlyAddingSentenceCount = 0;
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

		SetControllerMenus(false, false, false);

		void SetControllerMenus(bool keyboard, bool swap, bool append)
		{
			owner.SetMenu(new(owner, [
				new("Cancel", a => a.ClearMenus()),
				new("Send", a => {
					VoiceCommands.RunCommands(actions);
					ClearMenus();
				}),
				new("Send (no clear)", a => VoiceCommands.RunCommands(actions)),
				new("Clear", a => ClearMenus()),
				keyboard ? 
				new("Symbols", a => SetControllerMenus(!keyboard, swap, append)) :
				new("Keyboard", a => SetControllerMenus(!keyboard, swap, append)),
				append ?
				new("Appending", a => SetControllerMenus(keyboard, swap, !append)) :
				new("Replacing", a => SetControllerMenus(keyboard, swap, !append))
			], Menus.MainMenuShapeLow), 
			keyboard ? 
			new(owner, Menus.AlphabetKeyboard(false, swap, c => {}, new("Swap", a => SetControllerMenus(keyboard, !swap, append))), Menus.AuxMenuShapeLow) : 
			new(owner, [new("Swap", a => SetControllerMenus(keyboard, !swap, append))], Menus.AuxMenuShapeLow));
		}
	}

	void ClearMenus()
	{
		sentence.Clear();
		actions.Clear();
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
			currentlyAddingSentenceCount = 0;
			break;
		}

		UpdateDisplay();
	}

	void UpdateDisplay()
	{		
		actions.Clear();
		foreach(var w in sentence)
			commandsState.NextWord(w, actions);
		commandsState.WordsRanOut(actions);

		whitespace.Remove();
		foreach(var obj in resultText) obj.Destroy();
		resultText.Clear();

		for(int i = wordsHolder.UIChildren.Count-1; i >= sentence.Count; i--)
			wordsHolder.UIChildren.RemoveByIndex(i);
		for(int i = 0; i<sentence.Count; i++)
		{
			if(i >= wordsHolder.UIChildren.Count)
				wordsHolder.UIChildren.Add(new TextBox(sentence[i]){Scale = 1, BackgroundColor = Menus.backgrDisabled, TextColor = Menus.foregrDisabled});
			else (wordsHolder.UIChildren.GetByIndex(i) as TextBox)?.Text = sentence[i];
		}

		wordsHolder.UIChildren.Add(whitespace);
		foreach (var line in VoiceCommands.CommandsToString(actions).Split('\n'))
		{
			foreach (var word in line.Split(' '))
			{
				var wordd = new TextBox(word){Scale = 1, BackgroundColor = Menus.backgrDisabled, TextColor = Menus.foregrDisabled};
				wordsHolder.UIChildren.Add(wordd);
				resultText.Add(wordd);
			}
			UIElement white = new(new(0,0,1,0));
			wordsHolder.UIChildren.Add(white);
			resultText.Add(white);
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
		if(currentlyAddingSentenceCount > 0)
			sentence.RemoveRange(int.Max(0, sentence.Count - currentlyAddingSentenceCount), int.Min(currentlyAddingSentenceCount, sentence.Count));
		currentlyAddingSentenceCount = 0;

		var words = text.Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		foreach(var word in words)
		{
			var trueWord = RemovePunct(word.ToLower());
			if(string.IsNullOrEmpty(trueWord)) continue;

			sentence.Add(trueWord);
			currentlyAddingSentenceCount++;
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
