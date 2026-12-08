using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ParryDragon
{
    public class RunnerInput
    {
        public event Action<int> LaneChanged;
        public event Action HoldStarted;
        public event Action<bool> HoldEnded;
        public event Action PausePressed;
        public event Action ConfirmPressed;

        readonly RunnerConfig config;
        readonly Func<Vector2, bool> isBlocked;
        bool pointerHeld;
        bool keyHeld;
        bool swiped;
        Vector2 swipeOrigin;
        float pointerStart;
        float keyStart;

        public RunnerInput(RunnerConfig config, Func<Vector2, bool> isBlocked)
        {
            this.config = config;
            this.isBlocked = isBlocked;
        }

        public void Cancel()
        {
            pointerHeld = false;
            keyHeld = false;
        }

        public void PollGameplay()
        {
            ReadPointer();
            ReadKeyboard();
        }

        public void PollMenus()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.enterKey.wasPressedThisFrame) ConfirmPressed?.Invoke();
            else if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) PausePressed?.Invoke();
        }

        void ReadPointer()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            Vector2 position = pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame)
            {
                if (pointerHeld) EndPointerHold();
                if (!isBlocked(position))
                {
                    pointerHeld = true;
                    swiped = false;
                    swipeOrigin = position;
                    pointerStart = Time.unscaledTime;
                    HoldStarted?.Invoke();
                }
            }

            if (!pointerHeld) return;

            Vector2 delta = position - swipeOrigin;
            float fraction = swiped ? config.repeatSwipeFraction : config.swipeFraction;
            if (Mathf.Abs(delta.x) >= Mathf.Min(Screen.width, Screen.height) * fraction &&
                Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                swiped = true;
                swipeOrigin = position;
                LaneChanged?.Invoke(delta.x > 0f ? 1 : -1);
            }

            if (!pointer.press.isPressed) EndPointerHold();
        }

        void EndPointerHold()
        {
            pointerHeld = false;
            HoldEnded?.Invoke(!swiped && Time.unscaledTime - pointerStart <= config.tapMaxTime);
        }

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) LaneChanged?.Invoke(-1);
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) LaneChanged?.Invoke(1);

            if (kb.spaceKey.wasPressedThisFrame)
            {
                keyHeld = true;
                keyStart = Time.unscaledTime;
                HoldStarted?.Invoke();
            }
            if (keyHeld && !kb.spaceKey.isPressed)
            {
                keyHeld = false;
                HoldEnded?.Invoke(Time.unscaledTime - keyStart <= config.tapMaxTime);
            }

            if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) PausePressed?.Invoke();
        }
    }
}
