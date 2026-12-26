using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using FourOnTheFloor.Core;

namespace FourOnTheFloor.Core.Tests;

/// <summary>
/// The patterns the app comes with are finished: Ryan likes them as they are. These tests fail if a default pattern, or how it
/// sounds, changes by accident. To change one on purpose, delete its genre's file in the Locked folder and run the tests: they fail
/// once, and write it again. Big beat isn't here because he hasn't settled on it yet.
/// </summary>
public class LockedTests
{
    private const int Rate = 48000;

    public static TheoryData<Genre> Finished => [Genre.Acid, Genre.Tech, Genre.Nineties, Genre.French];

    [Theory]
    [MemberData(nameof(Finished))]
    public void DefaultPatternsStayAsTheyAre(Genre genre) => Compare($"{genre}.steps.txt", Steps(genre), (locked, now) => Assert.Equal(locked, now));

    /// <summary>
    /// How loud and how bright every beat is. Not the exact samples, because sines can differ in their last digit from one
    /// computer to another.
    /// </summary>
    [Theory]
    [MemberData(nameof(Finished))]
    public void DefaultPatternsSoundAsTheyDid(Genre genre) => Compare($"{genre}.sound.txt", Sound(genre), (locked, now) =>
    {
        var (before, after) = (Numbers(locked), Numbers(now));
        Assert.Equal(before.Length, after.Length);
        for (var i = 0; i < before.Length; i++)
            Assert.True(Math.Abs(after[i] - before[i]) <= 0.0002 + 0.005 * before[i], $"{genre}, pattern {i / 16 + 1}, beat {i % 16 / 2 + 1}: was {before[i]}, now {after[i]}");

        static double[] Numbers(string text) =>
            [.. text.Split((char[])[' ', '\n'], StringSplitOptions.RemoveEmptyEntries).Select(number => double.Parse(number, CultureInfo.InvariantCulture))];
    });

    private static IEnumerable<Pattern> Defaults(Genre genre) =>
        Enumerable.Range((int)genre * PatternBook.Slots, PatternBook.Slots).Select(PatternBook.Default);

    private static string Steps(Genre genre)
    {
        var text = new StringBuilder();
        foreach (var (at, pattern) in Defaults(genre).Index())
        {
            text.Append(CultureInfo.InvariantCulture, $"Pattern {at + 1}: {pattern.Bpm} BPM, {pattern.Bars} bars, swing {pattern.Swing}, filter {pattern.FilterOpen:0.00}, ")
                .Append(CultureInfo.InvariantCulture, $"squelch {pattern.Squelch}, pump {pattern.Pump}, echo {pattern.Echo}, reverb {pattern.Reverb}\n");
            foreach (var track in Enum.GetValues<Track>())
                text.Append($"{track}, {pattern.SoundOf(track)}{(pattern.IsMuted(track) ? ", off" : "")}: ")
                    .AppendJoin(' ', Enumerable.Range(0, Pattern.MostSteps).Select(step => pattern[track, step])).Append('\n');
        }
        return text.ToString();
    }

    private static string Sound(Genre genre)
    {
        // At the same time, because each is several seconds of sound.
        var lines = Defaults(genre).ToArray().AsParallel().AsOrdered().Select(pattern =>
        {
            var beat = Rate * 60 / pattern.Bpm;
            var box = new Groovebox(Rate, pattern);
            var sound = new float[beat * 8];
            box.ToggleLoop();
            box.Read(sound, 1);
            return string.Join(' ', Enumerable.Range(0, 8).SelectMany(at =>
            {
                var part = sound[(at * beat)..((at + 1) * beat)];
                return new[] { Loudness(part), Loudness([.. part.Skip(1).Zip(part, (now, before) => now - before)]) };
            }).Select(number => number.ToString("0.00000", CultureInfo.InvariantCulture)));
        });
        return string.Join('\n', lines) + "\n";

        static double Loudness(float[] sound) => Math.Sqrt(sound.Average(s => (double)s * s));
    }

    private static void Compare(string name, string now, Action<string, string> check, [CallerFilePath] string here = "")
    {
        var path = Path.Combine(Path.GetDirectoryName(here)!, "Locked", name);
        if (!File.Exists(path))
        {
            File.WriteAllText(path, now);
            Assert.Fail($"There was no {name}, so it has been written from how things are now. Check it, then run the tests again.");
        }
        check(File.ReadAllText(path).ReplaceLineEndings("\n"), now);
    }
}
