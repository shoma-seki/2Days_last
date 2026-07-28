using System.Collections.Generic;
using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using HammerGame.Stage.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace HammerGame.Stage.Editor
{
    [InitializeOnLoad]
    public static class StagePrefabBuilder
    {
        private const string Data = "Assets/HammerGame/Data/Stage";
        private const string Prefabs = "Assets/HammerGame/Prefabs/Stage";

        static StagePrefabBuilder()
        {
            EditorApplication.delayCall += BuildEnemiesWhenReady;
        }

        private static void BuildEnemiesWhenReady()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/MeleeEnemy.prefab") != null &&
                AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/RangedEnemy.prefab") != null &&
                AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/EnemyProjectile.prefab") != null)
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += BuildEnemiesWhenReady;
                return;
            }

            Build();
        }

        [MenuItem("Hammer Game/Stage/Build Placeholder Assets")]
        public static void Build()
        {
            EnsureFolder("Assets/HammerGame", "Data");
            EnsureFolder("Assets/HammerGame/Data", "Stage");
            EnsureFolder("Assets/HammerGame", "Prefabs");
            EnsureFolder("Assets/HammerGame/Prefabs", "Stage");

            var inputThrows = GetOrCreateAsset<HammerThrowEventChannel>(Data + "/HammerThrowEvents.asset");
            var directedThrows = GetOrCreateAsset<HammerThrowEventChannel>(Data + "/BossDirectedThrowEvents.asset");
            var transitions = GetOrCreateAsset<StageTransitionEventChannel>(Data + "/StageTransitionEvents.asset");
            var deaths = GetOrCreateAsset<PlayerDeathEventChannel>(Data + "/PlayerDeathEvents.asset");
            var respawns = GetOrCreateAsset<RespawnEventChannel>(Data + "/RespawnEvents.asset");
            var stageState = GetOrCreateAsset<StageRuntimeState>(Data + "/StageRuntimeState.asset");

            var bossPrefab = BuildBossPrefab(directedThrows);
            var projectilePrefab = BuildProjectilePrefab();
            var meleeEnemyPrefab = BuildEnemyPrefab("MeleeEnemy", false, projectilePrefab);
            var rangedEnemyPrefab = BuildEnemyPrefab("RangedEnemy", true, projectilePrefab);
            var stagePrefab = BuildStageContentPrefab(meleeEnemyPrefab, rangedEnemyPrefab);
            var definition = GetOrCreateAsset<StageDefinition>(Data + "/Stage01.asset");
            definition.Configure("stage-01", stagePrefab, new Vector2(-6f, -2f), Vector2.zero, 12f);
            EditorUtility.SetDirty(definition);

            var sequence = GetOrCreateAsset<StageSequence>(Data + "/StageSequence.asset");
            sequence.Configure(new List<StageDefinition> { definition }, false);
            EditorUtility.SetDirty(sequence);

            BuildMainRigPrefab(
                bossPrefab,
                sequence,
                stageState,
                inputThrows,
                directedThrows,
                transitions,
                deaths,
                respawns);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Hammer Game placeholder stage assets built under " + Data + " and " + Prefabs + ".");
        }

        private static GameObject BuildBossPrefab(HammerThrowEventChannel directedThrows)
        {
            var root = new GameObject("BossPlaceholder");
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            renderer.color = new Color(0.55f, 0.12f, 0.16f);
            root.transform.localScale = new Vector3(3f, 3f, 1f);
            var health = root.AddComponent<BossHealthReceiver>();
            SetObjectReference(health, "directedThrowEvents", directedThrows);
            SetObjectReference(health, "damageClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HammerGame/Audio/enemy_damage.mp3"));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/BossPlaceholder.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildProjectilePrefab()
        {
            var root = new GameObject("EnemyProjectile", typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D));
            var renderer = root.GetComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            renderer.color = new Color(1f, 0.65f, 0.08f);
            root.transform.localScale = Vector3.one * 0.35f;
            root.GetComponent<CircleCollider2D>().isTrigger = true;
            root.AddComponent<EnemyProjectile2D>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/EnemyProjectile.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildEnemyPrefab(string name, bool ranged, GameObject projectilePrefab)
        {
            var root = new GameObject(name, typeof(SpriteRenderer), typeof(Rigidbody2D), typeof(CircleCollider2D));
            var renderer = root.GetComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            renderer.color = ranged ? new Color(0.28f, 0.35f, 0.95f) : new Color(0.9f, 0.25f, 0.18f);
            root.GetComponent<CircleCollider2D>().radius = 0.45f;
            var health = root.AddComponent<EnemyHealthReceiver>();
            SetObjectReference(health, "damageClip", AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/HammerGame/Audio/enemy_damage.mp3"));

            EnemyAttack2D attack;
            if (ranged)
            {
                var projectileAttack = root.AddComponent<EnemyProjectileAttack2D>();
                SetObjectReference(projectileAttack, "projectilePrefab", projectilePrefab.GetComponent<EnemyProjectile2D>());
                SetFloat(projectileAttack, "projectileSpeed", 8f);
                attack = projectileAttack;
            }
            else
            {
                attack = root.AddComponent<EnemyMeleeAttack2D>();
            }

            var brain = root.AddComponent<EnemyBrain2D>();
            SetObjectReference(brain, "attack", attack);
            SetFloat(brain, "pursuitRange", ranged ? 12f : 9f);
            SetFloat(brain, "attackRange", ranged ? 6f : 1.5f);
            SetFloat(brain, "minimumDistance", 2.5f);
            SetFloat(brain, "attackCooldown", ranged ? 2f : 1.1f);
            SetFloat(brain, "movementSpeed", ranged ? 2.2f : 3.2f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/" + name + ".prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildStageContentPrefab(GameObject meleeEnemyPrefab, GameObject rangedEnemyPrefab)
        {
            var root = new GameObject("Stage01Content");
            var anchors = root.AddComponent<StageLayoutAnchors>();
            var stageOrigin = CreateMarker(root.transform, "StageOrigin", Vector2.zero, Color.green);
            var start = CreateMarker(root.transform, "PlayerStart", new Vector2(-6f, -2f), Color.cyan);
            var aimArea = CreateMarker(root.transform, "BossThrowArea", Vector2.zero, new Color(1f, 0.75f, 0.1f));
            var aimCollider = aimArea.AddComponent<BoxCollider2D>();
            aimCollider.isTrigger = true;
            aimCollider.size = new Vector2(24f, 24f);
            anchors.Configure(start.transform, aimArea.transform, 12f, stageOrigin.transform);

            var route = new GameObject("RoutePlaceholder");
            route.transform.SetParent(root.transform, false);
            var routeRenderer = route.AddComponent<SpriteRenderer>();
            routeRenderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            routeRenderer.color = new Color(0.18f, 0.24f, 0.28f);
            route.transform.position = new Vector3(0f, -3f, 0f);
            route.transform.localScale = new Vector3(18f, 1f, 1f);

            CreateWall(root.transform, "PathfindingWall", new Vector2(0f, -0.5f), new Vector2(0.8f, 4.5f));
            InstantiateStageEnemy(meleeEnemyPrefab, root.transform, "MeleeEnemy", new Vector2(3f, -2f));
            InstantiateStageEnemy(rangedEnemyPrefab, root.transform, "RangedEnemy", new Vector2(6f, 1.5f));

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/Stage01Content.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateWall(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var wall = new GameObject(name, typeof(SpriteRenderer), typeof(BoxCollider2D));
            wall.transform.SetParent(parent, false);
            wall.transform.position = position;
            wall.transform.localScale = new Vector3(size.x, size.y, 1f);
            var renderer = wall.GetComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
            renderer.color = new Color(0.34f, 0.38f, 0.42f);
        }

        private static void InstantiateStageEnemy(GameObject prefab, Transform parent, string name, Vector2 position)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            instance.transform.position = position;
        }

        private static void BuildMainRigPrefab(
            GameObject bossPrefab,
            StageSequence sequence,
            StageRuntimeState stageState,
            HammerThrowEventChannel inputThrows,
            HammerThrowEventChannel directedThrows,
            StageTransitionEventChannel transitions,
            PlayerDeathEventChannel deaths,
            RespawnEventChannel respawns)
        {
            var root = new GameObject("StageMainRig");
            var content = new GameObject("LoadedContent").transform;
            content.SetParent(root.transform, false);
            var playerStartProxy = new GameObject("PlayerReferencePlaceholder").transform;
            playerStartProxy.SetParent(root.transform, false);

            var boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab);
            boss.name = "BossPersistent";
            boss.transform.SetParent(root.transform, false);
            boss.transform.position = new Vector3(8f, 0f, 0f);

            var gate = root.AddComponent<StageProgressGate>();
            var bridge = root.AddComponent<BossThrowAimBridge>();
            SetObjectReference(bridge, "bossTarget", boss.transform);
            SetObjectReference(bridge, "inputThrowEvents", inputThrows);
            SetObjectReference(bridge, "directedThrowEvents", directedThrows);

            var canvas = CreateCanvas(root.transform);
            var fade = CreateFade(canvas.transform);
            BuildHud(canvas.transform, boss.GetComponent<BossHealthReceiver>(), directedThrows);

            var controller = root.AddComponent<StageProgressionController>();
            SetObjectReference(controller, "sequence", sequence);
            SetObjectReference(controller, "stageState", stageState);
            SetObjectReference(controller, "progressGate", gate);
            SetObjectReference(controller, "contentParent", content);
            SetObjectReference(controller, "player", playerStartProxy);
            SetObjectReference(controller, "bossThrowAimBridge", bridge);
            SetObjectReference(controller, "fadeCanvasGroup", fade);
            SetObjectReference(controller, "transitionEvents", transitions);
            SetObjectReference(controller, "playerDeathEvents", deaths);
            SetObjectReference(controller, "respawnEvents", respawns);

            PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/StageMainRig.prefab");
            Object.DestroyImmediate(root);
        }

        private static Canvas CreateCanvas(Transform parent)
        {
            var canvasObject = new GameObject("StageCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            return canvas;
        }

        private static CanvasGroup CreateFade(Transform parent)
        {
            var fade = CreateImage(parent, "TransitionFade", Color.black);
            Stretch(fade.rectTransform);
            fade.raycastTarget = false;
            var group = fade.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            return group;
        }

        private static void BuildHud(Transform parent, BossHealthReceiver health, HammerThrowEventChannel throws)
        {
            var hud = new GameObject("StageHud", typeof(RectTransform));
            hud.transform.SetParent(parent, false);
            Stretch(hud.GetComponent<RectTransform>());

            var distanceText = CreateText(hud.transform, "DistanceText", "DIST 0.0 m", 32, TextAnchor.UpperLeft);
            SetRect(distanceText.rectTransform, new Vector2(24f, -24f), new Vector2(420f, 64f), new Vector2(0f, 1f));
            var distance = hud.AddComponent<ThrowDistanceDisplay>();
            SetObjectReference(distance, "throwEvents", throws);
            SetObjectReference(distance, "distanceText", distanceText);

            var barRoot = new GameObject("BossHealthBar", typeof(RectTransform));
            barRoot.transform.SetParent(hud.transform, false);
            SetRect(barRoot.GetComponent<RectTransform>(), new Vector2(-24f, -24f), new Vector2(620f, 76f), new Vector2(1f, 1f));
            var background = CreateImage(barRoot.transform, "Background", new Color(0.08f, 0.08f, 0.08f, 0.9f));
            Stretch(background.rectTransform);
            var delayed = CreateImage(barRoot.transform, "DelayedFill", new Color(1f, 0.72f, 0.1f));
            Stretch(delayed.rectTransform, 6f);
            var immediate = CreateImage(barRoot.transform, "ImmediateFill", new Color(0.75f, 0.08f, 0.12f));
            Stretch(immediate.rectTransform, 6f);
            var healthText = CreateText(barRoot.transform, "HealthText", "BOSS 100 / 100", 26, TextAnchor.MiddleCenter);
            Stretch(healthText.rectTransform);

            var display = hud.AddComponent<BossHealthDisplay>();
            SetObjectReference(display, "healthSource", health);
            SetObjectReference(display, "immediateFill", immediate);
            SetObjectReference(display, "delayedFill", delayed);
            SetObjectReference(display, "healthText", healthText);
        }

        private static GameObject CreateMarker(Transform parent, string name, Vector2 position, Color color)
        {
            var marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.position = position;
            var renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            renderer.color = color;
            return marker;
        }

        private static Image CreateImage(Transform parent, string name, Color color)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            gameObject.transform.SetParent(parent, false);
            var image = gameObject.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static Text CreateText(Transform parent, string name, string value, int size, TextAnchor alignment)
        {
            var gameObject = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            gameObject.transform.SetParent(parent, false);
            var text = gameObject.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            return text;
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static void SetRect(RectTransform rect, Vector2 position, Vector2 size, Vector2 anchor)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static T GetOrCreateAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void SetObjectReference(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetFloat(Object target, string propertyName, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(propertyName).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string parent, string child)
        {
            var path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }
    }
}
