using System;
using System.IO;
using System.Linq;
using DragonStrike;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ParryDragon.EditorTools
{
    // Adds what the README's scene setup lists and the scene lacks. Existing objects,
    // values and references are left alone, so it is safe to run more than once.
    public static class PrototypeSceneSetup
    {
        const string ScenePath = "Assets/Scenes/Prototype.unity";
        const string PrefabFolder = "Assets/Prototype/Prefabs";
        const string PipelinePath = "Assets/Settings/UniversalRP.asset";
        const string RendererPath = "Assets/Settings/Renderer2D.asset";
        const string SpriteFolder = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/";
        const string ParticleMaterialPath =
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";
        const string TmpPackagePath = "Packages/com.unity.ugui/Package Resources/TMP Essential Resources.unitypackage";
        const string GameTitle = "Parry Dragon";

        static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        static readonly Vector2 TopRight = new Vector2(1f, 1f);
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        static Scene scene;
        static Sprite square;
        static Sprite circle;
        static Material spriteMaterial;
        static int added;

        [MenuItem("Tools/Parry Dragon/Complete Prototype Scene")]
        static void Run()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings", new[] { "Assets" }).Length > 0)
            {
                Build();
                return;
            }

            AssetDatabase.importPackageCompleted += OnTmpImported;
            AssetDatabase.importPackageFailed += OnTmpFailed;
            AssetDatabase.ImportPackage(Path.GetFullPath(TmpPackagePath), false);
        }

        [MenuItem("Tools/Parry Dragon/Complete Prototype Scene", true)]
        static bool CanRun() => !EditorApplication.isPlayingOrWillChangePlaymode;

        static void OnTmpImported(string package)
        {
            StopListening();
            EditorApplication.delayCall += Build;
        }

        static void OnTmpFailed(string package, string error)
        {
            StopListening();
            Debug.LogError($"Prototype setup: could not import TMP Essentials. {error}");
        }

        static void StopListening()
        {
            AssetDatabase.importPackageCompleted -= OnTmpImported;
            AssetDatabase.importPackageFailed -= OnTmpFailed;
        }

        static void Build()
        {
            scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                scene = EditorSceneManager.OpenScene(ScenePath);
            }
            SceneManager.SetActiveScene(scene);

            var config = AssetDatabase.FindAssets("t:RunnerConfig")
                .Select(guid => AssetDatabase.LoadAssetAtPath<RunnerConfig>(AssetDatabase.GUIDToAssetPath(guid)))
                .FirstOrDefault();
            var camera = FindInScene<Camera>();
            var road = FindInScene<RoadScroller>();
            var dragon = FindRoot("Dragon");
            Require(config, "a RunnerConfig asset");
            Require(camera, "a camera");
            Require(road, "the road (RoadScroller)");
            Require(dragon, "the Dragon object");
            var dragonBody = Require(FindChild(dragon.transform, "Body"), "Dragon/Body").GetComponent<SpriteRenderer>();

            square = Load<Sprite>(SpriteFolder + "Square.png");
            circle = Load<Sprite>(SpriteFolder + "Circle.png");
            spriteMaterial = dragonBody.sharedMaterial;
            added = 0;

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Complete Prototype Scene");
            int undoGroup = Undo.GetCurrentGroup();

            SetupPipeline();
            SetupLight();
            var player = SetupDragon(dragon, dragonBody);
            var spawner = SetupSpawner();
            var feedback = SetupFeedback(camera);
            var ui = SetupUI();

            var game = FindOrCreateRoot<RunnerGame>("Game", Vector3.zero);
            Assign(game, "config", config);
            Assign(game, "player", player);
            Assign(game, "spawner", spawner);
            Assign(game, "road", road);
            Assign(game, "feedback", feedback);
            Assign(game, "ui", ui);

            Undo.CollapseUndoOperations(undoGroup);
            AssetDatabase.SaveAssets();
            if (added > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log($"Prototype setup: done, {added} additions. Scene saved. Press Play to test.");
        }

        static void SetupPipeline()
        {
            var pipeline = Load<UniversalRenderPipelineAsset>(PipelinePath);
            var renderer = Load<ScriptableObject>(RendererPath);

            var pipelineData = new SerializedObject(pipeline);
            AssignIfEmpty(pipelineData.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0), renderer);
            pipelineData.ApplyModifiedProperties();

            var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = quality.FindProperty("m_QualitySettings");
            for (int i = 0; i < levels.arraySize; i++)
                AssignIfEmpty(levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline"), pipeline);
            quality.ApplyModifiedProperties();

            if (GraphicsSettings.defaultRenderPipeline != null) return;
            GraphicsSettings.defaultRenderPipeline = pipeline;
            added++;
        }

        static void SetupLight()
        {
            if (FindInScene<Light2D>() != null) return;
            FindOrCreateRoot<Light2D>("Global Light 2D", Vector3.zero).lightType = Light2D.LightType.Global;
        }

        static RunnerPlayer SetupDragon(GameObject dragon, SpriteRenderer body)
        {
            var shield = SpriteChild(dragon.transform, "Shield", circle, 0.7f, new Color32(0xBB, 0xF7, 0xD0, 90), 9);
            var flash = SpriteChild(dragon.transform, "ParryFlash", circle, 1f, new Color32(0xFF, 0xD1, 0x66, 150), 8);

            var player = Ensure<RunnerPlayer>(dragon);
            Assign(player, "body", body);
            Assign(player, "shield", shield.gameObject);
            Assign(player, "parryFlash", flash);
            return player;
        }

        static LaneSpawner SetupSpawner()
        {
            var enemy = EntityPrefab("Enemy", LaneEntityType.Enemy, circle, new Color32(0xE5, 0x38, 0x3B, 0xFF));
            var obstacle = EntityPrefab("Obstacle", LaneEntityType.Obstacle, square, new Color32(0x8D, 0x93, 0xA0, 0xFF));

            var spawner = FindOrCreateRoot<LaneSpawner>("Spawner", new Vector3(0f, 6.5f, 0f));
            Assign(spawner, "enemyPrefab", enemy);
            Assign(spawner, "obstaclePrefab", obstacle);
            return spawner;
        }

        static LaneEntity EntityPrefab(string name, LaneEntityType type, Sprite sprite, Color color)
        {
            string path = $"{PrefabFolder}/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<LaneEntity>(path);
            if (existing != null) return existing;

            if (!AssetDatabase.IsValidFolder(PrefabFolder)) AssetDatabase.CreateFolder("Assets/Prototype", "Prefabs");

            var root = new GameObject(name);
            try
            {
                var entity = root.AddComponent<LaneEntity>();
                var data = new SerializedObject(entity);
                data.FindProperty("type").intValue = (int)type;
                data.FindProperty("body").objectReferenceValue = NewSprite(root.transform, "Body", sprite, 0.44f, color, 5);
                if (type == LaneEntityType.Enemy)
                {
                    data.FindProperty("parryZone").objectReferenceValue = NewSprite(
                        root.transform, "ParryZone", square, 0.44f, new Color32(0xE5, 0x38, 0x3B, 0x38), 0);
                }
                data.ApplyModifiedPropertiesWithoutUndo();
                added++;
                return PrefabUtility.SaveAsPrefabAsset(root, path).GetComponent<LaneEntity>();
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        static RunnerFeedback SetupFeedback(Camera camera)
        {
            var feedback = FindOrCreateRoot<RunnerFeedback>("Feedback", Vector3.zero);
            if (!feedback.TryGetComponent(out AudioSource audio))
            {
                audio = Ensure<AudioSource>(feedback.gameObject);
                audio.playOnAwake = false;
            }

            Assign(feedback, "gameCamera", camera);
            Assign(feedback, "audioSource", audio);
            Assign(feedback, "parryBurst", Burst(feedback.transform, "ParryBurst", 20, new Color32(0xFF, 0xD1, 0x66, 0xFF)));
            Assign(feedback, "hitBurst", Burst(feedback.transform, "HitBurst", 20, new Color32(0xFF, 0x6B, 0x6B, 0xFF)));
            Assign(feedback, "winBurst", Burst(feedback.transform, "WinBurst", 60, new Color32(0x4A, 0xDE, 0x80, 0xFF)));

            var data = new SerializedObject(feedback);
            var popups = data.FindProperty("popups");
            if (popups.arraySize < 3) popups.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                var slot = popups.GetArrayElementAtIndex(i);
                // Growing an array copies its last element into the new slots.
                for (int j = 0; j < i; j++)
                {
                    if (popups.GetArrayElementAtIndex(j).objectReferenceValue == slot.objectReferenceValue)
                        slot.objectReferenceValue = null;
                }
                if (slot.objectReferenceValue == null) AssignIfEmpty(slot, Popup(feedback.transform, $"Popup{i + 1}"));
            }
            data.ApplyModifiedProperties();
            return feedback;
        }

        static ParticleSystem Burst(Transform parent, string name, short count, Color color)
        {
            var child = FindChild(parent, name);
            if (child != null) return Ensure<ParticleSystem>(child.gameObject);

            var particles = Ensure<ParticleSystem>(NewObject(name, parent));
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = particles.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = 0.4f;
            main.startSpeed = 4f;
            main.startSize = 0.12f;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.2f;
            shape.rotation = Vector3.zero;

            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = Load<Material>(ParticleMaterialPath);
            renderer.sortingOrder = 20;
            return particles;
        }

        static PopupText Popup(Transform parent, string name)
        {
            var child = FindChild(parent, name);
            var popup = child != null ? child.gameObject : NewObject(name, parent, typeof(RectTransform));
            if (!popup.TryGetComponent(out TextMeshPro label))
            {
                label = Ensure<TextMeshPro>(popup);
                label.rectTransform.sizeDelta = new Vector2(4f, 1f);
                label.text = "PARRY";
                label.fontSize = 2.2f;
                label.alignment = TextAlignmentOptions.Center;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.sortingOrder = 30;
            }

            var component = Ensure<PopupText>(popup);
            Assign(component, "label", label);
            return component;
        }

        static RunnerUI SetupUI()
        {
            var ui = FindInScene<RunnerUI>();
            var canvas = ui != null ? ui.GetComponentInParent<Canvas>(true) : FindInScene<Canvas>();
            if (canvas == null)
            {
                var canvasObject = NewObject("Canvas", null, typeof(RectTransform));
                canvasObject.layer = LayerMask.NameToLayer("UI");
                canvas = Ensure<Canvas>(canvasObject);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = Ensure<CanvasScaler>(canvasObject);
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.matchWidthOrHeight = 0.5f;
            }
            Ensure<GraphicRaycaster>(canvas.gameObject);
            if (ui == null) ui = Ensure<RunnerUI>(canvas.gameObject);

            if (FindInScene<EventSystem>() == null)
                Ensure<InputSystemUIInputModule>(FindOrCreateRoot<EventSystem>("EventSystem", Vector3.zero).gameObject);

            var safeArea = Stretch(canvas.transform, "SafeArea");
            Ensure<SafeArea>(safeArea.gameObject);

            SetupHud(ui, Stretch(safeArea, "HUD"));
            SetupMenu(ui, Panel(safeArea, "Menu", true));
            SetupPause(ui, Panel(safeArea, "Pause", false));
            SetupEnd(ui, Panel(safeArea, "End", false));
            return ui;
        }

        static void SetupHud(RunnerUI ui, RectTransform hud)
        {
            Assign(ui, "hudPanel", hud.gameObject);

            var danger = StretchImage(hud, "DangerOverlay", new Color32(0xFF, 0x00, 0x00, 50));
            if (!danger.TryGetComponent(out CanvasGroup dangerGroup))
            {
                dangerGroup = Ensure<CanvasGroup>(danger.gameObject);
                dangerGroup.alpha = 0f;
                dangerGroup.blocksRaycasts = false;
                dangerGroup.interactable = false;
            }
            Assign(ui, "dangerOverlay", dangerGroup);

            var bar = TopStretchImage(hud, "TopBar", new Color32(0x08, 0x0A, 0x0F, 180), 0f, 0f, 290f);

            Text(bar, "SpeedLabel", "Velocidade", 32f, TopLeft, 40f, -15f, 300f, 45f);
            Text(bar, "MinSpeedLabel", "Mínimo", 32f, TopCenter, 0f, -15f, 300f, 45f);
            Text(bar, "TimeLabel", "Tempo", 32f, TopRight, -40f, -15f, 300f, 45f);
            Assign(ui, "speedText", Text(bar, "SpeedText", "1.00x", 88f, TopLeft, 40f, -60f, 360f, 100f));
            Assign(ui, "minSpeedText", Text(bar, "MinSpeedText", "0.80x", 60f, TopCenter, 0f, -60f, 260f, 100f));
            Assign(ui, "timeText", Text(bar, "TimeText", "00:00.0", 72f, TopRight, -40f, -60f, 330f, 100f));
            Assign(ui, "maxSpeedText", Text(bar, "MaxSpeedText", "Máx 1.00x", 32f, TopLeft, 40f, -165f, 400f, 45f));
            Assign(ui, "goalText", Text(bar, "GoalText", "Meta 10x", 32f, TopRight, -40f, -165f, 400f, 45f));

            var progress = TopStretchImage(bar, "ProgressBar", new Color32(0x3A, 0x42, 0x52, 0xFF), -225f, 40f, 30f);
            Assign(ui, "progressFill", StretchImage(progress, "Fill", new Color32(0x4A, 0xDE, 0x80, 0xFF)));
            Assign(ui, "minSpeedMarker", Marker(progress));

            Assign(ui, "hintText", Text(hud, "HintText", "", 44f, TopCenter, 0f, -420f, 1000f, 160f));
            Assign(ui, "pauseButton", MakeButton(hud, "PauseButton", "II", TopRight, -40f, -320f, 120f, 120f));
        }

        static void SetupMenu(RunnerUI ui, RectTransform menu)
        {
            Assign(ui, "menuPanel", menu.gameObject);
            Text(menu, "Title", GameTitle, 110f, Center, 0f, 560f, 1000f, 160f);
            Assign(ui, "menuInfoText", Text(menu, "InfoText", "", 44f, Center, 0f, 120f, 960f, 600f));
            Assign(ui, "startButton", MakeButton(menu, "StartButton", "Começar", Center, 0f, -420f, 520f, 150f));
        }

        static void SetupPause(RunnerUI ui, RectTransform pause)
        {
            Assign(ui, "pausePanel", pause.gameObject);
            Assign(ui, "resumeButton", MakeButton(pause, "ResumeButton", "Continuar", Center, 0f, 100f, 520f, 150f));
            Assign(ui, "pauseRestartButton", MakeButton(pause, "RestartButton", "Reiniciar", Center, 0f, -100f, 520f, 150f));
        }

        static void SetupEnd(RunnerUI ui, RectTransform end)
        {
            Assign(ui, "endPanel", end.gameObject);
            Assign(ui, "endTitleText", Text(end, "EndTitle", "Vitória!", 110f, Center, 0f, 360f, 1000f, 160f));
            Assign(ui, "endStatsText", Text(end, "EndStats", "", 48f, Center, 0f, 80f, 960f, 300f));
            Assign(ui, "retryButton", MakeButton(end, "RetryButton", "Reiniciar", Center, 0f, -260f, 520f, 150f));
        }

        static RectTransform Panel(RectTransform parent, string name, bool active)
        {
            bool isNew = FindChild(parent, name) == null;
            var panel = StretchImage(parent, name, new Color32(0x0A, 0x0C, 0x12, 210));
            if (isNew)
            {
                panel.GetComponent<Image>().raycastTarget = true;
                panel.gameObject.SetActive(active);
            }
            return panel;
        }

        static RectTransform Stretch(Transform parent, string name) =>
            Rect(parent, name, Vector2.zero, Vector2.one, Center, Vector2.zero, Vector2.zero);

        static RectTransform StretchImage(Transform parent, string name, Color color)
        {
            var rect = Stretch(parent, name);
            AddImage(rect, color);
            return rect;
        }

        static RectTransform TopStretchImage(
            Transform parent, string name, Color color, float y, float margin, float height)
        {
            var rect = Rect(parent, name, TopLeft, TopRight, TopCenter,
                new Vector2(0f, y), new Vector2(-2f * margin, height));
            AddImage(rect, color);
            return rect;
        }

        static RectTransform Marker(Transform parent)
        {
            var rect = Rect(parent, "MinMarker", Vector2.zero, TopLeft, Center, Vector2.zero, new Vector2(8f, 20f));
            AddImage(rect, new Color32(0xFF, 0x6B, 0x6B, 0xFF));
            return rect;
        }

        static void AddImage(RectTransform rect, Color color)
        {
            if (rect.TryGetComponent(out Image _)) return;
            var image = Ensure<Image>(rect.gameObject);
            image.color = color;
            image.raycastTarget = false;
        }

        static TMP_Text Text(Transform parent, string name, string text, float size, Vector2 anchor,
            float x, float y, float width, float height)
        {
            var rect = Rect(parent, name, anchor, anchor, anchor, new Vector2(x, y), new Vector2(width, height));
            if (rect.TryGetComponent(out TMP_Text existing)) return existing;

            var label = Ensure<TextMeshProUGUI>(rect.gameObject);
            label.text = text;
            label.fontSize = size;
            label.color = new Color32(0xE8, 0xEA, 0xF0, 0xFF);
            label.raycastTarget = false;
            label.alignment = anchor.x == 0f ? TextAlignmentOptions.Left
                : anchor.x == 1f ? TextAlignmentOptions.Right
                : TextAlignmentOptions.Center;
            return label;
        }

        static Button MakeButton(Transform parent, string name, string text, Vector2 anchor,
            float x, float y, float width, float height)
        {
            var rect = Rect(parent, name, anchor, anchor, anchor, new Vector2(x, y), new Vector2(width, height));
            if (rect.TryGetComponent(out Button existing)) return existing;

            AddImage(rect, new Color32(0x3A, 0x42, 0x52, 0xFF));
            var image = rect.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.raycastTarget = true;

            var button = Ensure<Button>(rect.gameObject);
            button.targetGraphic = image;
            // Space and Enter are gameplay keys, so buttons must not react to them.
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            Text(rect, "Label", text, 56f, Center, 0f, 0f, width, height);
            return button;
        }

        static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
            Vector2 position, Vector2 size)
        {
            var existing = FindChild(parent, name);
            if (existing != null) return (RectTransform)existing;

            var created = NewObject(name, parent, typeof(RectTransform));
            created.layer = LayerMask.NameToLayer("UI");
            var rect = (RectTransform)created.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static SpriteRenderer SpriteChild(Transform parent, string name, Sprite sprite, float scale, Color color, int order)
        {
            var existing = FindChild(parent, name);
            if (existing != null) return existing.GetComponent<SpriteRenderer>();

            var created = NewSprite(parent, name, sprite, scale, color, order);
            Undo.RegisterCreatedObjectUndo(created.gameObject, name);
            added++;
            return created;
        }

        static SpriteRenderer NewSprite(Transform parent, string name, Sprite sprite, float scale, Color color, int order)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localScale = new Vector3(scale, scale, 1f);
            var renderer = child.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = spriteMaterial;
            renderer.color = color;
            renderer.sortingOrder = order;
            return renderer;
        }

        static T FindOrCreateRoot<T>(string name, Vector3 position) where T : Component
        {
            var existing = FindInScene<T>();
            if (existing != null) return existing;

            var root = FindRoot(name);
            if (root == null)
            {
                root = NewObject(name, null);
                root.transform.position = position;
            }
            return Ensure<T>(root);
        }

        static GameObject NewObject(string name, Transform parent, params Type[] components)
        {
            var created = new GameObject(name, components);
            if (parent != null) created.transform.SetParent(parent, false);
            Undo.RegisterCreatedObjectUndo(created, name);
            added++;
            return created;
        }

        static T Ensure<T>(GameObject target) where T : Component
        {
            if (target.TryGetComponent(out T existing)) return existing;
            added++;
            return Undo.AddComponent<T>(target);
        }

        static void Assign(Object target, string field, Object value)
        {
            var data = new SerializedObject(target);
            var property = data.FindProperty(field);
            if (property == null) throw new InvalidOperationException($"{target.GetType().Name} has no field '{field}'.");
            AssignIfEmpty(property, value);
            data.ApplyModifiedProperties();
        }

        static void AssignIfEmpty(SerializedProperty property, Object value)
        {
            if (property.objectReferenceValue != null) return;
            property.objectReferenceValue = value;
            if (property.objectReferenceValue == null)
                throw new InvalidOperationException($"Could not assign '{property.propertyPath}'.");
            added++;
        }

        static T FindInScene<T>() where T : Component =>
            scene.GetRootGameObjects().Select(root => root.GetComponentInChildren<T>(true)).FirstOrDefault(c => c != null);

        static GameObject FindRoot(string name) =>
            scene.GetRootGameObjects().FirstOrDefault(root => SameName(root.name, name));

        static Transform FindChild(Transform parent, string name) =>
            parent.Cast<Transform>().FirstOrDefault(child => SameName(child.name, name));

        static bool SameName(string a, string b) =>
            string.Equals(a.Replace(" ", ""), b.Replace(" ", ""), StringComparison.OrdinalIgnoreCase);

        static T Load<T>(string path) where T : Object => Require(AssetDatabase.LoadAssetAtPath<T>(path), path);

        static T Require<T>(T value, string description) where T : Object
        {
            if (value == null) throw new InvalidOperationException($"Prototype setup stopped: missing {description}.");
            return value;
        }
    }
}
