using System.Text.Json;

namespace FourOnTheFloor.Core;

/// <summary>What another player's web page says to the groovebox, and what it's told back. Both are plain text.</summary>
public static class Remote
{
    /// <summary>Does what a message such as "kick", "chord 57" or "step 1 4" asks. Returns false if it makes no sense.</summary>
    public static bool Handle(Groovebox box, string message)
    {
        var words = message.Split(' ');
        var numbers = new int[words.Length - 1];
        for (var i = 0; i < numbers.Length; i++)
            if (!int.TryParse(words[i + 1], out numbers[i])) return false;

        switch (words[0], numbers)
        {
            case ("kick", []): box.HitKick(1); break;
            case ("play", []): box.ToggleLoop(); break;
            case ("chord", [> 0 and <= 127 and var root]): box.PlayChord(root, 0.8f); break;
            case ("mute", [var track]) when IsTrack(track): box.Pattern.ToggleMute((Track)track); break;
            case ("step", [var track, >= 0 and < Pattern.Steps and var step]) when IsTrack(track): box.ToggleStep((Track)track, step); break;
            case ("filter", [var percent]): box.SetFilter(percent / 100f); break;
            case ("pump", [var percent]): box.Pump = percent; break;
            case ("echo", [var percent]): box.Echo = percent; break;
            case ("reverb", [var percent]): box.Reverb = percent; break;
            default: return false;
        }
        return true;
    }

    /// <summary>Everything the page shows, as JSON.</summary>
    public static string Describe(Groovebox box)
    {
        var pattern = box.Pattern;
        var tracks = Enum.GetValues<Track>();
        return JsonSerializer.Serialize(new
        {
            playing = box.PlayingStep,
            chord = box.LastChord,
            filter = (int)MathF.Round(box.FilterOpen * 100),
            pump = box.Pump,
            echo = box.Echo,
            reverb = box.Reverb,
            muted = tracks.Select(pattern.IsMuted),
            steps = tracks.Select(track => Enumerable.Range(0, Pattern.Steps).Select(step => pattern[track, step])),
        });
    }

    private static bool IsTrack(int track) => track >= 0 && track < Pattern.TrackCount;
}
