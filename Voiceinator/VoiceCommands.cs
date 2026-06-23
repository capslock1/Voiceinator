using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text;
using System.Threading;

namespace Voiceinator;

public class VoiceCommands
{
	static readonly string[] autoAliases = ["auto", "otto", "arno", "aldo", "alto", "glyph"];
	static readonly ReadOnlyDictionary<string, Command> allCommands;
	static VoiceCommands()
	{
		Dictionary<string, Command> commands = new();

		addPunct(["period"], ".");
		addPunct(["comma", "come", "con", "karma"], ",");
		addPunct(["exclamation", "exclaim", "exclaimed", "yell", "yelled"], "!");
		addPunct(["question"], "?");
		addPunct(["semicolon"], ";");
		addPunct(["colon"], ":");
		addPunct(["quote", "quotes", "quoth", "quilt"], "\"", false);
		addPunct(["unquote"], "\"");
		addComm(["whiteline", "enter", "white"], (owner, args, output, forceEnd) => 
		{
			output.Add(new(SimulatedInput.Keycodes.Shift, false)); 
			output.Add(new(SimulatedInput.Keycodes.Enter, false)); 
			output.Add(new(SimulatedInput.Keycodes.Enter, true)); 
			output.Add(new(SimulatedInput.Keycodes.Shift, true)); 
			return true;});
		addComm(["send", "sand"], (owner, args, output, forceEnd) => 
		{
			output.Add(new(SimulatedInput.Keycodes.Enter, false)); 
			output.Add(new(SimulatedInput.Keycodes.Enter, true)); 
			return true;});
		commands.Add("pop", (owner, args, output, forceEnd) => throw new Exception("pop may not be read from allCommands!"));
		string[] formatAliases = ["caps", "capitals", "format"];
		addComm(formatAliases, (owner, args, output, forceEnd) =>
		{
			if(!forceEnd)
				return false;
			
			int format = 0; // i am not making an entire enum for this
			bool firstWordSkipped = false;
			foreach(var arg in args)
			{
				if(arg.Type != OutputAction.ActType.Word)
				{
					output.Add(arg);
					continue;
				}
				
				switch(format)
				{
					default:
					switch(arg.AsUnicode)
					{
						default:
						if(firstWordSkipped)
							output.Add(arg);
						else firstWordSkipped = true;
						break;
						case "fool":
						case "full":
						case "upper":
						format = 1;
						break;
						case "title":
						format = 2;
						break;
					}
					break;
					case 1: // uppercase
					output.Add(new(arg.AsUnicode.ToUpper()));
					break;
					case 2: // title
					output.Add(new(arg.AsUnicode.Substring(0,1).ToUpper()));
					if(arg.AsUnicode.Length > 1)
					{
						output.Add(new(OutputAction.ActType.NoSpace));
						output.Add(new(arg.AsUnicode.Substring(1)));
					}
					break;
				}
			}

			return true;
		});
		
		allCommands = commands.AsReadOnly();

		void addComm(string[] aliases, Command comm)
		{
			foreach(var s in aliases)
			commands.Add(s, comm);
		}

		void addPunct(string[] names, string form, bool before = true)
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
							if(before) output.Add(new(OutputAction.ActType.NoSpace));
							output.Add(new(form));
							if(!before) output.Add(new(OutputAction.ActType.NoSpace));
						}
					}
					return true;
				});
		}
	}

	static Command GetCommand(string name)
	{
		if(allCommands.TryGetValue(name, out Command? val)) return val;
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
					SimulatedInput.StartKeystroke(act.AsKeycode);
				else SimulatedInput.ReleaseKeystroke(act.AsKeycode);
				Thread.Sleep(1);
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


	Stack<List<OutputAction>> commandStack = new();

	public void NextWord(string word, List<OutputAction> outputs)
	{
		bool inCommand = commandStack.Count > 0;
		var args = outputs;
		var output = outputs;
		if(inCommand)
		{
			args = commandStack.Pop();
			if(commandStack.Count > 0)
				output = commandStack.Peek();
			commandStack.Push(args);
		}

		if(autoAliases.Contains(word))
		{
			if(args.Count == 0 && inCommand)
			{
				commandStack.TryPop(out _);
				output.Add(new(word));
				return;
			}
			commandStack.Push(new());
			return;
		}
		if(args.Count == 0 && word == "pop")
		{
			commandStack.Pop();
			if(commandStack.Count > 0)
			{
				args = commandStack.Pop();
				if(commandStack.Count > 0)
					output = commandStack.Peek();
				else output = outputs;
				RunCommand(args, output, true);
			}
			return;
		}
		args.Add(new(word));

		if(inCommand && RunCommand(args, output, false))
			commandStack.Pop();
	}

	public void WordsRanOut(List<OutputAction> outputs)
	{
		while(commandStack.Count > 0)
		{
			var args = commandStack.Pop();
			var outp = commandStack.Count > 0 ? commandStack.Peek() : outputs;
			RunCommand(args, outp, true);
		}
		commandStack.Clear(); // Just making sure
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
