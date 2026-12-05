using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using System.Threading;

namespace Voiceinator;

public class VoiceCommands
{
	public static readonly string[] AutoAliases = ["map", "maps", "mapped"];
	//static readonly string[] _autoAliases = ["auto", "otto", "arno", "aldo", "alto", "glyph", "lif", "goliath", "bliff", "caliph", "goliph", "golif"];
	static readonly string[] _popAliases = ["pop", "bob", "bop", "pot"];
	static readonly ReadOnlyDictionary<string, Command> _allCommands;
	static VoiceCommands()
	{
		Dictionary<string, Command> commands = new();
		foreach(var word in _popAliases)
			commands.Add(word, (owner, args, output, forceEnd) => throw new Exception($"{word} may not be read from allCommands!"));

		OutputAction noSpace = new(OutputAction.ActType.NoSpace);

		addPunct(["period"], ".");
		addPunct(["ellipsies", "ellipses", "ellipsis"], "...");
		addPunct(["dot", "axis", "access", "dots", "point"], ".", false, false);
		addPunct(["comma", "come", "coma", "con", "karma", "kama"], ",");
		addPunct(["exclamation", "exclaim", "exclaimed", "yell", "yelled", "yellow", "loud", "allowed", "louder", "aloud"], "!");
		addPunct(["question"], "?");
		addPunct(["semicolon"], ";");
		addPunct(["colon"], ":");

		addPunct(["and"], "&", true, true);
		addPunct(["at"], "@", false, false);
		addPunct(["backslash"], "\\", false, false);
		addPunct(["apostrophe"], "'", false, false);
		addPunct(["hat"], "^", false, false);
		addPunct(["pound", "hashtag"], "#", false, false);
		addPunct(["percent"], "%", false, false);
		addPunct(["dollar"], "$", false, false);
		addPunct(["tilda", "tilde"], "~", false, false);
		addPunct(["underscore"], "_", false, false);
		addPunct(["pipe"], "|", false, false);

		addPunct(["equals"], "=", true, true);
		addPunct(["larger", "greater", "grader"], ">", true, true);
		addPunct(["smaller", "lesser"], "<", true, true);
		addPunct(["plus"], "+", true, true);
		addPunct(["minus", "miners"], "-", true, true);
		addPunct(["slash", "divide"], "/", true, true);
		addPunct(["multiply", "times"], "*", true, true);
		addPunct(["quote", "quotes", "quoth", "quilt"], "\"", true, false);
		addPunct(["unquote"], "\"");
		addPunct(["constant"], "const", true, true);
		addPunct(["space"], " ", false, false);
		addComm(["nospace", "no"],  (owner, args, output, forceEnd) => 
		{
			output.Add(noSpace);
			return true;
		});
		addComm(["line", "white"],  (owner, args, output, forceEnd) => 
		{
			output.Add(new(OutputAction.ActType.NewLine));
			output.Add(noSpace);
			return true;
		});
		addComm(["send", "sand", "enter", "entry", "enterprise", "entered"], (owner, args, output, forceEnd) => 
		{
			output.Add(new(OutputAction.ActType.PressEnter));
			output.Add(noSpace);
			return true;
		});
		addComm(["scope"], (owner, args, output, forceEnd) => 
		{
			output.Add(new("{"));
			output.Add(new(OutputAction.ActType.PressEnter));
			output.Add(noSpace);
			return true;
		});
		addComm(["paste", "haste"],  (owner, args, output, forceEnd) => 
		{
			output.Add(new(SimulatedInput.Keycodes.Control, false)); 
			output.Add(new(SimulatedInput.Keycodes.A+21, false)); 
			output.Add(new(SimulatedInput.Keycodes.A+21, true)); 
			output.Add(new(SimulatedInput.Keycodes.Control, true)); 
			output.Add(noSpace);
			return true;
		});
		
		addComm(["spell", "spill", "spelled"], (owner, args, output, forceEnd) => 
		{
			if(args.Count == 1) owner._suppressFormat = true;
			if(!forceEnd) return false;

			string res = "";
			for(int i = 1; i < args.Count; i++)
			{
				var w = args[i];
				if (w.AsUnicode == "space")
				{
					addRes();
					continue;
				}
				if(w.Type == OutputAction.ActType.Word)
				{
					res += spellingFirstCharacter(w.AsUnicode!);
					continue;
				}
				addRes();
				output.Add(w);
			}
			addRes();
			owner._suppressFormat = false;
			return true;

			void addRes()
			{
				if(res.Length == 0) return;
				var suppress = owner._suppressFormat;
				owner._suppressFormat = false;
				owner.AddWordFormatted(output, res);
				res = "";
				owner._suppressFormat = suppress;
			}
		});
		addComm (["loop"],  (owner, args, output, forceEnd) => 
		{
			if(!forceEnd) return false;
			output.Add(new("for(int i = 0; i < "));
			output.Add(noSpace);
			owner._formatFirstWord = true;
			for(int i = 1; i < args.Count; i++)
			{
				var w = args[i];
				output.Add(w);
			}
			output.Add(noSpace);
			output.Add(new("; i++)"));
			return true;
		});
		addComm (["number"],  (owner, args, output, forceEnd) =>
		{
			if (args.Count == 1) 
			{
				owner._suppressFormat = true;
				return false;
			}
			TextToNumber converter = default;
			for(int i = 1; i < args.Count; i++)
			{
				var w = args[i];
				switch (converter.AddWord(w.AsUnicode))
				{
					case TextToNumber.OutputState.Unavailable:continue;
					case TextToNumber.OutputState.Available:continue;
					case TextToNumber.OutputState.RequiredConnectNext:
					case TextToNumber.OutputState.NumberFinished:
					case TextToNumber.OutputState.NumberFinishedRetryInput:
					case TextToNumber.OutputState.NumberFinishedInputInvalid:
					owner._suppressFormat = false;
					return true;
				}
			}
			return false;
		});

		addFormat(["flat", "default", "normal"], "flat case", null);
		addFormat(["upper", "ucker", "caps"], "UPPER CASE", (w, first) => (w.ToUpper(), false));
		addFormat(["title"], "Title Case", (w, first) => 
		{
			string res = w.Substring(0,1).ToUpper();
			if(w.Length > 1) res += w.Substring(1);
			return (res, false);
		});
		addFormat(["sentence"], "Sentence case", (w, first) => 
		{
			if (w == "i") return ("I", false);
			if (!first) return (w, false);
			string res = w.Substring(0,1).ToUpper();
			if(w.Length > 1) res += w.Substring(1);
			return (res, false);
		});

		addFormat(["pascal", "paschal", "public"], "PascalCase", (w, first) => 
		{
			string res = w.Substring(0,1).ToUpper();
			if(w.Length > 1) res += w.Substring(1);
			return (res, !first);
		});

		addFormat(["camel", "protected", "local"], "camelCase", (w, first) => 
		{
			if (first) 
				return (w, false);
			string res = w.Substring(0,1).ToUpper();
			if(w.Length > 1) res += w.Substring(1);
			return (res, true);
		});
		
		addFormat(["private"], "_underscoreCase", (w, first) => 
		{
			if (first) 
				return ('_'+w, false);
			string res = w.Substring(0,1).ToUpper();
			if(w.Length > 1) res += w.Substring(1);
			return (res, true);
		});
		
		addFormat(["snake"], "snake_case", (w, first) => 
		{
			if (first) return (w, false);
			return ('_'+w, true);
		});

		addSurround(["act", "play"], 
			[new("*"), noSpace],[noSpace, new("*")]);
		addSurround(["string", "stream"], 
			[new("\""), noSpace],[noSpace, new("\"")]);
		addSurround(["character"], 
			[new("'"), noSpace],[noSpace, new("'")]);
		addSurround(["code"], 
			[new("`"), noSpace],[noSpace, new("`")]);
		addSurround(["spoiler"], 
			[new("||"), noSpace],[noSpace, new("||")]);
		addSurround(["parentheses", "parenthesis"], 
			[new("("), noSpace],[noSpace, new(")")]);
		addSurround(["call"], 
			[noSpace, new("("), noSpace],[noSpace, new(")")]);
		addSurround(["if"], 
			[new("if("), noSpace],[noSpace, new(")")]);
		addSurround(["brackets"], 
			[new("{"), noSpace],[noSpace, new("}")]);
		addSurround(["index"], 
			[noSpace, new("["), noSpace],[noSpace, new("]")]);
		addSurround(["generic"], 
			[noSpace, new("<"), noSpace],[noSpace, new(">")]);

		_allCommands = commands.AsReadOnly();

		void addComm(string[] aliases, Command comm)
		{
			foreach(var s in aliases)
			commands.Add(s, comm);
		}

		void addSurround (string[] aliases, OutputAction[] before, OutputAction[] after)
		{
			addComm(aliases, (owner, args, output, forceEnd) =>
			{
				if(!forceEnd)
					return false;

				foreach (var word in before) output.Add (word);
				for (int i = 1; i < args.Count; i++) output.Add (args[i]);
				foreach (var word in after) output.Add (word);

				return true;
			});
		}

		void addFormat(string[] aliases, string name, TextFormat? format)
		{
			addComm(aliases, (owner, args, output, forceEnd) =>
			{
				owner.CurrentFormatName = name;
				owner._currentFormat = format;
				owner._formatFirstWord = true;
				owner._suppressFormat = false;

				return true;
			});
		}

		void addPunct(string[] names, string form, bool spaceBefore = false, bool spaceAfter = true)
		{
			foreach(var name in names)
				commands.Add(name, (owner, args, output, forceEnd) =>
				{
					foreach(var word in args)
					{
						if(word.AsUnicode != name)
							output.Add(word);
						else
						{
							if(!spaceBefore) output.Add(noSpace);
							output.Add(new(form));
							if(!spaceAfter) output.Add(noSpace);
						}
					}
					return true;
				});
		}

		string spellingFirstCharacter(string word)
		{
			if(word.Length < 1) return "";
			string result = word.ToLower() switch
			{
				"see" => "c",
				"sea" => "c",
				"eye" => "i",
				"jay" => "j",
				"okay"=> "k",
				"and" => "n",
				"oh" => "o",
				"are" => "r",
				"or" => "r",
				"you" => "u",
				"why" => "y",
				"zee" => "z",

				"comma" => ",",
				"dot" => ".",
				"point" => ".",
				"points" => ".",
				"at" => "@",
				"minus" => "-",
				"dash" => "-",
				"plus" => "+",
				"slash" => "/",

				"zero" => "0",
				"one" => "1",
				"two" => "2",
				"to" => "2",
				"three" => "3",
				"free" => "3",
				"four" => "4",
				"five" => "5",
				"six" => "6",
				"seven" => "7",
				"eight" => "8",
				"nine" => "9",
				"ten" => "10",

				"eleven" => "11",
				"twelve" => "12",
				"thirteen" => "13",
				"fourteen" => "14",
				"fifteen" => "15",
				"sixteen" => "16",
				"seventeen" => "17",
				"eighteen" => "18",
				"nineteen" => "19",
				"twenty" => "20",
				_ => word,
			};
			return char.IsUpper(word[0]) ? result.ToUpper() : result; 
		} 
	}

	static Command GetCommand(string name)
	{
		if(_allCommands.TryGetValue(name, out Command? val)) return val;
		System.Console.WriteLine($"unknown command '{name}'");
		return (owner, args, output, forceEnd) =>
		{
			foreach(var c in args)
				output.Add(c);
			return true;
		};
	}

	public static void RunCommands(List<OutputAction> commands)
	{
		bool addSpace = false;
		foreach(var act in commands)
		{
			switch(act.Type)
			{
				case OutputAction.ActType.Word:
				if(addSpace)
					SimulatedInput.SendString(" ");
				SimulatedInput.SendString(act.AsUnicode!);
				addSpace = true;
				break;

				case OutputAction.ActType.Keycode:
				if(act.RaiseKey)
					SimulatedInput.ReleaseKeystroke(act.AsKeycode);
				else SimulatedInput.StartKeystroke(act.AsKeycode);
				Thread.Sleep(33);
				break;

				case OutputAction.ActType.NoSpace:
				addSpace = false;
				break;

				case OutputAction.ActType.NewLine:
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Shift);
				Thread.Sleep(33);
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Enter);
				Thread.Sleep(33);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Enter);
				Thread.Sleep(33);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Shift);
				Thread.Sleep(33);
				break;

				case OutputAction.ActType.PressEnter:
				SimulatedInput.StartKeystroke(SimulatedInput.Keycodes.Enter);
				Thread.Sleep(33);
				SimulatedInput.ReleaseKeystroke(SimulatedInput.Keycodes.Enter);
				Thread.Sleep(33);
				break;
			}
		}
	}

	public static string CommandsToString(List<OutputAction> commands)
	{
		StringBuilder res = new();
		bool addSpace = false;
		foreach(var act in commands)
		{
			switch(act.Type)
			{
				case OutputAction.ActType.Word:
				if(addSpace)
					res.Append(' ');
				res.Append(act.AsUnicode!);
				addSpace = true;
				break;

				case OutputAction.ActType.Keycode:
				res.Append($"[{(act.RaiseKey ? "raise" : "press")} {SimulatedInput.KeycodeToString(act.AsKeycode)}]");
				break;

				case OutputAction.ActType.NoSpace:
				addSpace = false;
				break;

				case OutputAction.ActType.NewLine:
				res.AppendLine();
				res.AppendLine("[new line]");
				break;

				case OutputAction.ActType.PressEnter:
				res.AppendLine();
				res.AppendLine("[press enter]");
				break;
			}
		}
		return res.ToString();
	}

	public int CommandStackSize => _commandStack.Count;
	public string CurrentFormatName {get; private set;} = "flat case";
	Stack<List<OutputAction>> _commandStack = new();
	TextFormat? _currentFormat = null;
	bool _formatFirstWord = true;
	bool _suppressFormat = false;

	public void NextWord(string word, List<OutputAction> outputs)
	{
		bool inCommand = _commandStack.Count > 0;
		var args = outputs;
		var output = outputs;
		if(inCommand)
		{
			args = _commandStack.Pop();
			if(_commandStack.Count > 0)
				output = _commandStack.Peek();
			_commandStack.Push(args);
		}

		if(AutoAliases.Contains(word))
		{
			if(args.Count == 0 && inCommand) // command is "auto auto"
			{
				_commandStack.TryPop(out _);
				args = output;
				addWord();
				return;
			}
			_commandStack.Push(new());
			return;
		}
		if(inCommand && _popAliases.Contains(word) && args.Count == 0)
		{
			_commandStack.Pop();
			if(_commandStack.Count > 0)
			{
				args = _commandStack.Pop();
				if(_commandStack.Count > 0)
					output = _commandStack.Peek();
				else output = outputs;
				RunCommand(args, output, true);
			}
			return;
		}
		addWord();

		if(inCommand && RunCommand(args, output, false))
			_commandStack.Pop();

		void addWord()
		{
			if (word.Length == 0) return;

			if(inCommand && args.Count == 0) // dont format if first argument of command
				args.Add(new(word));
			else AddWordFormatted(args, word);
		}
	}
	void AddWordFormatted(List<OutputAction> args, string word)
	{
		if(_currentFormat == null || _suppressFormat)
		{
			args.Add(new(word));
			return;
		}

		var (transformedWord, connectToPrevious) = _currentFormat(word, _formatFirstWord);
		_formatFirstWord = false;
		if (transformedWord.Length == 0) return;

		if (connectToPrevious) 
			args.Add(new (OutputAction.ActType.NoSpace));
		args.Add(new(transformedWord));
	}

	public void WordsRanOut(List<OutputAction> outputs)
	{
		while(_commandStack.Count > 0)
		{
			var args = _commandStack.Pop();
			var outp = _commandStack.Count > 0 ? _commandStack.Peek() : outputs;
			RunCommand(args, outp, true);
		}
		_commandStack.Clear(); // Just making sure
		CurrentFormatName = "flat case";
		_currentFormat = null;
		_formatFirstWord = true;
		_suppressFormat = false;
	}

	bool RunCommand(List<OutputAction> args, List<OutputAction> output, bool forceEnd)
	{
		foreach(var o in args)
		{
			if(o.Type != OutputAction.ActType.Word) continue;
			return GetCommand(o.AsUnicode!).Invoke(this, args, output, forceEnd);
		}
		return false; // This should not happen
	}

	public record struct OutputAction
	{
		public readonly string? AsUnicode;
		public readonly SimulatedInput.Keycodes AsKeycode;
		public readonly bool RaiseKey;
		public readonly ActType Type;

		public OutputAction(ActType over)
		{
			Type = over;
		}
		public OutputAction(string unicode)
		{
			AsUnicode = unicode;
			Type = ActType.Word;
		}
		public OutputAction(SimulatedInput.Keycodes keycode, bool raise)
		{
			AsKeycode = keycode;
			RaiseKey = raise;
			Type = ActType.Keycode;
		}

		public enum ActType
		{
			Word,
			Keycode,
			NoSpace,
			NewLine,
			PressEnter,
		}
	}
	
	public delegate bool Command(VoiceCommands owner, List<OutputAction> inputs, List<OutputAction> output, bool forceEnded);
	public delegate (string transformedWord, bool connectToPrevious) TextFormat(string word, bool isFirstWord);
}
