using UnityEngine;

namespace DragonStrike
{
    /// <summary>
    /// Press Play in any scene: if there's no GameManager, one is created and builds the game.
    /// Scenes then need no references to these scripts, which matters because this
    /// repo's .gitignore drops .meta files (and with them, script GUIDs).
    /// </summary>
    public static class Bootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (Object.FindAnyObjectByType<GameManager>() != null) return;

            var config = GameConfig.LoadOrDefault();
            if (!config.autoBootstrap) return;

            var go = new GameObject("DragonStrike");
            go.AddComponent<GameManager>().SetConfig(config);
        }
    }
}
