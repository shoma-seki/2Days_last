using UnityEditor;
using UnityEngine;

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
