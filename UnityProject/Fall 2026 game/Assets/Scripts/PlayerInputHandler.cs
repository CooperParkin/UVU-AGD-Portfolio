using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Finger = UnityEngine.InputSystem.EnhancedTouch.Finger;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

/// <summary>
/// Handles the player's four directional actions: Up, Down, Left, Right.
/// Reads keyboard arrow keys via the New Input System, and swipes via touch
/// (with proper per-finger tracking for multi-touch). Routes whichever
/// direction was input to the single universal HitZone.
///
/// All directions requested in a frame (from keyboard, every finger, or a
/// mix) are collected and resolved once at the end of the frame: only if
/// exactly one direction was requested does it fire. Two or more
/// simultaneous directions cancel each other out, closing off cheesing a
/// single zone target with multiple inputs at once.
///
/// Tick Rotate Controls when the game is shown rotated 90 degrees counter
/// clockwise. Inputs are turned to match right as they're read, so
/// everything else (events, zone, tutorial, challenges) still works in the
/// game's original directions.
///
/// Requires the Input System package, and Project Settings > Player >
/// Active Input Handling set to "Input System Package (New)" or "Both".
/// </summary>
public class PlayerInputHandler : MonoBehaviour
{
    private enum SwipeDirection { None, Up, Down, Left, Right }

    [Header("Zone")]
    [SerializeField] private HitZone zone;

    [Header("Layout")]
    [Tooltip("Turns the controls to match the game being rotated 90 degrees counter clockwise. Swiping up does what right did, left does what up did, down does what left did, and right does what down did. Can be switched while playing.")]
    [SerializeField] private bool rotateControls = false;

    [Header("Input Events")]
    [Tooltip("Fired when a clean Up input is accepted (key or swipe), whether or not anything is in the zone. Wire Animator.SetTrigger here.")]
    public UnityEvent OnUpInput;
    [Tooltip("Fired when a clean Down input is accepted (key or swipe), whether or not anything is in the zone. Wire Animator.SetTrigger here.")]
    public UnityEvent OnDownInput;
    [Tooltip("Fired when a clean Left input is accepted (key or swipe), whether or not anything is in the zone. Wire FlipAnimator.Collect here.")]
    public UnityEvent OnLeftInput;
    [Tooltip("Fired when a clean Right input is accepted (key or swipe), whether or not anything is in the zone. Wire FlipAnimator.Deflect here.")]
    public UnityEvent OnRightInput;

    [Header("Swipe Settings")]
    [Tooltip("How far (in pixels) a finger must move before the swipe goes off. It goes off right then, without waiting for the finger to lift. Lower is more responsive, but too low turns taps into swipes.")]
    [SerializeField] private float minSwipeDistance = 50f;
    [Tooltip("How straight a swipe must be. The main direction must move this many times further than the other one. Lower is more forgiving of diagonal swipes, but more likely to pick the wrong direction. 1 accepts everything.")]
    [SerializeField] private float axisDominanceRatio = 1.5f;

    // Tracks each finger's start position independently by finger index,
    // so simultaneous multi-touch swipes don't clobber each other's data.
    private readonly Dictionary<int, Vector2> fingerStartPositions = new Dictionary<int, Vector2>();

    // Aggregated per-frame requests from all input sources, resolved once
    // in LateUpdate after everything for the frame has been gathered.
    private bool upRequested;
    private bool downRequested;
    private bool leftRequested;
    private bool rightRequested;

    // Per-direction filter. A direction that isn't allowed is ignored
    // completely: it never counts as a request, so it can't fire events,
    // reach the HitZone, or cancel out an allowed input pressed at the same
    // time. All allowed unless something (like the tutorial) restricts them.
    private bool upAllowed = true;
    private bool downAllowed = true;
    private bool leftAllowed = true;
    private bool rightAllowed = true;

    /// <summary>Restricts which directions are accepted. Any direction passed false is ignored completely until ClearInputRestrictions() is called.</summary>
    public void SetAllowedInputs(bool up, bool down, bool left, bool right)
    {
        upAllowed = up;
        downAllowed = down;
        leftAllowed = left;
        rightAllowed = right;
    }

    // Optional gate (used by the tutorial). While set and returning false, a
    // clean input is "eaten": held back instead of fired, then released the
    // moment the gate opens. Null (the normal case) costs one null check.
    private System.Func<bool> inputGate;
    private SwipeDirection heldDirection = SwipeDirection.None;

    /// <summary>Holds clean inputs back while the gate returns false, releasing the held one when it returns true. Pass null to remove the gate (any held input is dropped).</summary>
    public void SetInputGate(System.Func<bool> gate)
    {
        inputGate = gate;
        heldDirection = SwipeDirection.None;
    }

    private void Fire(SwipeDirection direction)
    {
        PlayerStats.AddSwipe();
        DailyChallenges.Report(RunAction.Swipe);

        switch (direction)
        {
            case SwipeDirection.Up: OnUpInput?.Invoke(); zone?.TryUp(); break;
            case SwipeDirection.Down: OnDownInput?.Invoke(); zone?.TryDown(); break;
            case SwipeDirection.Left: OnLeftInput?.Invoke(); zone?.TryLeft(); break;
            case SwipeDirection.Right: OnRightInput?.Invoke(); zone?.TryRight(); break;
        }
    }

    /// <summary>Allows all four directions again.</summary>
    public void ClearInputRestrictions()
    {
        SetAllowedInputs(true, true, true, true);
    }

    private void OnEnable()
    {
        EnhancedTouchSupport.Enable();
        Touch.onFingerDown += HandleFingerDown;
        Touch.onFingerMove += HandleFingerMoved;
        Touch.onFingerUp += HandleFingerMoved;
        Touch.onFingerUp += HandleFingerUp;
    }

    private void OnDisable()
    {
        Touch.onFingerDown -= HandleFingerDown;
        Touch.onFingerMove -= HandleFingerMoved;
        Touch.onFingerUp -= HandleFingerMoved;
        Touch.onFingerUp -= HandleFingerUp;
        EnhancedTouchSupport.Disable();
        fingerStartPositions.Clear();
    }

    private void Update()
    {
        HandleKeyboardInput();
    }

    private void LateUpdate()
    {
        // Resolve once per frame, after keyboard (Update) and any touch
        // events for this frame have all had a chance to set their flags.
        int requestCount = (upRequested ? 1 : 0) + (downRequested ? 1 : 0)
                          + (leftRequested ? 1 : 0) + (rightRequested ? 1 : 0);

        SwipeDirection requested = SwipeDirection.None;
        if (requestCount == 1)
        {
            requested = upRequested ? SwipeDirection.Up
                      : downRequested ? SwipeDirection.Down
                      : leftRequested ? SwipeDirection.Left
                      : SwipeDirection.Right;
        }

        if (inputGate != null)
        {
            bool gameOver = GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver;
            bool paused = PauseManager.Instance != null && PauseManager.Instance.IsPaused;

            if (gameOver)
            {
                heldDirection = SwipeDirection.None;
            }
            else if (heldDirection != SwipeDirection.None)
            {
                // Already holding one: anything new is eaten too.
                if (!paused && inputGate())
                {
                    SwipeDirection release = heldDirection;
                    heldDirection = SwipeDirection.None;
                    Fire(release);
                }
                requested = SwipeDirection.None;
            }
            else if (requested != SwipeDirection.None && !inputGate())
            {
                heldDirection = requested;
                requested = SwipeDirection.None;
            }
        }

        if (requested != SwipeDirection.None)
        {
            Fire(requested);
        }
        // requestCount == 0: nothing happened. requestCount > 1: conflicting
        // simultaneous input, ignore all of it.

        upRequested = false;
        downRequested = false;
        leftRequested = false;
        rightRequested = false;
    }

    private void HandleKeyboardInput()
    {
        if (Keyboard.current == null) return;

        bool isGameOver = GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver;
        bool isPaused = PauseManager.Instance != null && PauseManager.Instance.IsPaused;

        if (!isGameOver && !isPaused)
        {
            if (Keyboard.current.upArrowKey.wasPressedThisFrame) Request(SwipeDirection.Up);
            if (Keyboard.current.downArrowKey.wasPressedThisFrame) Request(SwipeDirection.Down);
            if (Keyboard.current.leftArrowKey.wasPressedThisFrame) Request(SwipeDirection.Left);
            if (Keyboard.current.rightArrowKey.wasPressedThisFrame) Request(SwipeDirection.Right);
        }

        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            if (isGameOver)
            {
                GameOverManager.Instance.RestartScene();
            }
        }

        // Pause toggling is allowed regardless of pause state (so you can
        // un-pause), but not during game over — spacebar/restart is the
        // only valid action there.
        if (Keyboard.current.escapeKey.wasPressedThisFrame && !isGameOver)
        {
            PauseManager.Instance?.TogglePause();
        }
    }

    private void HandleFingerDown(Finger finger)
    {
        fingerStartPositions[finger.index] = finger.screenPosition;
    }

    // Accepts the swipe the moment it's long and straight enough, without
    // waiting for the finger to lift. Also runs as the finger lifts, to catch
    // a flick so quick that it starts and ends between two frames.
    private void HandleFingerMoved(Finger finger)
    {
        if (!fingerStartPositions.TryGetValue(finger.index, out Vector2 startPos)) return;

        bool isGameOver = GameOverManager.Instance != null && GameOverManager.Instance.IsGameOver;
        bool isPaused = PauseManager.Instance != null && PauseManager.Instance.IsPaused;
        if (isGameOver || isPaused)
        {
            // So a drag that began in the pause menu can't become a swipe.
            fingerStartPositions.Remove(finger.index);
            return;
        }

        SwipeDirection direction = ClassifySwipe(finger.screenPosition - startPos);
        if (direction == SwipeDirection.None) return;

        // One swipe per touch: nothing more until this finger lifts.
        fingerStartPositions.Remove(finger.index);
        Request(direction);
    }

    private void HandleFingerUp(Finger finger)
    {
        fingerStartPositions.Remove(finger.index);
    }

    // Takes the direction as made on screen and notes the action it stands for.
    private void Request(SwipeDirection onScreen)
    {
        switch (rotateControls ? Unrotate(onScreen) : onScreen)
        {
            case SwipeDirection.Up: if (upAllowed) upRequested = true; break;
            case SwipeDirection.Down: if (downAllowed) downRequested = true; break;
            case SwipeDirection.Left: if (leftAllowed) leftRequested = true; break;
            case SwipeDirection.Right: if (rightAllowed) rightRequested = true; break;
        }
    }

    // With the game turned counter clockwise, what used to point right now
    // points up on screen, and so on around.
    private static SwipeDirection Unrotate(SwipeDirection onScreen)
    {
        switch (onScreen)
        {
            case SwipeDirection.Up: return SwipeDirection.Right;
            case SwipeDirection.Left: return SwipeDirection.Up;
            case SwipeDirection.Down: return SwipeDirection.Left;
            case SwipeDirection.Right: return SwipeDirection.Down;
            default: return SwipeDirection.None;
        }
    }

    private SwipeDirection ClassifySwipe(Vector2 delta)
    {
        float absX = Mathf.Abs(delta.x);
        float absY = Mathf.Abs(delta.y);

        bool verticalDominant = absY > absX * axisDominanceRatio;
        bool horizontalDominant = absX > absY * axisDominanceRatio;

        if (verticalDominant && absY >= minSwipeDistance)
        {
            return delta.y > 0f ? SwipeDirection.Up : SwipeDirection.Down;
        }

        if (horizontalDominant && absX >= minSwipeDistance)
        {
            return delta.x > 0f ? SwipeDirection.Right : SwipeDirection.Left;
        }

        // Too short, or too diagonal to confidently classify.
        return SwipeDirection.None;
    }
}