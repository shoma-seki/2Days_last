using UnityEngine;

namespace HammerGame.Stage
{
    /// <summary>Creates a 2D decal aligned with the direction of a killing blow.</summary>
    public static class BloodSplatterDecal
    {
        private const string ResourcePath = "Blood";
        private const float MinimumScale = 0.85f;
        private const float MaximumScale = 1.15f;
        private const float Lifetime = 20f;
        private const int SortingOrder = 5;

        private static Sprite[] sprites;

        public static GameObject Spawn(Vector2 position, Vector2 direction)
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

            var decal = new GameObject("Blood Splatter Decal");
            decal.transform.position = new Vector3(position.x, position.y, 0f);

            var impactDirection = direction.sqrMagnitude > 0.0001f
                ? direction.normalized
                : Vector2.right;
            decal.transform.rotation = Quaternion.Euler(
                0f,
                0f,
                Mathf.Atan2(impactDirection.y, impactDirection.x) * Mathf.Rad2Deg);

            var scale = Random.Range(MinimumScale, MaximumScale);
            decal.transform.localScale = new Vector3(scale, Random.value < 0.5f ? scale : -scale, 1f);

            var renderer = decal.AddComponent<SpriteRenderer>();
            renderer.sprite = sprites[Random.Range(0, sprites.Length)];
            renderer.sortingOrder = SortingOrder;

            Object.Destroy(decal, Lifetime);
            return decal;
        }
    }
}
