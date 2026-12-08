using System.Globalization;
using UnityEngine;

namespace ParryDragon
{
    public class RunnerFeedback : MonoBehaviour
    {
        [Header("Camera")]
        [SerializeField] Camera gameCamera;
        [SerializeField] float minOrthographicSize = 5f;
        [SerializeField] float parryShake = 0.06f;
        [SerializeField] float hitShake = 0.25f;
        [SerializeField, Min(0.01f)] float shakeDuration = 0.25f;

        [Header("Particles")]
        [SerializeField] ParticleSystem parryBurst;
        [SerializeField] ParticleSystem hitBurst;
        [SerializeField] ParticleSystem winBurst;

        [Header("Popups")]
        [SerializeField] PopupText[] popups;
        [SerializeField] Vector2 popupOffset = new Vector2(0f, 0.6f);
        [SerializeField] Color parryColor = new Color32(0xff, 0xd1, 0x66, 0xff);
        [SerializeField] Color hitColor = new Color32(0xff, 0x6b, 0x6b, 0xff);

        [Header("Audio (clips are optional)")]
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip laneClip;
        [SerializeField] AudioClip parryClip;
        [SerializeField] AudioClip hitClip;
        [SerializeField] AudioClip winClip;
        [SerializeField] AudioClip captureClip;

        RunnerConfig config;
        Vector3 cameraBasePosition;
        float shakeTimer;
        float shakeStrength;
        int nextPopup;

        public void Init(RunnerConfig config)
        {
            this.config = config;
            cameraBasePosition = gameCamera.transform.localPosition;
            FitCamera();
            ResetForRun();
        }

        public void ResetForRun()
        {
            foreach (var popup in popups) popup.Hide();
            Clear(parryBurst);
            Clear(hitBurst);
            Clear(winBurst);
            shakeTimer = 0f;
            gameCamera.transform.localPosition = cameraBasePosition;
        }

        public void Tick(float dt)
        {
            FitCamera();
            foreach (var popup in popups) popup.Tick(dt);

            if (shakeTimer <= 0f) return;
            shakeTimer = Mathf.Max(0f, shakeTimer - dt);
            Vector2 offset = Random.insideUnitCircle * (shakeStrength * shakeTimer / shakeDuration);
            gameCamera.transform.localPosition = cameraBasePosition + (Vector3)offset;
        }

        public void PlayLaneChange() => PlayClip(laneClip);

        public void PlayParry(Vector3 position)
        {
            Burst(parryBurst, position);
            Shake(parryShake);
            PlayClip(parryClip);
            Popup(string.Format(CultureInfo.InvariantCulture, "PARRY +{0:0.0#}x", config.parryGain), parryColor, position);
        }

        public void PlayHit(string label, float lossPercent, Vector3 position)
        {
            Burst(hitBurst, position);
            Shake(hitShake);
            PlayClip(hitClip);
            Popup($"{label} -{lossPercent:0}%", hitColor, position);
        }

        public void PlayWin(Vector3 position)
        {
            Burst(winBurst, position);
            PlayClip(winClip);
        }

        public void PlayCapture()
        {
            Shake(hitShake);
            PlayClip(captureClip);
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        void FitCamera()
        {
            float halfWidth = config.laneWidth * RunnerConfig.LaneCount * 0.5f;
            gameCamera.orthographicSize = Mathf.Max(minOrthographicSize, halfWidth / gameCamera.aspect);
        }

        void Shake(float strength)
        {
            shakeStrength = strength;
            shakeTimer = shakeDuration;
        }

        void Popup(string text, Color color, Vector3 position)
        {
            popups[nextPopup].Show(text, color, position + (Vector3)popupOffset);
            nextPopup = (nextPopup + 1) % popups.Length;
        }

        void PlayClip(AudioClip clip)
        {
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        static void Burst(ParticleSystem particles, Vector3 position)
        {
            particles.transform.position = position;
            particles.Play();
        }

        static void Clear(ParticleSystem particles) =>
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
