namespace FourOnTheFloor.Core;

/// <summary>
/// Patterns for a build that's being tried out. Each new build starts from the defaults, so what was changed while testing the last
/// one isn't in the way. They're kept apart from a player's own patterns, which this never touches.
/// </summary>
public static class TestBuild
{
    /// <summary>The patterns file to use, emptied if it belongs to another build. Throws an IOException or UnauthorizedAccessException if it can't.</summary>
    /// <param name="folder">Only for test builds.</param>
    /// <param name="build">Anything that's different for each build.</param>
    public static string PatternsFor(string folder, string build)
    {
        var (patterns, stamp) = (Path.Combine(folder, "patterns.json"), Path.Combine(folder, "build.txt"));
        if (File.Exists(stamp) && File.ReadAllText(stamp) == build) return patterns;
        Directory.CreateDirectory(folder);
        File.Delete(patterns);
        // Last, so being stopped halfway only means doing it again.
        File.WriteAllText(stamp, build);
        return patterns;
    }
}
