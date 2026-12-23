using System.Collections.Generic;

/// <summary>
/// Gives entries in a library (songs, skins) a permanent ID to save under,
/// so they can be renamed freely. Used by SongLibrary and SkinLibrary while
/// editing. Nothing to attach in the scene.
/// </summary>
public static class SaveId
{
    /// <summary>
    /// Returns the ID the entry should have. An existing one is kept. An
    /// entry without one starts with its current name, which is what older
    /// saves were stored under, so those keep working. A copy (adding an
    /// element in the Inspector copies the one above) gets a brand new ID.
    /// </summary>
    /// <param name="used">IDs of the entries before this one. The result is added to it.</param>
    public static string Resolve(string id, string currentName, HashSet<string> used)
    {
        if (string.IsNullOrEmpty(id)) id = currentName;

        if (string.IsNullOrEmpty(id) || used.Contains(id))
        {
            id = System.Guid.NewGuid().ToString("N");
        }

        used.Add(id);
        return id;
    }
}
