namespace FourOnTheFloor.Core;

/// <summary>The folder in Documents that holds the player's patterns and jams.</summary>
public static class SaveFolder
{
    private const string Name = "FourOnTheFloor";
    private const string OldName = "Four on the Floor"; // Up to 0.7.1.

    /// <summary>Finds the folder, which may not exist yet. One with the old name is used until it has been moved.</summary>
    /// <param name="move">
    /// Gives a folder with the old name the new one. Only for releases: a run from the code would take the patterns away
    /// from an older release that's still in use.
    /// </param>
    public static string In(string documents, bool move)
    {
        var folder = Path.Combine(documents, Name);
        var old = Path.Combine(documents, OldName);
        if (Directory.Exists(folder) || !Directory.Exists(old)) return folder;
        if (!move) return old;
        try
        {
            Directory.Move(old, folder);
            return folder;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return old; // Something has it open. The next start tries again.
        }
    }
}
