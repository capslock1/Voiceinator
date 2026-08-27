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

		addPunct(["period"], ".");
		addPunct(["ellipsies", "ellipses"], "...");
		addPunct(["dot", "axis", "access"], ".", false, false);
		addPunct(["comma", "come", "coma", "con", "karma", "kama"], ",");
		addPunct(["exclamation", "exclaim", "exclaimed", "yell", "yelled", "yellow"], "!");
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
		addPunct(["space"], " ", false, false);
		addComm(["nospace"],  (owner, args, output, forceEnd) => 
		{
			output.Add(new(OutputAction.ActType.NoSpace));
			return true;
		});
		addComm(["line", "white"],  (owner, args, output, forceEnd) => 
		{
			output.Add(new(SimulatedInput.Keycodes.Shift, false)); 
			output.Add(new(SimulatedInput.Keycodes.Enter, false)); 
			output.Add(new(SimulatedInput.Keycodes.Enter, true)); 
			output.Add(new(SimulatedInput.Keycodes.Shift, true)); 
			output.Add(new(OutputAction.ActType.NoSpace));
			return true;
		});
		addComm(["send", "sand", "enter", "entry", "enterprise", "entered"], (owner, args, output, forceEnd) => 
		{
			output.Add(new(SimulatedInput.Keycodes.Enter, false)); 
			output.Add(new(SimulatedInput.Keycodes.Enter, true)); 
			output.Add(new(OutputAction.ActType.NoSpace));
			return true;
		});
		addComm(["scope"], (owner, args, output, forceEnd) => 
		{
			output.Add(new("{"));
			output.Add(new(SimulatedInput.Keycodes.Enter, false)); 
			output.Add(new(SimulatedInput.Keycodes.Enter, true)); 
			output.Add(new(OutputAction.ActType.NoSpace));
			return true;
		});
		addComm(["paste", "haste"],  (owner, args, output, forceEnd) => 
		{
			output.Add(new(SimulatedInput.Keycodes.Control, false)); 
			output.Add(new(SimulatedInput.Keycodes.A+21, false)); 
			output.Add(new(SimulatedInput.Keycodes.A+21, true)); 
			output.Add(new(SimulatedInput.Keycodes.Control, true)); 
			output.Add(new(OutputAction.ActType.NoSpace));
			return true;
		});
		
		addFormat(["upper", "ucker", "caps"], (s, o) => o.Add(new(s.ToUpper())));
		addFormat(["title"], (s, output) =>
		{
			output.Add(new(s.Substring(0,1).ToUpper()));
			if(s.Length > 1)
			{
				output.Add(new(OutputAction.ActType.NoSpace));
				output.Add(new(s.Substring(1)));
			}
		});
		addFormat(["concatenate", "concatenates", "connect", "connects"], (s, output) =>
		{
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(s));
		}, (s, output) => output.Add(new(s)));
		addFormat(["spell"], (s, output) =>
		{
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(spellingFirstCharacter(s)));
		}, (s, output) => output.Add(new(spellingFirstCharacter(s))));
		addFormat(["sentence"], (s, output) =>
		{
			output.Add(new(s));
		}, (s, output) =>
		{
			output.Add(new(s.Substring(0,1).ToUpper()));
			if(s.Length > 1)
			{
				output.Add(new(OutputAction.ActType.NoSpace));
				output.Add(new(s.Substring(1)));
			}
		});

		addFormat(["pascal", "paschal", "public"], (s, output) =>
		{
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(s.Substring(0,1).ToUpper()));
			if(s.Length > 1)
			{
				output.Add(new(OutputAction.ActType.NoSpace));
				output.Add(new(s.Substring(1)));
			}
		}, (s, output) =>
		{
			output.Add(new(s.Substring(0,1).ToUpper()));
			if(s.Length > 1)
			{
				output.Add(new(OutputAction.ActType.NoSpace));
				output.Add(new(s.Substring(1)));
			}
		});

		addFormat(["camel", "protected", "local"], (s, output) =>
		{
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(s.Substring(0,1).ToUpper()));
			if(s.Length > 1)
			{
				output.Add(new(OutputAction.ActType.NoSpace));
				output.Add(new(s.Substring(1)));
			}
		}, (s, output) => output.Add(new(s)));
		
		addFormat(["private"], (s, output) =>
		{
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(s.Substring(0,1).ToUpper()));
			if(s.Length > 1)
			{
				output.Add(new(OutputAction.ActType.NoSpace));
				output.Add(new(s.Substring(1)));
			}
		}, (s, output) => output.Add(new("_"+s)));
		
		addFormat(["snake"], (s, output) =>
		{
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new("_"));
			if(s.Length > 1)
			{
				output.Add(new(OutputAction.ActType.NoSpace));
				output.Add(new(s));
			}
		}, (s, output) => output.Add(new(s)));

		addFormat(["act", "play"], 
		(s, output) => output.Add(new(s)), 
		(s, output) => output.Add(new("*"+s)),
		(output, first) => {
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(first?"**":"*"));
			});
		addFormat(["string", "stream"], 
		(s, output) => output.Add(new(s)), 
		(s, output) => output.Add(new("\""+s)),
		(output, first) => {
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(first?"\"\"":"\""));
			});
		addFormat(["code"], 
		(s, output) => output.Add(new(s)), 
		(s, output) => output.Add(new("`"+s)),
		(output, first) => {
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(first?"``":"`"));
			});
		addFormat(["spoiler"], 
		(s, output) => output.Add(new(s)), 
		(s, output) => output.Add(new("||"+s)),
		(output, first) => {
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(first?"|| ||":"||"));
			});
		addFormat(["parentheses", "parenthesis"], 
		(s, output) => output.Add(new(s)), 
		(s, output) => output.Add(new("("+s)),
		(output, first) => {
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(first?"()":")"));
			});
		addFormat(["brackets"], 
		(s, output) => output.Add(new(s)), 
		(s, output) => output.Add(new("{"+s)),
		(output, first) => {
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(first?"{}":"}"));
			});
		addFormat(["index"], 
		(s, output) => output.Add(new(s)), 
		(s, output) => output.Add(new("["+s)),
		(output, first) => {
			output.Add(new(OutputAction.ActType.NoSpace));
			output.Add(new(first?"[]":"]"));
			});

		_allCommands = commands.AsReadOnly();

		void addComm(string[] aliases, Command comm)
		{
			foreach(var s in aliases)
			commands.Add(s, comm);
		}

		void addFormat(string[] aliases, Action<string, List<OutputAction>> onWord, Action<string, List<OutputAction>>? onFirst = null, Action<List<OutputAction>, bool>? onLast = null)
		{
			addComm(aliases, (owner, args, output, forceEnd) =>
			{
				if(!forceEnd)
					return false;

				bool firstWordSkipped = false;
				bool first = true;
				foreach(var arg in args)
				{
					if(arg.Type != OutputAction.ActType.Word)
					{
						output.Add(arg);
						continue;
					}

					if(firstWordSkipped)
					{
						if(onFirst != null && first)
						{
							first = false;
							onFirst(arg.AsUnicode!, output);
						}
						else onWord(arg.AsUnicode!, output);
					}
					else firstWordSkipped = true;
				}
				onLast?.Invoke(output, first);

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
							if(!spaceBefore) output.Add(new(OutputAction.ActType.NoSpace));
							output.Add(new(form));
							if(!spaceAfter) output.Add(new(OutputAction.ActType.NoSpace));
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
				"space" => " ",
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
			}
		}
		return res.ToString();
	}

	public int CommandStackSize => _commandStack.Count;
	Stack<List<OutputAction>> _commandStack = new();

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
			if(args.Count == 0 && inCommand)
			{
				_commandStack.TryPop(out _);
				output.Add(new(word));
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
		args.Add(new(word));

		if(inCommand && RunCommand(args, output, false))
			_commandStack.Pop();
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
		}
	}
	
	public delegate bool Command(VoiceCommands owner, List<OutputAction> inputs, List<OutputAction> output, bool forceEnded);
}
