using UnityEngine;

/// <summary>
/// One sound effect, as an asset. Create with Assets > Create > Audio > SFX Cue.
/// Reference it from anywhere (prefabs, scripts, UnityEvents) and play it
/// with SfxPlayer.Play(cue), or with an SfxTrigger on a button.
///
/// Give it several clips and one is picked at random each time (never the
/// same one twice in a row), which keeps repeated sounds from feeling robotic.
/// </summary>
[CreateAssetMenu(fileName = "NewSfxCue", menuName = "Audio/SFX Cue")]
public class SfxCue : ScriptableObject
{
    [Tooltip("One or more clips. If there are several, one is picked at random each time.")]
    [SerializeField] private AudioClip[] clips;

    [Range(0f, 1f)] public float volume = 1f;

    [Tooltip("Each play picks a random pitch between these. Set both to 1 for no variation.")]
    [SerializeField, Range(0.5f, 2f)] private float pitchMin = 0.95f;
    [SerializeField, Range(0.5f, 2f)] private float pitchMax = 1.05f;

    [Tooltip("Minimum real-time seconds between plays of this cue. Stops the same sound stacking into a loud blast when many trigger in one frame. 0 = no limit.")]
    [SerializeField, Min(0f)] private float cooldown = 0.04f;

    [System.NonSerialized] private float lastPlayTime = -999f;
    [System.NonSerialized] private int lastIndex = -1;

    /// <summary>Returns a clip to play, or null if the cue is empty or still cooling down.</summary>
    public AudioClip Pick(out float pitch)
    {
        pitch = 1f;
        if (clips == null || clips.Length == 0) return null;

        float now = Time.unscaledTime;
        if (lastPlayTime > now) lastPlayTime = -999f; // editor play-session reset
        if (cooldown > 0f && now - lastPlayTime < cooldown) return null;

        int index = Random.Range(0, clips.Length);
        if (clips.Length > 1 && index == lastIndex)
        {
            index = (index + 1 + Random.Range(0, clips.Length - 1)) % clips.Length;
        }

        AudioClip clip = clips[index];
        if (clip == null) return null;

        lastIndex = index;
        lastPlayTime = now;
        pitch = Random.Range(Mathf.Min(pitchMin, pitchMax), Mathf.Max(pitchMin, pitchMax));
        return clip;
    }
}
