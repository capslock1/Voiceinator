namespace Voiceinator;

public struct TextToNumber()
{
	const int Unknown = -1;
	const int Negative = -2;
	const int Percent = -3;
	const int Period = -4;

	// shit to worry about:
	//  "two hundred twenty one thousand three hundred twenty one"
	//  "one point seven thousand"
	//  "one point seventy five"
	//  "twenty twenty two"
	//  "twelve thirty"
	long _current = 0;
	long _wholeNumber;
	int _leadingZeroCount;
	InputState _parseState = 0;

	public OutputState AddWord(string? word)
	{
		long num = IsNumber(word);
		if(num == Unknown)
		{
			FinishNumber();
			return OutputState.NumberFinishedInputInvalid;
		}
		if(_parseState == InputState.NoNumber)
		{
			if(num == Negative)
			{
				_parseState = InputState.Negative;
				return OutputState.Unavailable;
			}
			_parseState = InputState.Positive;
		}
		switch (num)
		{
			case Negative:
			FinishNumber();
			return OutputState.NumberFinishedRetryInput;
			case Percent:
			FinishNumber();
			_parseState = _parseState == InputState.Negative ? InputState.NegativePercent : InputState.Percent;
			return OutputState.NumberFinished;
			case Period:
			FinishNumber();
			_parseState = _parseState == InputState.Negative ? InputState.NegativeWithPoint : InputState.WithPoint;
			return OutputState.RequiredConnectNext;
			default:
			if (num > 99){
			
			}
			return OutputState.Available;
		}
	}

	public string GetNumber ()
	{
		FinishNumber();
		var c = this;
		this = default;
		switch (c._parseState)
		{
			default: return "";
			case InputState.Positive: return c._wholeNumber.ToString ();
			case InputState.Negative: return (-c._wholeNumber).ToString ();
			case InputState.Percent: return c._wholeNumber.ToString () + "%";
			case InputState.NegativePercent: return (-c._wholeNumber).ToString () + "%";
			case InputState.WithPoint: 
			_parseState = InputState.StartWritingDecimal;
			return c._wholeNumber.ToString () + ".";
			case InputState.NegativeWithPoint: 
			_parseState = InputState.StartWritingDecimal;
			return (-c._wholeNumber).ToString () + ".";
			case InputState.WritingDecimal: 
			var res = c._wholeNumber.ToString ();
			return c._leadingZeroCount > 0 ? new string(' ', c._leadingZeroCount) + res : res;
		}
	}

	void FinishNumber()
	{
		if (_current == 0) return;
	}

	public enum OutputState
	{
		Unavailable,
		Available,
		RequiredConnectNext,
		NumberFinished,
		NumberFinishedRetryInput,
		NumberFinishedInputInvalid,
	}

	enum InputState
	{
		NoNumber = 0,
		Positive,
		Negative,
		Percent,
		NegativePercent,
		WithPoint,
		NegativeWithPoint,
		StartWritingDecimal,
		WritingDecimal,
	}

	static long IsNumber(string? word) => word switch
	{
		"negative" or "minus" => Negative,
		"percent" => Percent,
		"period" or "dot" or "dots" or "point" => Period,

		"zero" => 0,
		"one" or "a" => 1,
		"two" or "to" => 2,
		"three" or "free" => 3,
		"four" => 4,
		"five" => 5,
		"six" => 6,
		"seven" => 7,
		"eight" => 8,
		"nine" => 9,
		"ten" => 10,
		"eleven" => 11,
		"twelve" => 12,
		"thirteen" => 13,
		"fourteen" => 14,
		"fifteen" => 15,
		"sixteen" => 16,
		"seventeen" => 17,
		"eighteen" => 18,
		"nineteen" => 19,
		"twenty" => 20,
		"thirty" => 30,
		"forty" => 40,
		"fifty" => 50,
		"sixty" => 60,
		"seventy" => 70,
		"eighty" => 80,
		"ninety" => 90,
		"hundred" => 100,
		"thousand" => 1_000,
		"million" => 1_000_000,
		"billion" => 1_000_000_000,
		"trillion" => 1_000_000_000_000,
		_ => Unknown
	};
}
