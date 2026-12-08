using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ParryDragon
{
    public class RunnerUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] GameObject menuPanel;
        [SerializeField] GameObject hudPanel;
        [SerializeField] GameObject pausePanel;
        [SerializeField] GameObject endPanel;

        [Header("Menu")]
        [SerializeField] TMP_Text menuInfoText;
        [SerializeField] Button startButton;

        [Header("HUD")]
        [SerializeField] TMP_Text speedText;
        [SerializeField] TMP_Text minSpeedText;
        [SerializeField] TMP_Text timeText;
        [SerializeField] TMP_Text maxSpeedText;
        [SerializeField] TMP_Text goalText;
        [SerializeField] TMP_Text hintText;
        [SerializeField] RectTransform progressFill;
        [SerializeField] RectTransform minSpeedMarker;
        [SerializeField] CanvasGroup dangerOverlay;
        [SerializeField] Button pauseButton;
        [SerializeField] Color speedColor = new Color32(0xe8, 0xea, 0xf0, 0xff);
        [SerializeField] Color dangerColor = new Color32(0xff, 0x6b, 0x6b, 0xff);

        [Header("Pause")]
        [SerializeField] Button resumeButton;
        [SerializeField] Button pauseRestartButton;

        [Header("End")]
        [SerializeField] TMP_Text endTitleText;
        [SerializeField] TMP_Text endStatsText;
        [SerializeField] Button retryButton;

        RunnerGame game;
        RunnerConfig config;
        Camera uiCamera;
        int shownTenths;

        public void Init(RunnerGame game, RunnerConfig config)
        {
            this.game = game;
            this.config = config;

            var canvas = pauseButton.GetComponentInParent<Canvas>(true).rootCanvas;
            uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

            startButton.onClick.AddListener(game.StartRun);
            pauseButton.onClick.AddListener(game.Pause);
            resumeButton.onClick.AddListener(game.Resume);
            pauseRestartButton.onClick.AddListener(game.StartRun);
            retryButton.onClick.AddListener(game.StartRun);

            menuInfoText.text = Format(
                "Sua velocidade é a sua vida.\n" +
                "Chegue a <b>{0:0.##}x</b> para vencer.\n" +
                "Abaixo do mínimo você é capturado.\n\n" +
                "<b>Deslize</b> para os lados: trocar de linha\n" +
                "<b>Toque</b>: parry no inimigo próximo (+{1:0.0#}x)\n" +
                "<b>Segure</b>: defender (gasta velocidade)",
                config.winSpeed, config.parryGain);
            goalText.text = Format("Meta {0:0.##}x", config.winSpeed);
        }

        public bool IsBlockingPointer(Vector2 screenPosition) =>
            pauseButton.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pauseButton.transform, screenPosition, uiCamera);

        public void ShowState(RunState state)
        {
            menuPanel.SetActive(state == RunState.Menu);
            hudPanel.SetActive(state != RunState.Menu);
            pausePanel.SetActive(state == RunState.Paused);
            endPanel.SetActive(false);
            pauseButton.gameObject.SetActive(state == RunState.Playing);
            shownTenths = -1;
            if (state != RunState.Menu) RefreshHud();
        }

        public void ShowEndPanel()
        {
            endTitleText.text = game.State == RunState.Won ? "Vitória!" : "Capturado";
            endStatsText.text = Format(
                "Você sobreviveu por <b>{0}</b>\nVelocidade final: {1:0.00}x\nVelocidade máxima: {2:0.00}x",
                FormatTime(game.ElapsedTime), game.Speed, game.MaxSpeed);
            endPanel.SetActive(true);
        }

        public void RefreshHud()
        {
            float danger = game.Danger;
            speedText.SetText("{0:2}x", game.Speed);
            speedText.color = danger > 0f ? dangerColor : speedColor;
            minSpeedText.SetText("{0:2}x", game.MinSpeed);
            maxSpeedText.SetText("Máx {0:2}x", game.MaxSpeed);
            hintText.text = game.Hint;

            int tenths = Mathf.FloorToInt(game.ElapsedTime * 10f);
            if (tenths != shownTenths)
            {
                shownTenths = tenths;
                timeText.text = FormatTime(game.ElapsedTime);
            }

            float fill = Mathf.Clamp01(game.Speed / config.winSpeed);
            progressFill.anchorMax = new Vector2(fill, progressFill.anchorMax.y);
            float marker = Mathf.Clamp01(game.MinSpeed / config.winSpeed);
            minSpeedMarker.anchorMin = new Vector2(marker, minSpeedMarker.anchorMin.y);
            minSpeedMarker.anchorMax = new Vector2(marker, minSpeedMarker.anchorMax.y);

            dangerOverlay.alpha = danger * (0.75f + 0.25f * Mathf.Sin(game.ElapsedTime * 10f));
        }

        static string FormatTime(float seconds)
        {
            int tenths = Mathf.FloorToInt(seconds * 10f);
            return $"{tenths / 600:00}:{tenths % 600 / 10:00}.{tenths % 10}";
        }

        static string Format(string format, params object[] args) =>
            string.Format(CultureInfo.InvariantCulture, format, args);
    }
}
