using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Plays SfxCues through a small pool of 2D AudioSources, so many sounds can
/// overlap. When every source is busy, the one that has been playing longest
/// is reused.
///
/// Setup: put this on one object in the scene (e.g. "SFX"). Optionally assign
/// an Audio Mixer Group (your SFX group) so a volume slider can control it.
/// Play from code with SfxPlayer.Play(cue), or from buttons/events with an
/// SfxTrigger.
///
/// Sounds are not affected by Time.timeScale, so they still play during
/// slow-motion and the pause menu.
/// </summary>
public class SfxPlayer : MonoBehaviour
{
    public static SfxPlayer Instance { get; private set; }

    [Tooltip("How many sounds can play at once.")]
    [SerializeField, Min(1)] private int voices = 8;

    [Tooltip("Optional. Route all sound effects through this mixer group (e.g. your SFX group).")]
    [SerializeField] private AudioMixerGroup outputGroup;

    private AudioSource[] sources;
    private float[] startTimes;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        sources = new AudioSource[voices];
        startTimes = new float[voices];
        for (int i = 0; i < voices; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f; // 2D: position doesn't matter
            source.outputAudioMixerGroup = outputGroup;
            sources[i] = source;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Plays a cue. Safe to call with a null cue or when no SfxPlayer exists.</summary>
    public static void Play(SfxCue cue)
    {
        if (cue == null || Instance == null) return;
        Instance.PlayInternal(cue);
    }

    private void PlayInternal(SfxCue cue)
    {
        AudioClip clip = cue.Pick(out float pitch);
        if (clip == null) return;

        int index = -1;
        float oldest = float.MaxValue;
        for (int i = 0; i < sources.Length; i++)
        {
            if (!sources[i].isPlaying)
            {
                index = i;
                break;
            }
            if (startTimes[i] < oldest)
            {
                oldest = startTimes[i];
                index = i;
            }
        }

        AudioSource source = sources[index];
        source.Stop();
        source.pitch = pitch;
        source.volume = cue.volume;
        source.clip = clip;
        source.Play();
        startTimes[index] = Time.unscaledTime;
    }
}
