using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace DragonStrike
{
    public enum Gesture
    {
        None,
        SwipeLeft,
        SwipeRight,
        SwipeUp,
        SwipeDown,
        Tap,
    }

    public class GestureInput
    {
        public event Action<Gesture> Performed;
        public event Action PausePressed;

        readonly GameConfig config;
        readonly Func<Vector2, bool> isBlocked;
        bool tracking;
        Vector2 startPosition;
        float startTime;

        public GestureInput(GameConfig config, Func<Vector2, bool> isBlocked)
        {
            this.config = config;
            this.isBlocked = isBlocked;
        }

        public static Gesture ClassifySwipe(Vector2 delta, float minDistance)
        {
            if (delta.magnitude < minDistance) return Gesture.None;
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                return delta.x > 0f ? Gesture.SwipeRight : Gesture.SwipeLeft;
            return delta.y > 0f ? Gesture.SwipeUp : Gesture.SwipeDown;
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
                tracking = !isBlocked(position);
                startPosition = position;
                startTime = Time.unscaledTime;
            }

            if (!tracking) return;

            float held = Time.unscaledTime - startTime;
            float minDistance = Mathf.Min(Screen.width, Screen.height) * config.minSwipeFraction;
            var swipe = ClassifySwipe(position - startPosition, minDistance);

            if (swipe != Gesture.None && held <= config.maxSwipeTime)
            {
                tracking = false;
                Performed?.Invoke(swipe);
            }
            else if (!press.isPressed)
            {
                tracking = false;
                if (swipe == Gesture.None && held <= config.maxTapTime) Performed?.Invoke(Gesture.Tap);
            }
        }

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Performed?.Invoke(Gesture.SwipeLeft);
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Performed?.Invoke(Gesture.SwipeRight);
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Performed?.Invoke(Gesture.SwipeUp);
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Performed?.Invoke(Gesture.SwipeDown);
            if (kb.spaceKey.wasPressedThisFrame) Performed?.Invoke(Gesture.Tap);
            if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) PausePressed?.Invoke();
        }
    }
}
