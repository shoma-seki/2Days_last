using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HammerGame.Player.Editor
{
    public static class PlayerRigPrefabBuilder
    {
        private const string PrefabPath = "Assets/HammerGame/Prefabs/Player/PlayerRig.prefab";

        [MenuItem("Tools/Hammer Game/Build Player Rig Prefab")]
        public static void Build()
        {
            EnsureFolder("Assets/HammerGame", "Prefabs");
            EnsureFolder("Assets/HammerGame/Prefabs", "Player");

            var root = new GameObject("PlayerRig");
            try
            {
                var player = new GameObject("Player");
                player.transform.SetParent(root.transform, false);
                var body = player.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Dynamic;
                body.gravityScale = 0f;
                body.freezeRotation = false;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;

                var bodyCollider = player.AddComponent<CircleCollider2D>();
                bodyCollider.radius = 0.45f;
                var bodyRenderer = player.AddComponent<SpriteRenderer>();
                bodyRenderer.sprite = LoadPlaceholderSprite();
                bodyRenderer.color = new Color(0.2f, 0.7f, 1f, 1f);

                var movement = player.AddComponent<PlayerMovement2D>();
                var life = player.AddComponent<PlayerLifeRespawnBridge>();
                var controller = player.AddComponent<HammerOrbitThrowController>();
                var fuseDisplay = player.AddComponent<HammerFuseCountdownDisplay>();
                fuseDisplay.Bind(controller);
                var countdownText = CreateFuseCountdownUi(root.transform);
                ConfigureFuseDisplay(fuseDisplay, controller, countdownText);

                var anchor = new GameObject("OrbitAnchor").transform;
                anchor.SetParent(player.transform, false);

                var hammer = new GameObject("Hammer");
                hammer.transform.SetParent(root.transform, false);
                var hammerBody = hammer.AddComponent<Rigidbody2D>();
                hammerBody.bodyType = RigidbodyType2D.Kinematic;
                hammerBody.gravityScale = 0f;
                var hammerCollider = hammer.AddComponent<CircleCollider2D>();
                hammerCollider.radius = 0.3f;
                hammerCollider.isTrigger = true;
                var hammerRenderer = hammer.AddComponent<SpriteRenderer>();
                hammerRenderer.sprite = LoadPlaceholderSprite();
                hammerRenderer.color = new Color(1f, 0.55f, 0.15f, 1f);
                hammerRenderer.sortingOrder = 2;
                var hammerRelay = hammer.AddComponent<HammerContactRelay>();

                var tether = new GameObject("Tether");
                tether.transform.SetParent(root.transform, false);
                var tetherBody = tether.AddComponent<Rigidbody2D>();
                tetherBody.bodyType = RigidbodyType2D.Kinematic;
                tetherBody.gravityScale = 0f;
                var line = tether.AddComponent<LineRenderer>();
                line.positionCount = 2;
                line.useWorldSpace = true;
                line.startWidth = 0.08f;
                line.endWidth = 0.08f;
                line.sortingOrder = 1;
                line.material = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Line.mat");
                var tetherCollider = tether.AddComponent<EdgeCollider2D>();
                tetherCollider.edgeRadius = 0.04f;
                tetherCollider.isTrigger = true;
                var tetherRelay = tether.AddComponent<HammerContactRelay>();

                ConfigureController(controller, anchor, hammerBody, hammerRenderer, hammerCollider, line, tetherCollider, movement);
                ConfigureAudio(controller, life);
                hammerRelay.Configure(controller, HammerContactPart.Hammer);
                tetherRelay.Configure(controller, HammerContactPart.Tether);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"Built replaceable player rig prefab at {PrefabPath}. Assign obstacle layers and Core event/state assets in the Inspector.", life);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void ConfigureController(
            HammerOrbitThrowController controller,
            Transform anchor,
            Rigidbody2D hammerBody,
            SpriteRenderer hammerRenderer,
            Collider2D hammerCollider,
            LineRenderer line,
            EdgeCollider2D tetherCollider,
            PlayerMovement2D movement)
        {
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("orbitAnchor").objectReferenceValue = anchor;
            serialized.FindProperty("hammerBody").objectReferenceValue = hammerBody;
            serialized.FindProperty("hammerRenderer").objectReferenceValue = hammerRenderer;
            serialized.FindProperty("normalHammerSprite").objectReferenceValue = hammerRenderer.sprite;
            serialized.FindProperty("hammerCollider").objectReferenceValue = hammerCollider;
            serialized.FindProperty("tetherRenderer").objectReferenceValue = line;
            serialized.FindProperty("tetherCollider").objectReferenceValue = tetherCollider;
            serialized.FindProperty("movement").objectReferenceValue = movement;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Sprite LoadPlaceholderSprite()
        {
            return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        }

        [MenuItem("Tools/Hammer Game/Player Rigに爆発カウントダウンUIを配置")]
        private static void EnsureFuseCountdownUiInPrefab()
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath))
            {
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var player = root.transform.Find("Player");
                var controller = player != null ? player.GetComponent<HammerOrbitThrowController>() : null;
                if (player == null || controller == null)
                {
                    return;
                }

                var display = player.GetComponent<HammerFuseCountdownDisplay>();
                var canvas = root.transform.Find("FuseCountdownCanvas");
                if (display != null && canvas != null)
                {
                    return;
                }

                display = display != null ? display : player.gameObject.AddComponent<HammerFuseCountdownDisplay>();
                var countdownText = canvas != null
                    ? canvas.GetComponentInChildren<Text>(true)
                    : CreateFuseCountdownUi(root.transform);
                ConfigureFuseDisplay(display, controller, countdownText);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static Text CreateFuseCountdownUi(Transform parent)
        {
            var canvasObject = new GameObject(
                "FuseCountdownCanvas",
                typeof(RectTransform),
                typeof(Canvas),
                typeof(CanvasScaler));
            canvasObject.transform.SetParent(parent, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            var panel = new GameObject(
                "FuseCountdownPanel",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image));
            panel.transform.SetParent(canvasObject.transform, false);
            var panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.one;
            panelRect.anchorMax = Vector2.one;
            panelRect.pivot = Vector2.one;
            panelRect.anchoredPosition = new Vector2(-40f, -40f);
            panelRect.sizeDelta = new Vector2(180f, 120f);
            panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.65f);

            var label = new GameObject(
                "CountdownText",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Text));
            label.transform.SetParent(panel.transform, false);
            var labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var text = label.GetComponent<Text>();
            text.text = "10";
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 72;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            return text;
        }

        private static void ConfigureFuseDisplay(
            HammerFuseCountdownDisplay display,
            HammerOrbitThrowController controller,
            Text countdownText)
        {
            var serialized = new SerializedObject(display);
            serialized.FindProperty("controller").objectReferenceValue = controller;
            serialized.FindProperty("countdownText").objectReferenceValue = countdownText;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureAudio(HammerOrbitThrowController controller, PlayerLifeRespawnBridge life)
        {
            var controllerSerialized = new SerializedObject(controller);
            controllerSerialized.FindProperty("normalRotationClip").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HammerGame/Audio/hammer_normal.mp3");
            controllerSerialized.FindProperty("fastRotationClip").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HammerGame/Audio/hammer_speed.mp3");
            controllerSerialized.FindProperty("rotationChangedClip").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HammerGame/Audio/rotateChange.mp3");
            controllerSerialized.FindProperty("explosionClip").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HammerGame/Audio/explode.wav");
            controllerSerialized.ApplyModifiedPropertiesWithoutUndo();

            var lifeSerialized = new SerializedObject(life);
            lifeSerialized.FindProperty("deathClip").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HammerGame/Audio/player_death.mp3");
            lifeSerialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string parent, string child)
        {
            var path = $"{parent}/{child}";
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
