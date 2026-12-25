using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The encouraging messages shown during a run, and the score that triggers
/// each one. EncouragementPopup shows them.
///
/// Create it with: right-click in the Project window > Create > Rhythm >
/// Encouragement Data. The order of the elements doesn't matter.
/// </summary>
[CreateAssetMenu(fileName = "EncouragementData", menuName = "Rhythm/Encouragement Data")]
public class EncouragementData : ScriptableObject
{
    [Serializable]
    public class Message
    {
        [Tooltip("The score that triggers this message. Shown once per run.")]
        [Min(1)] public int score = 50;
        [TextArea(1, 3)] public string text = "Great work!";
        [Tooltip("Optional. Drag in a sprite from your Assets folder. If empty, only the text is shown.")]
        public Sprite sprite;
    }

    public List<Message> messages = new List<Message>();
}
