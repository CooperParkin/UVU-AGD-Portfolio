using UnityEngine;

/// <summary>
/// Plays a sound effect from the Inspector, no code needed. Put it on any
/// object (a button, a prefab, anything) and either:
/// - assign a Cue and call Play() from a UnityEvent (e.g. a Button's OnClick), or
/// - leave the Cue empty and call PlayCue(someCue) with the cue passed in the
///   UnityEvent's argument box, or
/// - tick Play On Enable to play whenever the object turns on.
/// </summary>
public class SfxTrigger : MonoBehaviour
{
    [SerializeField] private SfxCue cue;
    [SerializeField] private bool playOnEnable;

    private void OnEnable()
    {
        if (playOnEnable) Play();
    }

    /// <summary>Plays this component's cue.</summary>
    public void Play()
    {
        SfxPlayer.Play(cue);
    }

    /// <summary>Plays whichever cue is passed in.</summary>
    public void PlayCue(SfxCue other)
    {
        SfxPlayer.Play(other);
    }
}
