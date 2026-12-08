using UnityEngine;

namespace ParryDragon
{
    [CreateAssetMenu(menuName = "Parry Dragon/Runner Config", fileName = "RunnerConfig")]
    public class RunnerConfig : ScriptableObject
    {
        public const int LaneCount = 3;

        [Header("General")]
        public int targetFrameRate = 60;
        [Tooltip("Delay between the end of the run and the result panel.")]
        public float endPanelDelay = 0.6f;

        [Header("Speed")]
        public float startSpeed = 1f;
        public float winSpeed = 10f;
        [Tooltip("Speed gained per second just by running.")]
        public float passiveGain = 0.05f;
        [Tooltip("Units per second at speed 1.0x and scale 50.")]
        public float baseScroll = 3f;

        [Header("Difficulty")]
        [Tooltip("Initial scroll scale. 50 = normal, 100 = double.")]
        [Min(1f)] public float scale = 25f;
        [Tooltip("Added to the scale over each interval.")]
        [Min(0f)] public float scaleRamp = 1f;
        [Tooltip("Below this speed the dragon is captured.")]
        public float minSpeed = 0.8f;
        [Tooltip("Added to the minimum speed at the end of each interval.")]
        [Min(0f)] public float minSpeedRamp = 0.1f;
        [Min(0.1f)] public float rampInterval = 10f;
        [Tooltip("The HUD warns when the speed is this close to the minimum.")]
        [Min(0.01f)] public float dangerMargin = 0.2f;

        [Header("Hits")]
        [Range(0f, 100f)] public float enemyLossPercent = 30f;
        [Range(0f, 100f)] public float obstacleLossPercent = 10f;
        public float invulnerability = 1f;

        [Header("Defense (hold)")]
        [Tooltip("Speed lost per second when the defense starts.")]
        public float drainMin = 0.1f;
        [Tooltip("Speed lost per second after Drain Ramp Time.")]
        public float drainMax = 0.5f;
        [Min(0.01f)] public float drainRampTime = 4f;

        [Header("Parry (tap)")]
        public float parryGain = 0.2f;
        [Tooltip("Seconds before impact in which a parry connects.")]
        public float parryWindow = 1f;

        [Header("Input")]
        public float tapMaxTime = 0.22f;
        [Tooltip("Swipe length that changes lane, as a fraction of the screen's short side.")]
        [Range(0.01f, 0.3f)] public float swipeFraction = 0.06f;
        [Tooltip("Extra drag needed to change lane again without lifting the finger.")]
        [Range(0.1f, 0.6f)] public float repeatSwipeFraction = 0.33f;

        [Header("Lanes")]
        public float laneWidth = 1.6f;
        public float entitySize = 0.44f;
        [Tooltip("Visual slide speed. The lane itself changes instantly.")]
        public float laneSlideSpeed = 25f;

        [Header("Spawning (distances in units)")]
        public float firstRowDistance = 1.2f;
        public float minRowGap = 2.2f;
        public float maxRowGap = 3.6f;
        [Range(0f, 1f)] public float twoEntityChance = 0.4f;
        [Range(0f, 1f)] public float enemyChance = 0.55f;
        [Tooltip("Entities are recycled this far below the dragon.")]
        public float despawnDistance = 4f;

        public float LaneX(int lane) => (lane - (LaneCount - 1) * 0.5f) * laneWidth;

        public float ScrollSpeed(float speed, float time) =>
            baseScroll * speed * (scale + scaleRamp * time / rampInterval) / 50f;

        public float MinSpeedAt(float time) => minSpeed + minSpeedRamp * Mathf.Floor(time / rampInterval);

        public float DefenseDrain(float holdTime) => Mathf.Lerp(drainMin, drainMax, holdTime / drainRampTime);
    }
}
