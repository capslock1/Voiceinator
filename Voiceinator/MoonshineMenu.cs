using System;
using System.Collections.Generic;
using System.Text;
using OpenTK.Core.Native;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Display;
using SlopperEngine.UI.Layout;
using SlopperEngine.UI.Text;

namespace Voiceinator;

public class MoonshineMenu : UIElement
{
	UIElement _wordsHolder = new();
	UIElement _whitespace = new(new(0,0,1,0.01f));
	List<UIElement> _resultText = new();
	UIElement? _waitingForMoonshine;
	List<string> _sentence = new();
	int _currentlyAddingSentenceCount = 0;
	List<VoiceCommands.OutputAction> _actions = new();
	VoiceCommands _commandsState = new();

	public MoonshineMenu(ControllerListener owner)
	{
		if(!MoonshineListener.FinishedLoading)
			UIChildren.Add(_waitingForMoonshine = new TextBox("Waiting for moonshine or parakeet...", Color4.White, Color4.Black){Scale = 1});

		UIChildren.Add(new ColorRectangle(new(0, .5f, 1, 1), new(0, 0, 0, .5f)));
		
		_wordsHolder.Layout.Value = new LinearArrangedLayout
		{
			ChildAlignment = Alignment.Max,
			IsLayoutHorizontal = true,
			StartAtMax = false,
			Wrap = true
		};
		UIChildren.Add(_wordsHolder);

		SetControllerMenus(false, false, false);

		void SetControllerMenus(bool keyboard, bool swap, bool append)
		{
			owner.SetMenu(new(owner, [
				new("Cancel", a => a.ClearMenus()),
				new("Send", a => {
					VoiceCommands.RunCommands(_actions);
					ClearMenus();
				}),
				new("Send (no clear)", a => VoiceCommands.RunCommands(_actions)),
				new("Clear", a => ClearMenus()),
				keyboard ? 
				new("Symbols", a => SetControllerMenus(!keyboard, swap, append)) :
				new("Keyboard", a => SetControllerMenus(!keyboard, swap, append)),
				append ?
				new("Appending", a => SetControllerMenus(keyboard, swap, !append)) :
				new("Replacing", a => SetControllerMenus(keyboard, swap, !append)),
				new("Listen", a => {
					ParakeetListener.StopListen();
				}, a => {
					ParakeetListener.StartListen();
				}),
			], Menus.MainMenuShapeLow), 
			keyboard ? 
			new(owner, Menus.AlphabetKeyboard(false, swap, c => {}, new("Swap", a => SetControllerMenus(keyboard, !swap, append))), Menus.AuxMenuShapeLow) : 
			new(owner, [new("Swap", a => SetControllerMenus(keyboard, !swap, append))], Menus.AuxMenuShapeLow));
		}
	}

	void ClearMenus()
	{
		_sentence.Clear();
		_actions.Clear();
		_whitespace.Remove();
		foreach(var obj in _resultText) obj.Destroy();
		_resultText.Clear();

		// I love juggling
		var layout = _wordsHolder.Layout.Value;
		layout!.Remove();
		_wordsHolder.Destroy();
		UIChildren.Add(_wordsHolder = new());
		_wordsHolder.Layout.Value = layout;
	}

	[OnFrameUpdate]
	void Update(FrameUpdateArgs args)
	{
		if(!MoonshineListener.FinishedLoading && !ParakeetListener.FinishedLoading)
			return;

		_waitingForMoonshine?.Destroy();
		_waitingForMoonshine = null;
		
		if(MoonshineListener.FinishedLoading && !MoonshineListener.Recording)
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
			_currentlyAddingSentenceCount = 0;
			break;
		}

		UpdateDisplay();
	}

	void UpdateDisplay()
	{		
		_actions.Clear();
		List<(int, int)> indexStackChange = [(0,0)];
		for(int i = 0; i < _sentence.Count; i++)
		{
			_commandsState.NextWord(_sentence[i], _actions);
			if(_commandsState.CommandStackSize != indexStackChange[^1].Item2)
				indexStackChange.Add((i, _commandsState.CommandStackSize));
		}
		indexStackChange.Add((int.MaxValue, 0));
		_commandsState.WordsRanOut(_actions);

		_whitespace.Remove();
		foreach(var obj in _resultText) obj.Destroy();
		_resultText.Clear();

		for(int i = _wordsHolder.UIChildren.Count-1; i >= _sentence.Count; i--)
			_wordsHolder.UIChildren.RemoveByIndex(i);
		
		int sentenceCurrentStack = 0;
		for(int i = 0; i<_sentence.Count; i++)
		{
			TextBox b;
			if(i >= _wordsHolder.UIChildren.Count)
				_wordsHolder.UIChildren.Add(b = new TextBox(_sentence[i]){Scale = 1, BackgroundColor = Menus.BackgrDisabled, TextColor = Menus.ForegrDisabled});
			else (b = (TextBox)_wordsHolder.UIChildren.GetByIndex(i)).Text = _sentence[i];

			if(indexStackChange[sentenceCurrentStack+1].Item1 <= i) 
				sentenceCurrentStack++;
			b.BackgroundColor = new Color4<Hsva>(indexStackChange[sentenceCurrentStack].Item2*float.Sqrt(.035f) % 1, 1, 1, .5f).ToRgba();
		}

		_wordsHolder.UIChildren.Add(_whitespace);
		foreach (var line in VoiceCommands.CommandsToString(_actions).Split('\n'))
		{
			foreach (var word in line.Split(' '))
			{
				var wordd = new TextBox(word){Scale = 1, BackgroundColor = Menus.BackgrDisabled, TextColor = Menus.ForegrDisabled};
				_wordsHolder.UIChildren.Add(wordd);
				_resultText.Add(wordd);
			}
			UIElement white = new(new(0,0,1,0));
			_wordsHolder.UIChildren.Add(white);
			_resultText.Add(white);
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
		if(_currentlyAddingSentenceCount > 0)
			_sentence.RemoveRange(int.Max(0, _sentence.Count - _currentlyAddingSentenceCount), int.Min(_currentlyAddingSentenceCount, _sentence.Count));
		_currentlyAddingSentenceCount = 0;

		var words = text.Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		foreach(var word in words)
		{
			var trueWord = RemovePunct(word.ToLower());
			if(string.IsNullOrEmpty(trueWord)) continue;

			_sentence.Add(trueWord);
			_currentlyAddingSentenceCount++;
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
