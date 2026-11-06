using UnityEngine;
using UnityEngine.UI;

namespace DragonStrike
{
    /// <summary>
    /// Every screen for Variação A: main menu, HUD (time + pause button), pause screen and
    /// defeat screen (with the rewarded-ad revive). Built in code and driven by GameManager's state.
    /// </summary>
    public class UIController : MonoBehaviour
    {
        static readonly Color Overlay = new Color(0f, 0f, 0f, 0.7f);
        static readonly Color Primary = new Color(0.95f, 0.55f, 0.15f);
        static readonly Color Secondary = new Color(0.3f, 0.3f, 0.35f);
        static readonly Color AdColor = new Color(0.2f, 0.65f, 0.3f);

        GameManager game;

        RectTransform menuPanel, hudPanel, pausePanel, defeatPanel;
        Text menuRecordText;
        Text hudTimeText;
        Text defeatStatsText, defeatStatusText;
        Button reviveButton, retryButton, defeatMenuButton;

        public void Init(GameManager gm, GameConfig config)
        {
            game = gm;
            UIFactory.EnsureEventSystem();

            var canvas = UIFactory.CreateCanvas("UICanvas", transform);
            var safe = UIFactory.CreateRect("SafeArea", canvas.transform);
            safe.gameObject.AddComponent<SafeArea>();

            BuildHud(safe);
            BuildMenu(safe, config);
            BuildPause(safe);
            BuildDefeat(safe);

            game.StateChanged += OnStateChanged;
            OnStateChanged(game.State);
        }

        void OnDestroy()
        {
            if (game != null) game.StateChanged -= OnStateChanged;
        }

        // ---------- Build ----------

        void BuildHud(Transform root)
        {
            hudPanel = UIFactory.CreateRect("HUD", root);
            UIFactory.Stretch(hudPanel);

            hudTimeText = UIFactory.CreateText(hudPanel, "00:00.0", 72, Color.white);
            var t = (RectTransform)hudTimeText.transform;
            t.anchorMin = t.anchorMax = new Vector2(0.5f, 1f);
            t.pivot = new Vector2(0.5f, 1f);
            t.sizeDelta = new Vector2(500f, 120f);
            t.anchoredPosition = new Vector2(0f, -30f);
            var outline = hudTimeText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.6f);

            var pause = UIFactory.CreateButton(hudPanel, "II", game.Pause, new Color(0f, 0f, 0f, 0.45f), 140f, 64);
            var p = (RectTransform)pause.transform;
            p.anchorMin = p.anchorMax = new Vector2(1f, 1f);
            p.pivot = new Vector2(1f, 1f);
            p.sizeDelta = new Vector2(140f, 140f);
            p.anchoredPosition = new Vector2(-30f, -30f);
        }

        void BuildMenu(Transform root, GameConfig config)
        {
            menuPanel = UIFactory.CreatePanel("Menu", root, new Color(0f, 0f, 0f, 0.55f));
            var col = UIFactory.CreateColumn(menuPanel, 860f, 30f);

            UIFactory.CreateText(col, config.gameTitle, 110, Primary, height: 180f);
            UIFactory.CreateText(col, "Ajude o bebê dragão a fugir do reino!", 44, Color.white, height: 90f);
            menuRecordText = UIFactory.CreateText(col, "", 52, Color.white, height: 100f);
            UIFactory.CreateButton(col, "JOGAR", game.StartRun, Primary, 170f, 68);
            UIFactory.CreateText(col,
                "<color=#ff6b6b>Vermelho (losango)</color>: deslize para os LADOS (atacar)\n" +
                "<color=#6b9bff>Azul (círculo)</color>: deslize para CIMA/BAIXO (aparar)",
                40, new Color(1f, 1f, 1f, 0.9f), height: 160f).supportRichText = true;
        }

        void BuildPause(Transform root)
        {
            pausePanel = UIFactory.CreatePanel("Pause", root, Overlay);
            var col = UIFactory.CreateColumn(pausePanel, 760f, 30f);
            UIFactory.CreateText(col, "Pausado", 96, Color.white, height: 160f);
            UIFactory.CreateButton(col, "Continuar", game.Resume, Primary);
            UIFactory.CreateButton(col, "Desistir", game.QuitToMenu, Secondary);
        }

        void BuildDefeat(Transform root)
        {
            defeatPanel = UIFactory.CreatePanel("Defeat", root, Overlay);
            var col = UIFactory.CreateColumn(defeatPanel, 820f, 28f);
            UIFactory.CreateText(col, "Capturado!", 100, new Color(1f, 0.4f, 0.35f), height: 170f);
            defeatStatsText = UIFactory.CreateText(col, "", 50, Color.white, height: 200f);
            reviveButton = UIFactory.CreateButton(col, "Mais uma chance (anúncio)", game.RequestRevive, AdColor, 160f, 50);
            defeatStatusText = UIFactory.CreateText(col, "", 40, new Color(1f, 1f, 1f, 0.8f), height: 60f);
            retryButton = UIFactory.CreateButton(col, "Jogar de novo", game.StartRun, Primary);
            defeatMenuButton = UIFactory.CreateButton(col, "Menu", game.QuitToMenu, Secondary);
        }

        // ---------- State ----------

        void OnStateChanged(GameState state)
        {
            menuPanel.gameObject.SetActive(state == GameState.Menu);
            hudPanel.gameObject.SetActive(state == GameState.Playing || state == GameState.Paused);
            pausePanel.gameObject.SetActive(state == GameState.Paused);
            defeatPanel.gameObject.SetActive(state == GameState.Defeated);

            if (state == GameState.Menu)
                menuRecordText.text = $"Recorde: {FormatTime(SaveData.BestTime)}";

            if (state == GameState.Defeated)
                RefreshDefeat(adPending: false, status: "");
        }

        public void RefreshDefeat(bool adPending, string status)
        {
            string record = game.IsNewRecord ? "<color=#ffd34d>Novo recorde!</color>" : $"Recorde: {FormatTime(SaveData.BestTime)}";
            defeatStatsText.supportRichText = true;
            defeatStatsText.text =
                $"Tempo: {FormatTime(game.ElapsedTime)}\n" +
                $"{record}\n" +
                $"Inimigos derrotados: {game.EnemiesDefeated}";

            reviveButton.gameObject.SetActive(game.CanRevive);
            reviveButton.interactable = !adPending;
            UIFactory.SetButtonLabel(reviveButton, adPending ? "Carregando anúncio..." : "Mais uma chance (anúncio)");
            retryButton.interactable = !adPending;
            defeatMenuButton.interactable = !adPending;
            defeatStatusText.text = status;
        }

        void Update()
        {
            if (hudPanel.gameObject.activeSelf)
                hudTimeText.text = FormatTime(game.ElapsedTime);
        }

        public static string FormatTime(float seconds)
        {
            // Work in whole tenths so 59.96 shows as 00:59.9, never 00:60.0.
            int tenths = Mathf.Max(0, Mathf.FloorToInt(seconds * 10f));
            int minutes = tenths / 600;
            int secs = tenths % 600 / 10;
            int frac = tenths % 10;
            return $"{minutes:00}:{secs:00}.{frac}";
        }
    }
}
