// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   34
// Annotated:        34/34
// Exempt:           20
// Human-reviewed:   0/34
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  2/10 max
// Unverified:       34
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Text;
using Broiler.ECMAScript.Numbers;

namespace Broiler.ECMAScript.Time;

/// <summary>
/// The reading of <see cref="DateParseDialect.Web"/>: the strings web pages hand to <c>Date.parse</c>
/// (ECMA-262 21.4.3.2), answered as the browsers built on V8 answer them.
/// </summary>
/// <remarks>
/// <para>
/// <b>A text has one of two forms, and both may open with the same date</b>, <c>YYYY[-MM[-DD]]</c> or a sign and
/// a year of six digits. If nothing follows that date it is the Date Time String Format's (21.4.1.32), which is
/// UTC. If a <c>T</c> follows, the rest is held to the format, with three leniencies: a fraction of any number of
/// digits, an offset without its colon, and a <c>t</c> and <c>z</c> of either case. Whatever else follows, or a
/// text that opens otherwise, is read freely, and the numbers of the opening date count as read.
/// </para>
/// <para>
/// <b>The free form</b> takes a text from left to right. A number before a colon belongs to the clock, and so
/// does the one that completes it; after an offset's colon a number is its minutes; any other is one of at most
/// three numbers of the date. A month goes by its first three letters. <c>AM</c> and <c>PM</c> count after a
/// clock, a zone's name after any number, and a sign after a clock or after <c>UTC</c> is an offset. What stands in
/// parentheses is a comment. <b>Once a number has been read, a word, a sign or a closing parenthesis that means
/// nothing makes the text no date</b>; before the first number, words are passed over, which is how a weekday is.
/// The numbers are month, day and year, or year, month and day where the first can be no day; with a month's name
/// they are day and year, or year and day. What is missing of the date is 1, and a year below 50 is this
/// century's, one from 50 to 99 the last one's.
/// </para>
/// <para>
/// <b>It answers as V8 does but for four kinds of text.</b> The specification asks that an engine's own renderings
/// read back (21.4.3.2), and V8's of a year before 100 do not: so in a text that opens with a weekday, as they do,
/// a year that stands where theirs does keeps its four digits and its minus sign. <c>-000000</c> is no year
/// (21.4.1.32.1). A fraction is its first three digits however many zeros it opens with. And an offset of more
/// seconds than 2^31 is refused, where V8's wraps around.
/// </para>
/// <para>The rules are V8's; the code is this library's own, and holds no state but the numbers read.</para>
/// </remarks>
// Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=High; Resources=2; Fingerprint=A5A3F7
// Hairs-Falsified-If: a text is read as another date than V8 reads it as, or as one where V8 reads none or the reverse, and is not one of the four kinds the remarks name; or reading a text takes more than one pass over it
// Hairs-Human:        PENDING
internal ref struct WebDateReader
{
    // The largest number a run of digits is read as. Everything a date compares a number with is smaller.
    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=CCBA7B
    // Hairs-Human:        PENDING
    private const int LargestNumber = 999_999_999;

    private readonly ReadOnlySpan<char> _text;
    private readonly bool _opensWithWeekday;
    private int _at;

    // The date: up to three numbers in the order they stand in, and a named month, 1 to 12, or 0 for none.
    private int _first;
    private int _second;
    private int _third;
    private int _dateNumbers;
    private int _namedMonth;
    private bool _yearAsWritten;

    // The clock: its numbers, and the hours AM or PM adds, or -1 for neither.
    private int _hour;
    private int _minute;
    private int _secondOfMinute;
    private int _millisecond;
    private int _clockNumbers;
    private int _halfDay;

    // The offset from UTC: its sign, 0 where the text states none, and its hours and minutes.
    private int _offsetSign;
    private int _offsetHours;
    private int _offsetMinutes;
    private bool _offsetAwaitsMinutes;

    // Whether anything read so far is a number, after which a word has to mean something.
    private bool _numberSeen;

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=4AFD0D
    // Hairs-Human:        PENDING
    private WebDateReader(ReadOnlySpan<char> text)
    {
        // V8 takes a NUL for the end of the text.
        var end = text.IndexOf('\0');
        _text = end < 0 ? text : text[..end];
        _opensWithWeekday = OpensWithWeekday(_text);
        _halfDay = -1;
    }

    /// <summary>Reads a text as a date, or finds that it is none.</summary>
    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=11B478
    // Hairs-Human:        PENDING
    internal static EcmaParsedDate Read(ReadOnlySpan<char> text) => new WebDateReader(text).Read();

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=C7D1DB
    // Hairs-Human:        PENDING
    private static EcmaParsedDate Invalid => new(EcmaParsedKind.Invalid, double.NaN);

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=AAE31A
    // Hairs-Human:        PENDING
    private EcmaParsedDate Read()
    {
        if (!ReadOpeningDate(out var complete))
            return Invalid;

        if (complete)
        {
            if (_at == _text.Length)
                return Answer(_first, MonthOr1(), DayOr1(), isUtc: true);

            if (IsWord("t"))
            {
                _at++;
                return ReadFormatTime() ? Answer(_first, MonthOr1(), DayOr1(), isUtc: false) : Invalid;
            }
        }

        return ReadFreely() ? AnswerFreely() : Invalid;
    }

    // ---- the date both forms may open with -------------------------------------------------------------

    // YYYY[-MM[-DD]], or a sign and a year of six digits. The date is complete when it ends where one of its
    // parts does; "2020-1-2" ends at its first hyphen, and its year counts as read.
    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=68E56C
    // Hairs-Human:        PENDING
    private bool ReadOpeningDate(out bool complete)
    {
        complete = false;
        var start = _at;
        var signed = Next() is '+' or '-';
        if (signed)
            _at++;

        if (DigitsAhead() != (signed ? 6 : 4))
        {
            _at = start;
            return true;
        }

        var year = ReadNumber(out _);
        if (signed && _text[start] == '-')
        {
            if (year == 0)
                return false;
            year = -year;
        }

        AddToDate(year);
        for (var part = 0; part < 2; part++)
        {
            if (!Skip('-'))
                break;
            if (DigitsAhead() != 2)
                return true;

            var number = PeekNumber();
            if (number < 1 || number > (part == 0 ? 12 : 31))
                return true;
            AddToDate(ReadNumber(out _));
        }

        complete = true;
        return true;
    }

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=9BB08F
    // Hairs-Human:        PENDING
    private readonly int MonthOr1() => _dateNumbers > 1 ? _second : 1;

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=E09FF8
    // Hairs-Human:        PENDING
    private readonly int DayOr1() => _dateNumbers > 2 ? _third : 1;

    // ---- the format's time, after its T ---------------------------------------------------------------

    // HH:mm[:ss[.s…]], then nothing, Z, ±HH:mm or ±HHmm, and nothing after it.
    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=98BE4D
    // Hairs-Human:        PENDING
    private bool ReadFormatTime()
    {
        if (!ReadPair(24, out _hour) || !Skip(':') || !ReadPair(59, out _minute))
            return false;

        if (Skip(':'))
        {
            if (!ReadPair(59, out _secondOfMinute))
                return false;
            if (Skip('.'))
            {
                if (DigitsAhead() == 0)
                    return false;
                // Midnight at the end of a day has no fraction, however small.
                if (_hour == 24 && PeekNumber() > 0)
                    return false;
                _millisecond = ReadFraction();
            }
        }

        if (IsWord("z"))
        {
            _at++;
            _offsetSign = 1;
        }
        else if (Next() is '+' or '-')
        {
            _offsetSign = _text[_at++] == '-' ? -1 : 1;
            var joined = DigitsAhead() == 4;
            if (joined)
            {
                var digits = ReadNumber(out _);
                _offsetHours = digits / 100;
                _offsetMinutes = digits % 100;
                if (_offsetHours > 23 || _offsetMinutes > 59)
                    return false;
            }
            else if (!ReadPair(23, out _offsetHours) || !Skip(':') || !ReadPair(59, out _offsetMinutes))
            {
                return false;
            }
        }

        return _at == _text.Length;
    }

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=010008
    // Hairs-Human:        PENDING
    private bool ReadPair(int largest, out int value)
    {
        value = 0;
        if (DigitsAhead() != 2)
            return false;
        value = ReadNumber(out _);
        return value <= largest;
    }

    // ---- the free form --------------------------------------------------------------------------------

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=C6FAFD
    // Hairs-Human:        PENDING
    private bool ReadFreely()
    {
        _numberSeen = _dateNumbers > 0;
        while (_at < _text.Length)
        {
            var c = _text[_at];
            var understood = true;
            if (char.IsAsciiDigit(c))
                understood = TakeNumber();
            else if (c is '+' or '-')
                understood = TakeSign();
            else if (c == '(')
                SkipComment();
            else if (IsWordCharacter(c))
                understood = TakeWord();
            else if (c == ')' && _numberSeen)
                understood = false;
            else
                _at++;

            if (!understood)
                return false;
        }

        return true;
    }

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=2839F3
    // Hairs-Human:        PENDING
    private bool TakeNumber()
    {
        var number = ReadNumber(out var digits);
        _numberSeen = true;

        if (Skip(':'))
        {
            // "10::30" has no minutes: the hour, and seconds.
            if (Skip(':'))
                return _clockNumbers == 0 && AddToClock(number) && AddToClock(0);
            if (!AddToClock(number))
                return false;
            Skip('.');
            return true;
        }

        if (Next() == '.' && ClockAwaits(number))
        {
            _at++;
            AddToClock(number);
            if (DigitsAhead() == 0)
                return false;
            AddToClock(ReadFraction());
            _clockNumbers = 4;
            return true;
        }

        if (_offsetAwaitsMinutes && number <= 59)
        {
            _offsetMinutes = number;
            _offsetAwaitsMinutes = false;
            return true;
        }

        if (ClockAwaits(number))
        {
            AddToClock(number);
            _clockNumbers = 4;

            // The clock's last number ends with the clock: at a blank, a sign or a Z, and not in a word.
            return _at == _text.Length || _text[_at] is '+' or '-' || NumberParsing.IsStrWhiteSpaceChar(_text[_at]) || IsWord("z");
        }

        // A rendering's year before the year 100: "Sat, 01 Jan 0050".
        if (digits == 4 && MayBeRenderedYear(_at - digits))
            _yearAsWritten = true;
        if (!AddToDate(number))
            return false;

        // What joins it to the next: a hyphen, or a point and a hyphen.
        Skip('.');
        Skip('-');
        return true;
    }

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=4F6A6C
    // Hairs-Human:        PENDING
    private bool TakeSign()
    {
        var sign = _text[_at] == '-' ? -1 : 1;
        var afterUtc = _offsetSign != 0 && !_offsetAwaitsMinutes && _offsetHours == 0 && _offsetMinutes == 0;
        if (_clockNumbers > 0 || afterUtc)
        {
            _at++;
            _offsetSign = sign;
            _numberSeen = true;
            var digits = DigitsAhead();
            var number = digits == 0 ? 0 : ReadNumber(out _);
            _offsetAwaitsMinutes = Next() == ':';
            _offsetMinutes = 0;
            if (_offsetAwaitsMinutes || digits is 1 or 2)
            {
                _offsetHours = number;
                return true;
            }

            _offsetHours = number / 100;
            _offsetMinutes = number % 100;
            return digits is 3 or 4;
        }

        if (!_numberSeen)
        {
            _at++;
            return true;
        }

        // The year of a rendering, before the year 0: "Fri, 01 Jan -0001".
        if (sign < 0 && MayBeRenderedYear(_at))
        {
            _at++;
            if (DigitsAhead() >= 4)
            {
                _yearAsWritten = true;
                return AddToDate(-ReadNumber(out _));
            }
        }

        return false;
    }

    // Whether what starts here stands where a rendering of this language has its year: after a blank, in a text that opens
    // with a weekday and has had a month's name and one number, the day.
    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=3B1A7A
    // Hairs-Human:        PENDING
    private readonly bool MayBeRenderedYear(int start) =>
        _opensWithWeekday && _namedMonth > 0 && _dateNumbers == 1 && _text[start - 1] == ' ';

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=CE0113
    // Hairs-Human:        PENDING
    private bool TakeWord()
    {
        var start = _at;
        while (_at < _text.Length && IsWordCharacter(_text[_at]))
            _at++;
        var word = _text[start.._at];

        if (_clockNumbers > 0 && (Is(word, "am") || Is(word, "pm")))
        {
            _halfDay = Is(word, "pm") ? 12 : 0;
            return true;
        }

        var month = MonthByName(word);
        if (month > 0)
        {
            _namedMonth = month;
            Skip('-');
            return true;
        }

        if (_numberSeen && ZoneByName(word, out var hours))
        {
            _offsetSign = hours < 0 ? -1 : 1;
            _offsetHours = Math.Abs(hours);
            _offsetMinutes = 0;
            _offsetAwaitsMinutes = false;
            return true;
        }

        // A word before the first number is passed over, unless the number is joined to it.
        return !_numberSeen && DigitsAhead() == 0;
    }

    // A comment ends at the parenthesis that closes it, or with the text.
    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=2D22FE
    // Hairs-Human:        PENDING
    private void SkipComment()
    {
        var depth = 0;
        do
        {
            depth += _text[_at] switch { '(' => 1, ')' => -1, _ => 0 };
            _at++;
        }
        while (depth > 0 && _at < _text.Length);
    }

    // ---- what was read --------------------------------------------------------------------------------

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=826855
    // Hairs-Human:        PENDING
    private bool AddToDate(int number)
    {
        switch (_dateNumbers)
        {
            case 0: _first = number; break;
            case 1: _second = number; break;
            case 2: _third = number; break;
            default: return false;
        }

        _dateNumbers++;
        return true;
    }

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=E369A9
    // Hairs-Human:        PENDING
    private bool AddToClock(int number)
    {
        switch (_clockNumbers)
        {
            case 0: _hour = number; break;
            case 1: _minute = number; break;
            case 2: _secondOfMinute = number; break;
            case 3: _millisecond = number; break;
            default: return false;
        }

        _clockNumbers++;
        return true;
    }

    // Whether a clock has been begun and a number can be its next: minutes, seconds or milliseconds.
    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=0ED672
    // Hairs-Human:        PENDING
    private readonly bool ClockAwaits(int number) => _clockNumbers is 1 or 2 ? number <= 59 : _clockNumbers == 3 && number <= 999;

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=4279F8
    // Hairs-Human:        PENDING
    private EcmaParsedDate AnswerFreely()
    {
        if (_dateNumbers == 0)
            return Invalid;

        int year;
        int month;
        int day;
        var firstIsDay = _first is >= 1 and <= 31;
        if (_namedMonth > 0)
        {
            month = _namedMonth;
            (day, year) = firstIsDay ? (_first, MonthOr1()) : (MonthOr1(), _first);
        }
        else
        {
            (year, month, day) = firstIsDay ? (DayOr1(), _first, MonthOr1()) : (_first, MonthOr1(), DayOr1());
        }

        if (!_yearAsWritten && year is >= 0 and <= 99)
            year += year < 50 ? 2000 : 1900;

        if (_halfDay >= 0)
        {
            if (_hour > 12)
                return Invalid;
            _hour = (_hour % 12) + _halfDay;
        }

        return Answer(year, month, day, isUtc: false);
    }

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=E67AD8
    // Hairs-Human:        PENDING
    private readonly EcmaParsedDate Answer(int year, int month, int day, bool isUtc)
    {
        var endOfDay = _hour == 24 && _minute == 0 && _secondOfMinute == 0 && _millisecond == 0;
        if (month is < 1 or > 12 || day is < 1 or > 31
            || (_hour > 23 && !endOfDay) || _minute > 59 || _secondOfMinute > 59 || _millisecond > 999)
        {
            return Invalid;
        }

        var time = EcmaTime.MakeDate(
            EcmaTime.MakeDay(year, month - 1, day),
            EcmaTime.MakeTime(_hour, _minute, _secondOfMinute, _millisecond));
        if (_offsetSign == 0 && !isUtc)
        {
            // No zone is a day from UTC, so past that no local time is a time value in any.
            return Math.Abs(time) > EcmaTime.MaxTimeValue + EcmaTime.MsPerDay ? Invalid : new EcmaParsedDate(EcmaParsedKind.Local, time);
        }

        var offsetSeconds = (_offsetHours * 3600L) + (_offsetMinutes * 60L);
        var clipped = offsetSeconds > int.MaxValue ? double.NaN : EcmaTime.TimeClip(time - (_offsetSign * offsetSeconds * EcmaTime.MsPerSecond));
        return double.IsNaN(clipped) ? Invalid : new EcmaParsedDate(EcmaParsedKind.Utc, clipped);
    }

    // ---- the text -------------------------------------------------------------------------------------

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=73EAB3
    // Hairs-Human:        PENDING
    private readonly char Next() => _at < _text.Length ? _text[_at] : '\0';

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=0AA513
    // Hairs-Human:        PENDING
    private bool Skip(char c)
    {
        if (Next() != c)
            return false;
        _at++;
        return true;
    }

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=7180D7
    // Hairs-Human:        PENDING
    private readonly int DigitsAhead()
    {
        var end = _at;
        while (end < _text.Length && char.IsAsciiDigit(_text[end]))
            end++;
        return end - _at;
    }

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=4372D5
    // Hairs-Human:        PENDING
    private readonly int PeekNumber()
    {
        var ahead = this;
        return ahead.ReadNumber(out _);
    }

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=816EAE
    // Hairs-Human:        PENDING
    private int ReadNumber(out int digits)
    {
        var start = _at;
        var number = 0L;
        for (; _at < _text.Length && char.IsAsciiDigit(_text[_at]); _at++)
            number = Math.Min((number * 10) + (_text[_at] - '0'), LargestNumber);
        digits = _at - start;
        return (int)number;
    }

    // The digits after a point, as milliseconds: the first three of them.
    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Medium; Resources=1; Fingerprint=09BF2B
    // Hairs-Human:        PENDING
    private int ReadFraction()
    {
        var milliseconds = 0;
        var digits = DigitsAhead();
        for (var place = 0; place < 3; place++)
            milliseconds = (milliseconds * 10) + (place < digits ? _text[_at + place] - '0' : 0);
        _at += digits;
        return milliseconds;
    }

    // A word is of letters, of the signs above them in ASCII, and of everything past ASCII that is no blank.
    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=AAA02A
    // Hairs-Human:        PENDING
    private static bool IsWordCharacter(char c) => c >= 'A' && !NumberParsing.IsStrWhiteSpaceChar(c);

    // Whether the word at the cursor is this one letter.
    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=FE4736
    // Hairs-Human:        PENDING
    private readonly bool IsWord(string letter) =>
        _at < _text.Length && Is(_text.Slice(_at, 1), letter) && (_at + 1 == _text.Length || !IsWordCharacter(_text[_at + 1]));

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=F2A3A4
    // Hairs-Human:        PENDING
    private static bool Is(ReadOnlySpan<char> word, string name) => Ascii.EqualsIgnoreCase(word, name);

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=3ACDB2
    // Hairs-Human:        PENDING
    private static int MonthByName(ReadOnlySpan<char> word)
    {
        const string Names = "janfebmaraprmayjunjulaugsepoctnovdec";
        if (word.Length < 3)
            return 0;
        for (var month = 0; month < 12; month++)
        {
            if (Ascii.EqualsIgnoreCase(word[..3], Names.AsSpan(month * 3, 3)))
                return month + 1;
        }

        return 0;
    }

    // The zones mail may name by letters (RFC 5322, 4.3). Other abbreviations name more than one zone.
    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=60166C
    // Hairs-Human:        PENDING
    private static bool ZoneByName(ReadOnlySpan<char> word, out int hours)
    {
        hours = 0;
        if (Is(word, "z") || Is(word, "ut") || Is(word, "utc") || Is(word, "gmt"))
            return true;
        if (word.Length != 3 || !Is(word.Slice(2, 1), "t"))
            return false;

        var standard = Is(word.Slice(1, 1), "s");
        if (!standard && !Is(word.Slice(1, 1), "d"))
            return false;

        hours = word[0] switch
        {
            'E' or 'e' => -5,
            'C' or 'c' => -6,
            'M' or 'm' => -7,
            'P' or 'p' => -8,
            _ => 0,
        };
        if (hours == 0)
            return false;
        if (!standard)
            hours++;
        return true;
    }

    // Hairs-AI:           Origin=AI; Spec=ECMA-262 21.4.3.2; IP=Low; Security=Low; Resources=1; Fingerprint=436B26
    // Hairs-Human:        PENDING
    private static bool OpensWithWeekday(ReadOnlySpan<char> text) =>
        text.Length > 3 && text[3] is ' ' or ',' && text[..3] is "Sun" or "Mon" or "Tue" or "Wed" or "Thu" or "Fri" or "Sat";
}
