using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Broiler.ECMAScript.Time;
using Xunit;

namespace Broiler.ECMAScript.Algorithms.Tests.Time;

/// <summary>
/// The dialect of the web, <see cref="DateParseDialect.Web"/>: the texts pages rely on, V8's answers to texts made at random,
/// and the four kinds of text it reads otherwise than V8 on purpose.
/// </summary>
public class WebDateTests
{
    private static readonly EcmaParsedDate Invalid = new(EcmaParsedKind.Invalid, double.NaN);

    private static double Time(int year, int month = 1, int day = 1, int hour = 0, int minute = 0, int second = 0, int ms = 0) =>
        EcmaTime.MakeDate(EcmaTime.MakeDay(year, month - 1, day), EcmaTime.MakeTime(hour, minute, second, ms));

    private static EcmaParsedDate Utc(int year, int month = 1, int day = 1, int hour = 0, int minute = 0, int second = 0, int ms = 0) =>
        new(EcmaParsedKind.Utc, Time(year, month, day, hour, minute, second, ms));

    private static EcmaParsedDate Local(int year, int month = 1, int day = 1, int hour = 0, int minute = 0, int second = 0, int ms = 0) =>
        new(EcmaParsedKind.Local, Time(year, month, day, hour, minute, second, ms));

    private static EcmaParsedDate Read(string text) => EcmaDateParser.Parse(text, DateParseDialect.Web);

    [Fact]
    public void A_text_without_a_zone_is_local_time()
    {
        Assert.Equal(Local(1995, 12, 25, 13, 30), Read("Dec 25, 1995 1:30 PM"));
        Assert.Equal(Local(1995, 12, 25, 0, 30), Read("Dec 25, 1995 12:30 am"));
        Assert.Equal(Local(1995, 12, 25, 12, 30), Read("Dec 25, 1995 12:30 PM"));
        Assert.Equal(Local(2020, 1, 2, 13, 30), Read("1/2/2020, 1:30:00\u202fPM"));
        Assert.Equal(Local(2020, 1, 2), Read("2020/01/02"));
        Assert.Equal(Local(2020, 1, 2, 10, 20), Read("2020/01/02 10:20"));
        Assert.Equal(Local(2020, 1, 2), Read("01/02/2020"));
        Assert.Equal(Local(2020, 1, 2), Read("2020-1-2"));
        Assert.Equal(Local(2020, 1, 2, 10, 20, 30), Read("2020-01-02 10:20:30"));
        Assert.Equal(Local(2020, 1, 2, 10, 20, 30, 500), Read("2020-01-02 10:20:30.5"));
        Assert.Equal(Local(2020, 1, 2, 10, 20), Read("2 January 2020 10:20"));
        Assert.Equal(Local(2020), Read("January 2020"));
        Assert.Equal(Local(2049, 1, 5), Read("5 Jan 49"));
        Assert.Equal(Local(1950, 1, 5), Read("5 Jan 50"));
        Assert.Equal(Local(2001, 1, 5), Read("Jan 5"));
        Assert.Equal(Local(2020, 1, 2), Read(" 2020-01-02"));
    }

    [Fact]
    public void A_text_that_names_its_zone_is_read_in_that_one()
    {
        foreach (var zone in new[] { " GMT +0100", " GMT+0100", " +0100", " +01:00", "+01:00", " +1", " UTC+1", " GMT+0100 (CET)" })
            Assert.Equal(Utc(2027, 1, 1, 11), Read("Fri, 01 Jan 2027 12:00:00" + zone));
        foreach (var zone in new[] { "Z", " Z", " z", " UT", " utc", " GMT", " +0000" })
            Assert.Equal(Utc(2027, 1, 1, 12), Read("Fri, 01 Jan 2027 12:00:00" + zone));
        foreach (var (zone, hour) in new[] { ("EDT", 16), ("EST", 17), ("CDT", 17), ("CST", 18), ("mdt", 18), ("MST", 19), ("PDT", 19), ("PST", 20) })
            Assert.Equal(Utc(2027, 1, 1, hour), Read("Fri, 01 Jan 2027 12:00:00 " + zone));
        Assert.Equal(Utc(2020, 1, 2, 9, 20, 30), Read("2020-01-02T10:20:30+0100"));
        Assert.Equal(Utc(2020, 1, 2, 10, 20), Read("2020-01-02t10:20z"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("nonsense")]
    [InlineData("nonsense1")]
    [InlineData("Jan 1 2027 12:00:00 CET")]
    [InlineData("Jan 1 2027 12:00:00 IST")]
    [InlineData("Jan 1 2027 12:00:00 tomorrow")]
    [InlineData("Jan 1 2027 )")]
    [InlineData("Jan 1 2027 - Jan 3 2027")]
    [InlineData("Dec 25, 1995 13:30 PM")]
    [InlineData("Dec 25, 1995 1:30PM")]
    [InlineData("13/1/2020")]
    [InlineData("12:00:00Z")]
    [InlineData("1 2 3 4")]
    [InlineData("20200102")]
    [InlineData("2020-01-02T10")]
    [InlineData("2020-01-02T10:20 ")]
    [InlineData("2020-01-02T10:20:30.")]
    [InlineData("2020-01-02T24:01")]
    [InlineData("2020-01-02 10:20 GMT+12345")]
    public void What_a_text_does_not_mean_as_a_date_is_no_date(string text) => Assert.Equal(Invalid, Read(text));

    /// <summary>V8's answers to 2,400 texts made at random, at UTC+5: a local result is five hours past its instant.</summary>
    [Fact]
    public void Texts_made_at_random_are_read_as_V8_reads_them()
    {
        using var stream = typeof(WebDateTests).Assembly.GetManifestResourceStream("web-date-texts.txt");
        using var lines = new StreamReader(stream!);
        var different = new List<string>();
        var read = 0;
        for (var line = lines.ReadLine(); line is not null; line = lines.ReadLine())
        {
            if (line.StartsWith('#'))
                continue;

            read++;
            using var pair = JsonDocument.Parse(line);
            var expected = pair.RootElement[1].ValueKind == JsonValueKind.Null ? double.NaN : pair.RootElement[1].GetDouble();
            var (kind, value) = Read(pair.RootElement[0].GetString()!);
            if (kind == EcmaParsedKind.Local)
                value = EcmaTime.TimeClip(value - (5 * EcmaTime.MsPerHour));
            if (!value.Equals(expected))
                different.Add(line + " was read as " + value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        Assert.Equal(2400, read);
        Assert.Empty(different);
    }

    /// <summary>
    /// An engine's own renderings read back (21.4.3.2), which V8's of a year before 100 do not: it answers NaN for
    /// <c>-0001</c> and 1950 for <c>0050</c>.
    /// </summary>
    [Fact]
    public void A_rendering_reads_back_in_every_year()
    {
        var zone = new FixedOffsetLocalTimeProvider(5.5 * EcmaTime.MsPerHour, "India Standard Time");
        foreach (var year in new[] { -271821, -10000, -2020, -100, -1, 0, 1, 49, 50, 99, 100, 1969, 2000, 9999, 10000, 275759 })
        {
            var time = Time(year, 7, 15, 13, 45, 30);
            Assert.Equal(new EcmaParsedDate(EcmaParsedKind.Utc, time), Read(EcmaDateFormatter.ToUtcString(time)));
            Assert.Equal(new EcmaParsedDate(EcmaParsedKind.Utc, time), Read(EcmaDateFormatter.ToDateString(time, zone)));
            Assert.Equal(Local(year, 7, 15), Read(EcmaDateFormatter.DateString(time)));
            Assert.True(EcmaDateFormatter.TryToIsoString(time, out var iso));
            Assert.Equal(new EcmaParsedDate(EcmaParsedKind.Utc, time), Read(iso));
        }

        // Anywhere else such a year is read as V8 reads it.
        Assert.Equal(Local(1950, 7, 15), Read("Jul 15 0050"));
        Assert.Equal(Local(1950, 7, 15), Read("Mon, 15-Jul-0050"));
        Assert.Equal(Invalid, Read("Jul 15 -0050"));
        Assert.Equal(Invalid, Read("Mon Jul 15 -50"));
    }

    [Fact]
    public void The_other_texts_read_otherwise_than_V8_on_purpose()
    {
        // 21.4.1.32.1: -000000 is no year. V8 passes over it and reads 1 January 2001.
        Assert.Equal(Invalid, Read("-000000-01-01"));

        // The first three digits of a fraction. V8 loses the zero a fraction of more than nine digits opens with.
        Assert.Equal(Utc(2020, 1, 1, 0, 0, 0, 12), Read("2020-01-01T00:00:00.0123456789Z"));
        Assert.Equal(Utc(2020, 1, 1, 0, 0, 0, 12), Read("2020-01-01T00:00:00.012345678Z"));

        // 2^31 seconds. V8 reads an offset past them modulo 2^32.
        Assert.Equal(Invalid, Read("Jan 1 2020 00:00 +1200000:00"));
    }

    /// <summary>However long a text is, one pass reads it: a million code units take no noticeable time.</summary>
    [Theory]
    [InlineData("(")]
    [InlineData("1")]
    [InlineData("a")]
    [InlineData("a ")]
    [InlineData("+")]
    [InlineData("()")]
    [InlineData("1:")]
    [InlineData("\u00a0")]
    public void A_long_text_is_read_in_one_pass(string piece)
    {
        var text = string.Concat(System.Linq.Enumerable.Repeat(piece, 1_000_000 / piece.Length));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal(Invalid, Read(text));
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(5), watch.Elapsed.ToString());
    }
}
