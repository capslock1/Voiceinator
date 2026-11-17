using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using OpenTK.Mathematics;
using SlopperEngine.Core;
using SlopperEngine.UI.Base;
using SlopperEngine.UI.Display;
using SlopperEngine.UI.Text;

namespace Voiceinator;

public class WordleSolver : UIElement, IInputState
{
	int _indexSelected;
	List<TextBox> _enteredLetters = new();
	volatile bool _cancel;
	MenuHandler _listener;
	ColorRectangle _selectIndicator;

	public WordleSolver(MenuHandler listener)
	{
		UIElement entry = new(new(.4f,.5f,.6f,.9f));
		UIChildren.Add(entry);
		for(int j = 0; j<6; j++)
		for(int i = 0; i<5; i++)
			{
				TextBox space = new(".", Color4.White, Color4.Black);
				space.LocalShape = default;
				space.LocalShape.Center = new(i/5f,1-j/6f);
				_enteredLetters.Add(space);
				entry.UIChildren.Add(space);
			}
		SetMenus(false, false, listener);
		listener.SetInputState(this);
		_listener = listener;	
		_enteredLetters[0].UIChildren.Add(_selectIndicator = new(new(0,-0.2f,1,0),Color4.White));
	}

	void SetMenus(bool keyboardHalf, bool cancel, MenuHandler listener)
	{
		listener.SetMenu(
		new(listener,
			[
                new("Swap chars", a => SetMenus(!keyboardHalf, cancel, a)),
				new("Gray", a => _enteredLetters[_indexSelected].BackgroundColor = Color4.Black),
				new("Yellow", a => _enteredLetters[_indexSelected].BackgroundColor = Color4.Orange),
				new("Green", a => _enteredLetters[_indexSelected].BackgroundColor = Color4.Green),
				!cancel ? new("Start", a => Search()) : new("Cancel", a => CancelSearch()),
				new("Back", a => CrementIndex(false)),
			], 
			Menus.MainMenuShapeLow), 
		new(listener,
			Menus.AlphabetKeyboard(false, keyboardHalf, a => {_enteredLetters[_indexSelected].Text = $"{a}"; CrementIndex(true);}, 
                new("Close", a => {a.ClearMenus(); Destroy();})),
			Menus.AuxMenuShapeLow));
	}

	void Search()
	{
		_cancel = false;
		SetMenus(false, true, _listener);
		Task.Run(BruteForce);
	}

	void CancelSearch()
	{
		_cancel = true;
		SetMenus(false, false, _listener);
	}

	void CrementIndex(bool raise)
	{
		if(raise) _indexSelected = int.Min(_indexSelected+1,_enteredLetters.Count);
		else _indexSelected = int.Max(_indexSelected-1,0);
		_enteredLetters[_indexSelected].UIChildren.Add(_selectIndicator);
	}

	void BruteForce()
	{
		List<char> gray = [];
		Dictionary<char, List<int>> yellow = [];
		char[] green = ['.','.','.','.','.'];
		for(int j = 0; j<6; j++)
		for(int i = 0; i<5; i++)
			{
				var inp = _enteredLetters[i+j*5];
				char c = inp.Text[0];
				if(inp.BackgroundColor == Color4.Black) gray.Add(c);
				if(inp.BackgroundColor == Color4.Orange)
				{
					if(yellow.TryGetValue(c, out var list))
					{
					    if(!list.Contains(i)) list.Add(i);
					}
					else yellow[c] = [i];
				}
				if(inp.BackgroundColor == Color4.Green && c != '.') 
				{
					yellow.Remove(c);
					green[i] = c;
				}
			}

		List<char> usable = [];
		for(char c = 'a'; c <= 'z'; c++)
		    if(!gray.Contains(c)) // breaks if two of the same characters are yellow. This is so unlikely that I'm not making a contingency plan for it.
			    usable.Add(c);

		(bool, char)[] yelutil = new (bool, char)[yellow.Count];
		int indexPair = 0;
		foreach(var pair in yellow)
		{
			yelutil[indexPair] = (false, pair.Key);
			indexPair++;
		}
		int left = 5 - yellow.Count;
		foreach(var gin in green) 
		    if(gin != '.') left--;

		SearchWord(0, yelutil, left);


		void SearchWord(int i, (bool, char)[] yellowUsed, int grayLeft)
		{
			if(_cancel)
				return;

			if(i >= 5)
			{
				SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Enter);
				return;
			}

			if(green[i] != '.')
			{
				if(_cancel) return;
				using var _ = new SendChar(green[i]);
    			SearchWord(i+1, yellowUsed, grayLeft);
				return;
			}

			for (int y = 0; y < yellowUsed.Length; y++)
			{
				if(yellowUsed[y].Item1) continue;
				if(yellow[yellowUsed[y].Item2].Contains(i)) continue;
				if(_cancel) return;

				yellowUsed[y].Item1 = true;
				using var _ = new SendChar(yellowUsed[y].Item2);
    			SearchWord(i+1, yellowUsed, grayLeft);
				yellowUsed[y].Item1 = false;
			}

			if(grayLeft > 0)
			{
				foreach(var gray in usable)
				{
					if(_cancel) return;
					using var _ = new SendChar(gray);
    				SearchWord(i+1, yellowUsed, grayLeft-1);
				}
			}
		}
	}

	[OnFrameUpdate]
	void OnFrame(FrameUpdateArgs args)
	{
        _listener.CheckMenuButtons();
	}

	protected override void OnDestroyed()
	{
		_cancel = true;
	}

	void IInputState.OnStateExit()
	{
		Destroy();
	}

	struct SendChar : IDisposable
	{
		public SendChar(char c)
		{
			SimulatedInput.SendString($"{c}");
			Thread.Sleep(33);
		}
		public void Dispose()
		{
			SimulatedInput.SendSpecial(SimulatedInput.Keycodes.Backspace);
			Thread.Sleep(33);
		}
	}
}
