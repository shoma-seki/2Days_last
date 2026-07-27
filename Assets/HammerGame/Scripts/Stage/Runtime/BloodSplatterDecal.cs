using UnityEngine;

namespace HammerGame.Stage
{
    /// <summary>Creates a 2D decal aligned with the direction of a killing blow.</summary>
    public static class BloodSplatterDecal
    {
        private const string ResourcePath = "Blood";
        private const float MinimumScale = 0.85f;
        private const float MaximumScale = 1.15f;
        private const int MinimumCount = 3;
        private const int MaximumCount = 5;
        private const float MinimumForwardOffset = 0.2f;
        private const float MaximumForwardOffset = 1.2f;
        private const float MaximumSideOffset = 0.35f;
        private const float MaximumAngleVariation = 12f;
        private const float Lifetime = 20f;
        // ステージの地面（Order in Layer = -97）の直後に描画する。
        private const int SortingOrder = -96;

        private static Sprite[] sprites;

        public static GameObject Spawn(Vector2 position, Vector2 direction, float sizeMultiplier = 1f)
        {
            if (sprites == null || sprites.Length == 0)
            {
                sprites = Resources.LoadAll<Sprite>(ResourcePath);
            }

            if (sprites.Length == 0)
            {
                Debug.LogWarning($"Blood decal sprites were not found in Resources/{ResourcePath}.");
                return null;
            }

            var impactDirection = direction.sqrMagnitude > 0.0001f
                ? direction.normalized
                : Vector2.right;
            var perpendicular = new Vector2(-impactDirection.y, impactDirection.x);
            var group = new GameObject("Blood Splatter Decals");
            group.transform.position = new Vector3(position.x, position.y, 0f);

            var count = Random.Range(MinimumCount, MaximumCount + 1);
            for (var i = 0; i < count; i++)
            {
                var decal = new GameObject($"Blood Splatter Decal {i + 1}");
                decal.transform.SetParent(group.transform, false);

                // Keep one decal at the impact point so the effect remains visible even
                // when the directional offsets place the other decals away from the target.
                var forwardOffset = i == 0
                    ? 0f
                    : Random.Range(MinimumForwardOffset, MaximumForwardOffset);
                var sideOffset = i == 0
                    ? 0f
                    : Random.Range(-MaximumSideOffset, MaximumSideOffset);
                var offset = impactDirection * forwardOffset + perpendicular * sideOffset;
                decal.transform.localPosition = new Vector3(offset.x, offset.y, 0f);

                var angle = Mathf.Atan2(impactDirection.y, impactDirection.x) * Mathf.Rad2Deg;
                decal.transform.localRotation = Quaternion.Euler(
                    0f,
                    0f,
                    angle + Random.Range(-MaximumAngleVariation, MaximumAngleVariation));

                var scale = Random.Range(MinimumScale, MaximumScale) * Mathf.Max(0.01f, sizeMultiplier);
                decal.transform.localScale = new Vector3(
                    scale,
                    Random.value < 0.5f ? scale : -scale,
                    1f);

                var renderer = decal.AddComponent<SpriteRenderer>();
                renderer.sprite = sprites[Random.Range(0, sprites.Length)];
                renderer.sortingOrder = SortingOrder;
            }

            Object.Destroy(group, Lifetime);
            return group;
        }
    }
}
