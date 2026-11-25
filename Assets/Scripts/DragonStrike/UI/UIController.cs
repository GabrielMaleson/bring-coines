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

        [Header("Menu")]
        [SerializeField] TMP_Text menuRecordText;
        [SerializeField] Button playButton;

        [Header("HUD")]
        [SerializeField] TMP_Text hudTimeText;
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

        GameManager game;
        string reviveLabel;

        public void Init(GameManager game)
        {
            this.game = game;
            reviveLabel = reviveButtonLabel.text;

            playButton.onClick.AddListener(game.StartRun);
            pauseButton.onClick.AddListener(game.Pause);
            resumeButton.onClick.AddListener(game.Resume);
            giveUpButton.onClick.AddListener(game.QuitToMenu);
            reviveButton.onClick.AddListener(game.RequestRevive);
            retryButton.onClick.AddListener(game.StartRun);
            defeatMenuButton.onClick.AddListener(game.QuitToMenu);

            game.StateChanged += OnStateChanged;
        }

        void OnDestroy()
        {
            if (game != null) game.StateChanged -= OnStateChanged;
        }

        public void RefreshHud() => hudTimeText.text = FormatTime(game.ElapsedTime);

        public void RefreshDefeat(bool adPending, string status)
        {
            string record = game.IsNewRecord
                ? "<color=#ffd34d>Novo recorde!</color>"
                : $"Recorde: {FormatTime(GameManager.BestTime)}";
            defeatStatsText.text =
                $"Tempo: {FormatTime(game.ElapsedTime)}\n{record}\nInimigos derrotados: {game.EnemiesDefeated}";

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

        void OnStateChanged(GameState state)
        {
            menuPanel.SetActive(state == GameState.Menu);
            hudPanel.SetActive(state == GameState.Playing || state == GameState.Paused);
            pausePanel.SetActive(state == GameState.Paused);
            defeatPanel.SetActive(state == GameState.Defeated);

            switch (state)
            {
                case GameState.Menu:
                    menuRecordText.text = $"Recorde: {FormatTime(GameManager.BestTime)}";
                    break;
                case GameState.Playing:
                    RefreshHud();
                    break;
                case GameState.Defeated:
                    RefreshDefeat(false, "");
                    break;
            }
        }
    }
}
