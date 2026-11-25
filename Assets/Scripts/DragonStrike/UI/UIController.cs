using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DragonStrike
{
    public class UIController : MonoBehaviour
    {
        public const string AdUnavailableMessage = "Anúncio indisponível. Tente novamente.";
        public const string AdSkippedMessage = "Assista até o fim para reviver.";
        const string AdLoadingLabel = "Carregando anúncio...";

        [Header("Panels")]
        [SerializeField] GameObject menuPanel;
        [SerializeField] GameObject hudPanel;
        [SerializeField] GameObject pausePanel;
        [SerializeField] GameObject defeatPanel;
        [SerializeField] GameObject levelCompletePanel;

        [Header("Menu")]
        [SerializeField] TMP_Text menuLevelText;
        [SerializeField] TMP_Text menuRecordText;
        [SerializeField] Button playButton;

        [Header("HUD")]
        [SerializeField] TMP_Text hudScoreText;
        [SerializeField] TMP_Text hudTimeText;
        [SerializeField] TMP_Text hudComboText;
        [SerializeField] Button pauseButton;

        [Header("Pause")]
        [SerializeField] Button resumeButton;
        [SerializeField] Button giveUpButton;

        [Header("Defeat")]
        [SerializeField] TMP_Text defeatStatsText;
        [SerializeField] TMP_Text defeatStatusText;
        [SerializeField] Button reviveButton;
        [SerializeField] TMP_Text reviveButtonLabel;
        [SerializeField] Button retryButton;
        [SerializeField] Button defeatMenuButton;

        [Header("Level Complete")]
        [SerializeField] TMP_Text levelCompleteStatsText;
        [SerializeField] Button nextLevelButton;
        [SerializeField] Button levelCompleteMenuButton;

        GameManager game;
        Camera uiCamera;
        string reviveLabel;

        public void Init(GameManager game)
        {
            this.game = game;
            reviveLabel = reviveButtonLabel.text;

            var canvas = pauseButton.GetComponentInParent<Canvas>(true).rootCanvas;
            uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;

            playButton.onClick.AddListener(game.Play);
            pauseButton.onClick.AddListener(game.Pause);
            resumeButton.onClick.AddListener(game.Resume);
            giveUpButton.onClick.AddListener(game.QuitToMenu);
            reviveButton.onClick.AddListener(game.RequestRevive);
            retryButton.onClick.AddListener(game.Retry);
            defeatMenuButton.onClick.AddListener(game.QuitToMenu);
            nextLevelButton.onClick.AddListener(game.NextLevel);
            levelCompleteMenuButton.onClick.AddListener(game.QuitToMenu);

            game.StateChanged += OnStateChanged;
        }

        void OnDestroy()
        {
            if (game != null) game.StateChanged -= OnStateChanged;
        }

        public bool IsBlockingPointer(Vector2 screenPosition) =>
            pauseButton.gameObject.activeInHierarchy &&
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)pauseButton.transform, screenPosition, uiCamera);

        public void RefreshHud()
        {
            hudScoreText.text = game.Score.ToString();
            hudTimeText.text = FormatTime(game.ElapsedTime);
            hudComboText.text = game.Combo >= 2 ? $"Combo x{game.Combo}" : "";
        }

        public void RefreshDefeat(bool adPending, string status)
        {
            defeatStatsText.text = RunStats();
            reviveButton.gameObject.SetActive(game.CanRevive);
            reviveButton.interactable = !adPending;
            reviveButtonLabel.text = adPending ? AdLoadingLabel : reviveLabel;
            retryButton.interactable = !adPending;
            defeatMenuButton.interactable = !adPending;
            defeatStatusText.text = status;
        }

        public static string FormatTime(float seconds)
        {
            int tenths = Mathf.Max(0, Mathf.FloorToInt(seconds * 10f));
            return $"{tenths / 600:00}:{tenths % 600 / 10:00}.{tenths % 10}";
        }

        string RunStats()
        {
            string record = game.IsNewRecord
                ? "<color=#ffd34d>Novo recorde!</color>"
                : $"Recorde: {game.BestScore}";
            return $"Pontuação: {game.Score}\n{record}\n" +
                   $"Tempo: {FormatTime(game.ElapsedTime)}\n" +
                   $"Inimigos derrotados: {game.EnemiesDefeated}\n" +
                   $"Maior combo: x{game.MaxCombo}";
        }

        void OnStateChanged(GameState state)
        {
            menuPanel.SetActive(state == GameState.Menu);
            hudPanel.SetActive(state == GameState.Playing || state == GameState.Paused);
            pausePanel.SetActive(state == GameState.Paused);
            defeatPanel.SetActive(state == GameState.Defeated);
            levelCompletePanel.SetActive(state == GameState.LevelComplete);

            switch (state)
            {
                case GameState.Menu:
                    var level = game.UnlockedLevel;
                    menuLevelText.text = $"{level.worldName} - {level.levelName}";
                    menuRecordText.text = $"Recorde: {game.BestScoreFor(level)}";
                    break;
                case GameState.Playing:
                    RefreshHud();
                    break;
                case GameState.Defeated:
                    RefreshDefeat(false, "");
                    break;
                case GameState.LevelComplete:
                    levelCompleteStatsText.text = RunStats();
                    nextLevelButton.gameObject.SetActive(game.HasNextLevel);
                    break;
            }
        }
    }
}
