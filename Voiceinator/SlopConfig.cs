
using System;
using System.CodeDom.Compiler;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using SlopperEngine.Core;

namespace Voiceinator;

public static class SlopConfig
{
	/// <summary>
	/// parses the asset and returns a new slop config node based on it. 
	/// if the asset doesnt exist, or the file this empty, it will return an empty node
	/// </summary>
	public static Node Parse (Asset asset)
	{
		if (!asset.AssetExists || !asset.CanRead) return new ();

		const int FindName = 0;
		const int ParseName = 1;
		const int FindScope = 2;
		const int FindValue = 3;
		const int ParseValue = 4;

		Stack<Node> nodeStack = new ([new ()]);
		int mode = FindName;
		string currentName = "";
		StringBuilder currentValue = new ();
		foreach (var line in asset.ReadAllLines())
		{
			int start = 0;
			int end = 0;
			bool previousWasBackslash = false;
			for (int i = 0; i < line.Length; i++)
			{
				char c = line [i];
				switch (mode)
				{
					case FindName:
					if (char.IsWhiteSpace (c)) break;
					if (c == '}')
						goto case FindScope;
					if (c == '/' && i < line.Length -1 && line [i+1] == '/') goto StopReadingLine;
					start = i;
					end = i;
					mode = ParseName;
					break;

					case ParseName:
					if (char.IsWhiteSpace (c)) break;
					if (c == '{' || c == '=')
					{
						nameParsed ();
						goto case FindScope;
					} 
					end = i;
					break;

					case FindScope:
					if (c == '}')
					{
						mode = FindName;
						var node = nodeStack.Pop ();
						if (nodeStack.Count == 0) nodeStack.Push (node);
						break;
					}
					if (c == '{')
					{
						mode = FindName;
						var newNode = new Node ();
						nodeStack.Peek ().TrySet(currentName, new (newNode));
						nodeStack.Push(newNode);
						break;
					}
					if (c == '=')
					{
						mode = FindValue;
						start = 0;
						end = 0;
					}
					break;

					case FindValue:
					if (char.IsWhiteSpace (c)) break;
					currentValue.Clear ();
					mode = ParseValue;
					goto case ParseValue;

					case ParseValue:
					if (c == '\\')
					{
						if (!previousWasBackslash)
						{
							previousWasBackslash = true;
							break;
						}
					}
					currentValue.Append (c);
					previousWasBackslash = false;
					break;
				}
			}

			switch (mode)
			{
				// what happens at the end of a line?
				case ParseName:
				nameParsed ();
				break;

				case FindValue:
				nodeStack.Peek ().TrySet(currentName, new (""));
				mode = FindName;
				break;

				case ParseValue:
				if (previousWasBackslash)
				{
					currentValue.AppendLine ();
					break;
				}
				mode = FindName;
				nodeStack.Peek ().TrySet(currentName, new (currentValue.ToString()));
				currentValue.Clear();
				break;
			}

			StopReadingLine:continue;

			void nameParsed ()
			{
				currentName = line.Substring (start, end - start + 1);
				mode = FindScope;
			}
		}
		
		Node res = nodeStack.Peek ();
		if (currentValue.Length > 0) 
			res.TrySet(currentName, new (currentValue.ToString()));
		while (nodeStack.TryPop (out var node))
			res = node;
		return res;
	}

	public static bool Write (Asset asset, Node config)
	{
		if (!asset.AssetExists || !asset.CanWrite) return false;
		using var stream = asset.GetStream ();
		using var output = new StreamWriter (stream);
		using var writer = new IndentedTextWriter (output);

		WriteNode (config);
		return true;

		void WriteNode (Node node)
		{
			foreach (var pair in node.Order(new PairComparer ()))
			{
				writer.Write(pair.Key);
				if (pair.Value.IsNode)
				{
					writer.WriteLine ();
					writer.WriteLine ('{');
					writer.Indent += 1;
					pair.Value.TryGetAsNode (out var node2);
					WriteNode (node2!);
					writer.Indent -= 1;
					writer.WriteLine ('}');
				}
				else
				{
					int indent = writer.Indent;
					writer.Indent = 0;

					writer.Write (" = ");
					pair.Value.TryGetAsString (out var text);
					if (text!.Length == 0)
					{
						writer.WriteLine ();
						writer.Indent = indent;
						continue;
					}
					if (char.IsWhiteSpace(text [0])) writer.Write('\\');
					var lines = text.Split(["\n\r", "\r\n", "\n", "\r"], StringSplitOptions.None);
					for(int i = 0; i < lines.Length; i ++)
					{
						writer.Write (lines [i].Replace("\\", "\\\\"));
						if (i != lines.Length-1) 
							writer.WriteLine ("\\");
						else writer.WriteLine ();
					}

					writer.Indent = indent;
				}
			}
		}
	}

	struct PairComparer : IComparer<KeyValuePair<string, Field>>
	{
		public int Compare(KeyValuePair<string, Field> x, KeyValuePair<string, Field> y)
		{
			return StringComparer.InvariantCulture.Compare(x.Key, y.Key);
		}
	}

	public sealed class Node : IEnumerable<KeyValuePair<string, Field>>
	{
		private Dictionary<string, Field> _values = new ();

		public IEnumerator<KeyValuePair<string, Field>> GetEnumerator() => _values.GetEnumerator();

		/// <summary>
		/// Gets a named field as a string
		/// </summary>
		/// <returns>False if name wasnt found or if the field was a node</returns>
		public bool TryGetString (string name, [NotNullWhen(true)] out string? value)
		{
			value = null;
			if (! TryGetField (name, out var val)) return false;
			if (val.GetValueOrDefault ().TryGetAsString (out value)) return true;
			return false;
		}

		/// <summary>
		/// Gets a named field as a node
		/// </summary>
		/// <returns>False if name wasnt found or if the field was a string</returns>
		public bool TryGetNode (string name, [NotNullWhen(true)] out Node? value)
		{
			value = null;
			if (! TryGetField (name, out var val)) return false;
			if (val.GetValueOrDefault ().TryGetAsNode (out value)) return true;
			return false;
		}

		/// <summary>
		/// returns false if name wasnt found
		/// </summary>
		public bool TryGetField (string name, [NotNullWhen(true)]out Field? value)
		{
			value = default;
			var path = name.Split('.', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries);
			if (path.Length == 0) return false;
			
			value = new (this);
			foreach (var n in path)
			{
				if (value.Value.TryGetAsNode (out Node? node) && node._values.TryGetValue (n, out Field val))
				{
					value = val;
					continue;
				}
				return false;
			}
			return true;
		}

		/// <summary>
		/// returns false if name contains { or } or = or \n or name is empty string or any part of the name starts //
		/// </summary>
		public bool TrySet(string name, Field value)
		{
			if (name.Contains ('{') || name.Contains ('}') || name.Contains ('=') || name.Contains ('\n')) return false;

			var path = name.Split('.', System.StringSplitOptions.RemoveEmptyEntries | System.StringSplitOptions.TrimEntries);
			if (path.Length == 0) return false;

			Node from = this;
			for(int i = 0; i < path.Length - 1; i ++)
			{
				if (path [i].StartsWith ("//")) return false;
				if (from._values.TryGetValue (path [i], out Field val) && val.TryGetAsNode (out Node? node))
				{
					from = node;
					continue;
				}

				Node newNode = new ();
				from._values [path [i]] = new (newNode);
				from = newNode;
			}
			from._values [path [^1]] = value;
			return true;
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}
	}

	public readonly record struct Field
	{
		private readonly object _value;
		public readonly bool IsNode;

		public Field (string value)
		{
			_value = value;
			IsNode = false;
		}

		public Field (Node value) 
		{
			_value = value;
			IsNode = true;
		}

		public bool TryGetAsString ([NotNullWhen(true)]out string? value)
		{
			value = IsNode ? null : Unsafe.As<string> (_value);
			return !IsNode && _value is not null;
		}
		public bool TryGetAsNode ([NotNullWhen(true)]out Node? value)
		{
			value = IsNode ? Unsafe.As<Node> (_value) : null;
			return IsNode && _value is not null;
		}
	}
}
