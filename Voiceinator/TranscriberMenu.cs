using System;
using System.Collections.Generic;
using System.Text;
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Display;
using SlopperEngine.UI.Layout;
using SlopperEngine.UI.Text;

namespace Voiceinator;

public class TranscriberMenu : UIElement
{
	UIElement _wordsHolder = new();
	UIElement _whitespace = new(new(0,0,1,0.01f));
	List<UIElement> _resultText = new();
	TextBox? _waitingForModel;
	List<string> _sentence = new();
	List<VoiceCommands.OutputAction> _actions = new();
	VoiceCommands _commandsState = new();
	int _cursorPosition;
	int _cursorLength;
	bool _cursorAnchorLeft;
	TextCursor _cursorRenderer = new();

	public TranscriberMenu(ControllerListener owner)
	{
		if(ParakeetListener.LoadState != ParakeetListener.ListenerState.Ready)
			UIChildren.Add(_waitingForModel = new TextBox("Waiting for transcriber to load...", Color4.White, Color4.Black){Scale = 1});

		UIChildren.Add(new ColorRectangle(new(0, .5f, 1, 1), new(0, 0, 0, .5f)));
		
		_wordsHolder.Layout.Value = new LinearArrangedLayout
		{
			ChildAlignment = Alignment.Max,
			IsLayoutHorizontal = true,
			StartAtMax = false,
			Wrap = true
		};
		UIChildren.Add(_wordsHolder);
		if(ParakeetListener.LoadState == ParakeetListener.ListenerState.Ready)
			_wordsHolder.UIChildren.Add(_cursorRenderer);

		SetControllerMenus(false, false, false);

		void SetControllerMenus(bool keyboard, bool swap, bool append)
		{
			owner.SetMenu(new(owner, [
				new("Listen", a => {
					ParakeetListener.StopListen();
				}, a => {
					ParakeetListener.StartListen();
				}),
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
				new("Swap", a => SetControllerMenus(keyboard, !swap, append))
			], Menus.MainMenuShapeLow), 
			keyboard ? 
			new(owner, Menus.AlphabetKeyboard(false, swap, c => {}, new("Close menu", a => a.ClearMenus())), Menus.AuxMenuShapeLow) : 
			new(owner, [new("Close menu", a => a.ClearMenus())], Menus.AuxMenuShapeLow));
		}
	}

	void ClearMenus()
	{
		_cursorPosition = 0;
		_cursorLength = 0;
		_sentence.Clear();
		_actions.Clear();
		_whitespace.Remove();
		_cursorRenderer.Remove();
		foreach(var obj in _resultText) obj.Destroy();
		_resultText.Clear();

		// I love juggling
		var layout = _wordsHolder.Layout.Value;
		layout!.Remove();
		_wordsHolder.Destroy();
		UIChildren.Add(_wordsHolder = new());
		_wordsHolder.Layout.Value = layout;
		_wordsHolder.UIChildren.Add(_cursorRenderer);
	}

	[OnFrameUpdate]
	void Update(FrameUpdateArgs args)
	{
		if(ParakeetListener.LoadState != ParakeetListener.ListenerState.Ready)
		{
			_waitingForModel?.Text = ParakeetListener.LoadState switch
			{
				ParakeetListener.ListenerState.WaitingPython => "Waiting for python to load...",
				ParakeetListener.ListenerState.WaitingModel => "Waiting for model to load... (may take a while on first use)",
				ParakeetListener.ListenerState.ErrorPython => "Python error! Make sure python 3.10 or above is installed",
				ParakeetListener.ListenerState.ErrorModel => "Model error! Make sure onnx_asr is installed",
				_ => "Well, something went wrong",
			};
			return;
		}

		if (_waitingForModel is not null)
		{
			_wordsHolder.UIChildren.Add(_cursorRenderer);
			_waitingForModel.Destroy();
			_waitingForModel = null;
		}
		
		if(!ParakeetListener.VoiceOutput.TryDequeue(out var t))
			return;
		
		ParseSentence(t);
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

		_cursorRenderer.Remove();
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
			b.BackgroundColor = new Color4<Hsva>((indexStackChange[sentenceCurrentStack].Item2 + 2)*float.Sqrt(.035f) % 1, 1, 1, .5f).ToRgba();

			if (i >= _cursorPosition && i < _cursorLength + _cursorPosition && _cursorLength != 0)
			{
				if (b.UIChildren.Count != 0) continue;
				b.UIChildren.Add(new ColorRectangle(new(0,-.2f,1,1.2f), new(.5f, .7f, .9f, .5f)));
			}
			else b.UIChildren.FirstOfType<ColorRectangle>()?.Destroy();
		}

		if (_cursorLength == 0)
		{
			var words = _wordsHolder.UIChildren;
			if (_cursorPosition >= words.Count)
				_wordsHolder.UIChildren.Add(_cursorRenderer);
			else words[int.Clamp(_cursorPosition, 0, words.Count-1)].UIChildren.Add(_cursorRenderer);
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
		bool shiftHeld = joy.IsButtonDown((int)ButtonMap.Left);
		int controlHeld = joy.IsButtonDown((int)ButtonMap.Top) ? 5 : 1;
		if (joy.IsButtonPressed((int)ButtonMap.DpadL))
		{
			MoveCursor(-controlHeld, shiftHeld);
			UpdateDisplay();
			return;
		}
		if (joy.IsButtonPressed((int)ButtonMap.DpadR))
		{
			MoveCursor(controlHeld, shiftHeld);
			UpdateDisplay();
			return;
		}
	}

	void MoveCursor(int moveBy, bool shiftHeld)
	{
		if (moveBy == 0) return;
		if (shiftHeld)
		{
			if (_cursorLength == 0)
				_cursorAnchorLeft = moveBy > 0;

			if (_cursorAnchorLeft)
			{
				_cursorLength += moveBy;
			}
			else
			{
				_cursorLength -= moveBy;
				_cursorPosition += moveBy;
			}
			int selectionOverflow = _cursorPosition + _cursorLength - _sentence.Count;
			if (selectionOverflow > 0)
				_cursorLength -= selectionOverflow;
			if (_cursorLength < 0)
			{
				_cursorAnchorLeft = !_cursorAnchorLeft;
				_cursorPosition += _cursorLength;
				_cursorLength = int.Abs(_cursorLength);
			}
			if (_cursorPosition < 0)
			{
				_cursorLength += _cursorPosition;
				_cursorPosition = 0;
			}
			return;
		}

		if (_cursorLength > 0)
		{
			if (moveBy > 0)
				_cursorPosition += _cursorLength;
			_cursorLength = 0;
			return;
		}

		_cursorPosition += moveBy;
		_cursorPosition = int.Clamp(_cursorPosition, 0, _sentence.Count);
	}

	void TypeOnCursor(string text)
	{
		if (_cursorLength > 0)
		{
			_sentence.RemoveRange(_cursorPosition, _cursorLength);
			_cursorLength = 0;
		}

		_sentence.Insert(_cursorPosition, text);
		_cursorPosition++;
	}

	void ParseSentence(string text)
	{
		var words = text.Split([' ', '-'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
		foreach(var word in words)
		{
			var trueWord = RemovePunct(word.ToLower());
			if(string.IsNullOrEmpty(trueWord)) continue;

			TypeOnCursor(trueWord);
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

	private class TextCursor : UIElement
	{
		float _time;
		ColorRectangle _colour;
		
		public TextCursor() : base(new (0,0,0,1))
		{
			UIChildren.Add(_colour = new(){Color = Menus.ForegrEnabled});
		}

		[OnFrameUpdate]
		void Update(FrameUpdateArgs args)
		{
			const float BlinkTime = 0.25f;

			_time += args.DeltaTime;
			if (_time > BlinkTime)
			{
				_time = 0;
				_colour.Color = _colour.Color == Menus.ForegrEnabled ? Menus.BackgrEnabled : Menus.ForegrEnabled;
			}
		}

		[OnRegister]
		void Register()
		{
			LocalShape = new (0,0,0,1);
		}
		
		protected override UIElementSize GetSizeConstraints() => new(Alignment.Max, Alignment.Min, 2, 16, 2, 16);
	}
}
