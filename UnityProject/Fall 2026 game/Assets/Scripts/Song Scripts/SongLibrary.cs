using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The list of playable songs, stored as an asset so it persists.
///
/// Create it with: right-click in the Project window > Create > Rhythm >
/// Song Library. Then, in the Inspector, add an element for each song: type
/// its title, drag its audio file onto Clip, and enter its BPM.
///
/// Used by SongSelector (main menu) to let the player choose, and, via
/// SongSelection, by BeatManager to play the chosen song.
/// </summary>
[CreateAssetMenu(fileName = "SongLibrary", menuName = "Rhythm/Song Library")]
public class SongLibrary : ScriptableObject
{
    public enum Difficulty { Easy, Medium, Hard }

    [Serializable]
    public class SongEntry
    {
        [Tooltip("Name shown to the player.")]
        public string title = "New Song";
        [Tooltip("What this song is saved under on players' devices. Filled in by itself. Don't change it after release, or players lose the purchase and high score. Renaming the song is fine.")]
        public string saveId;
        [Tooltip("The audio file for this song.")]
        public AudioClip clip;
        [Tooltip("Beats per minute of this song.")]
        [Min(1f)] public float bpm = 120f;
        [Tooltip("Difficulty category shown in the menu.")]
        public Difficulty difficulty = Difficulty.Easy;
        [Tooltip("Where in the song the menu preview starts, in seconds. Use it to skip a quiet intro and preview the good part.")]
        [Min(0f)] public float previewStartSeconds = 0f;

        [Header("Visuals")]
        [Tooltip("Material for the scrolling ground while this song plays. Leave empty to keep the ground tile's own material.")]
        public Material groundMaterial;

        [Header("Unlocking")]
        [Tooltip("If ticked, the player must buy this song with coins before they can play it. If not ticked, the song is owned automatically.")]
        public bool costsCoins = false;
        [Tooltip("How many coins the song costs. Only used when Costs Coins is ticked.")]
        [Min(0)] public int coinPrice = 100;

        /// <summary>What to save this song's data under. Survives renaming the song.</summary>
        public string SaveKey => string.IsNullOrEmpty(saveId) ? title : saveId;
    }

    [SerializeField] private List<SongEntry> songs = new List<SongEntry>();

    public IReadOnlyList<SongEntry> Songs => songs;
    public int Count => songs.Count;

    public SongEntry Get(int index)
    {
        if (songs.Count == 0) return null;

        return songs[Mathf.Clamp(index, 0, songs.Count - 1)];
    }

    private void OnValidate()
    {
        bool changed = false;
        HashSet<string> usedIds = new HashSet<string>();

        foreach (SongEntry song in songs)
        {
            if (song == null) continue;

            if (song.bpm < 1f)
            {
                song.bpm = 1f;
            }

            string id = SaveId.Resolve(song.saveId, song.title, usedIds);
            if (id != song.saveId)
            {
                song.saveId = id;
                changed = true;
            }
        }

#if UNITY_EDITOR
        if (changed)
        {
            // So the new IDs are written to the asset on the next save.
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif
    }
}