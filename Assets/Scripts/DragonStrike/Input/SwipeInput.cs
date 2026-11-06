using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DragonStrike
{
    public enum SwipeDirection
    {
        None,
        Left,
        Right,
        Up,
        Down,
    }

    /// <summary>
    /// Turns touch/mouse drags into swipes. A swipe fires as soon as the finger passes the
    /// distance threshold, not on release, so it feels instant.
    /// Keyboard for editor testing: A/D/←/→ = attack, W/S/↑/↓ = parry, Esc/P = pause.
    /// </summary>
    public class SwipeInput : MonoBehaviour
    {
        public event Action<SwipeDirection> Swiped;
        public event Action PausePressed;

        float minSwipeFraction = 0.06f;
        float maxSwipeTime = 0.6f;

        bool tracking;
        bool consumed;
        Vector2 startPos;
        float startTime;

        public void Configure(GameConfig config)
        {
            minSwipeFraction = config.minSwipeFraction;
            maxSwipeTime = config.maxSwipeTime;
        }

        /// <summary>Classifies a drag. Returns None if it's shorter than the threshold.</summary>
        public static SwipeDirection Classify(Vector2 delta, float minDistance)
        {
            if (delta.magnitude < minDistance) return SwipeDirection.None;
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                return delta.x > 0f ? SwipeDirection.Right : SwipeDirection.Left;
            return delta.y > 0f ? SwipeDirection.Up : SwipeDirection.Down;
        }

        void Update()
        {
            ReadPointer();
            ReadKeyboard();
        }

        void ReadPointer()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            var press = pointer.press;
            Vector2 pos = pointer.position.ReadValue();

            if (press.wasPressedThisFrame)
            {
                tracking = true;
                consumed = false;
                startPos = pos;
                startTime = Time.unscaledTime;
            }

            if (tracking && !consumed && press.isPressed)
            {
                if (Time.unscaledTime - startTime > maxSwipeTime)
                {
                    consumed = true; // slow drag: not a swipe
                }
                else
                {
                    float minDistance = Mathf.Min(Screen.width, Screen.height) * minSwipeFraction;
                    var dir = Classify(pos - startPos, minDistance);
                    if (dir != SwipeDirection.None)
                    {
                        consumed = true; // one action per touch
                        Swiped?.Invoke(dir);
                    }
                }
            }

            if (press.wasReleasedThisFrame) tracking = false;
        }

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Swiped?.Invoke(SwipeDirection.Left);
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Swiped?.Invoke(SwipeDirection.Right);
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Swiped?.Invoke(SwipeDirection.Up);
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Swiped?.Invoke(SwipeDirection.Down);
            if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) PausePressed?.Invoke();
        }
    }
}
