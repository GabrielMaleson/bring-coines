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

    public class SwipeInput
    {
        public event Action<SwipeDirection> Swiped;
        public event Action PausePressed;

        readonly GameConfig config;
        bool tracking;
        Vector2 startPosition;
        float startTime;

        public SwipeInput(GameConfig config) => this.config = config;

        public static SwipeDirection Classify(Vector2 delta, float minDistance)
        {
            if (delta.magnitude < minDistance) return SwipeDirection.None;
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                return delta.x > 0f ? SwipeDirection.Right : SwipeDirection.Left;
            return delta.y > 0f ? SwipeDirection.Up : SwipeDirection.Down;
        }

        public void Poll()
        {
            ReadPointer();
            ReadKeyboard();
        }

        void ReadPointer()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            var press = pointer.press;
            Vector2 position = pointer.position.ReadValue();

            if (press.wasPressedThisFrame)
            {
                tracking = true;
                startPosition = position;
                startTime = Time.unscaledTime;
            }

            if (!tracking) return;

            if (Time.unscaledTime - startTime > config.maxSwipeTime)
            {
                tracking = false;
                return;
            }

            float minDistance = Mathf.Min(Screen.width, Screen.height) * config.minSwipeFraction;
            var direction = Classify(position - startPosition, minDistance);
            if (direction != SwipeDirection.None)
            {
                tracking = false;
                Swiped?.Invoke(direction);
            }
            else if (!press.isPressed)
            {
                tracking = false;
            }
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
