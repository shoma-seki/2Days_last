using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using UnityEngine;

namespace HammerGame.Camera.Prediction
{
    [DefaultExecutionOrder(100)]
    [DisallowMultipleComponent]
    public sealed class LandingCrosshair2D : MonoBehaviour
    {
        [Header("イベント参照")]
        [SerializeField, Tooltip("通常のハンマー投擲の開始・終了を受信するイベントです。")]
        private HammerThrowEventChannel hammerThrowEvents;
        [SerializeField, Tooltip("ボス方向などへ補正された投擲を受信するイベントです。未設定でも通常投擲のレティクルは表示されます。")]
        private HammerThrowEventChannel correctedThrowEvents;

        [Header("投擲元")]
        [SerializeField, Tooltip("着地点予測に使用するハンマーのRigidbody2Dです。")]
        private Rigidbody2D hammerBodyOverride;

        [SerializeField, Min(0f), Tooltip("Rigidbody2Dから速度を取得できない場合に使う仮の初速です。")]
        private float fallbackLaunchSpeed = 15f;
        [SerializeField, Min(0.01f), Tooltip("投擲イベントに距離情報がない場合に使う仮の飛行時間です。")]
        private float fallbackFlightTime = 1f;
        [SerializeField, Min(0f), Tooltip("これ未満の速度は停止扱いにして予測を終了します。")]
        private float minimumVelocity = 0.05f;

        [Header("着地点予測")]
        [SerializeField, Min(0.001f), Tooltip("軌道計算を何秒刻みで行うかを指定します。小さいほど高精度ですが計算量が増えます。")]
        private float predictionStep = 0.05f;
        [SerializeField, Min(0.01f), Tooltip("着地点を探す最大予測時間（秒）です。")]
        private float maximumPredictionTime = 5f;
        [SerializeField, Tooltip("着地点として衝突判定するレイヤーです。")]
        private LayerMask collisionLayers = ~0;
        [SerializeField, Tooltip("有効にするとPhysics 2Dのプロジェクト重力を使用します。")]
        private bool useProjectGravity = true;
        [SerializeField, Tooltip("プロジェクト重力を使わない場合の予測用重力です。")]
        private Vector2 customGravity = new Vector2(0f, -9.81f);

        [Header("表示")]
        [SerializeField, Tooltip("着地点マーカーを描画するSprite Rendererです。")]
        private SpriteRenderer crosshairRenderer;
        [SerializeField, Tooltip("指定すると着地点マーカーのSpriteを置き換えます。")]
        private Sprite replacementSprite;
        [SerializeField, Tooltip("着地点マーカーの色と透明度です。")]
        private Color color = new Color(1f, 0.25f, 0.15f, 0.9f);
        [SerializeField, Min(0.01f), Tooltip("着地点マーカーのワールド座標上の大きさです。")]
        private float worldSize = 0.75f;
        [SerializeField, Tooltip("着地点マーカーの描画順です。大きいほど手前に表示されます。")]
        private int sortingOrder = 100;
        [SerializeField, Tooltip("衝突地点が見つからない場合も最大予測位置へマーカーを表示します。")]
        private bool showMaximumRangeWhenNoHit = true;
        private readonly PhysicsTrajectoryCollisionQuery2D collisionQuery = new PhysicsTrajectoryCollisionQuery2D();
        private Rigidbody2D activeBody;
        private Transform activeRoot;
        private Vector2 predictionOrigin;
        private Vector2 eventPosition;
        private Vector2 eventVelocity;
        private float expectedDistance;
        private bool predictionActive;
        private bool hasPrediction;
        private Sprite generatedSprite;
        private Texture2D generatedTexture;

        public bool PredictionActive => predictionActive;
        public bool HasPrediction => hasPrediction;
        public TrajectoryPredictionResult LastPrediction { get; private set; }

        private void Awake()
        {
            EnsureRenderer();
            ApplyViewSettings();
            SetVisible(false);
        }

        private void OnEnable()
        {
            if (hammerThrowEvents != null)
            {
                hammerThrowEvents.Raised += OnHammerThrow;
            }

            if (correctedThrowEvents != null && correctedThrowEvents != hammerThrowEvents)
            {
                correctedThrowEvents.Raised += OnHammerThrow;
            }

        }

        private void OnDisable()
        {
            if (hammerThrowEvents != null)
            {
                hammerThrowEvents.Raised -= OnHammerThrow;
            }

            if (correctedThrowEvents != null && correctedThrowEvents != hammerThrowEvents)
            {
                correctedThrowEvents.Raised -= OnHammerThrow;
            }

            predictionActive = false;
            hasPrediction = false;
            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (generatedSprite != null)
            {
                Destroy(generatedSprite);
            }

            if (generatedTexture != null)
            {
                Destroy(generatedTexture);
            }
        }

        private void LateUpdate()
        {
            if (!predictionActive)
            {
                return;
            }

            var origin = activeBody != null ? activeBody.position : eventPosition;
            var velocity = activeBody != null && activeBody.linearVelocity.sqrMagnitude >= minimumVelocity * minimumVelocity
                ? activeBody.linearVelocity
                : eventVelocity;
            if (expectedDistance > 0f && eventVelocity.sqrMagnitude > 0f)
            {
                // ハンマーはゲーム側で直線移動させるため、物理速度の向きではなく投擲イベントの補正済み方向を優先する。
                velocity = eventVelocity.normalized * Mathf.Max(velocity.magnitude, eventVelocity.magnitude);
            }

            var gravity = useProjectGravity ? Physics2D.gravity * (activeBody != null ? activeBody.gravityScale : 1f) : customGravity;
            var predictionTime = maximumPredictionTime;
            if (expectedDistance > 0f)
            {
                var travelledDistance = Vector2.Distance(predictionOrigin, origin);
                var remainingDistance = Mathf.Max(0f, expectedDistance - travelledDistance);
                var speed = velocity.magnitude;
                predictionTime = speed >= minimumVelocity
                    ? Mathf.Min(maximumPredictionTime, remainingDistance / speed)
                    : 0f;
            }

            LastPrediction = predictionTime > 0f
                ? TrajectoryPredictor2D.Predict(
                    origin,
                    velocity,
                    gravity,
                    predictionStep,
                    predictionTime,
                    collisionLayers,
                    activeRoot,
                    collisionQuery)
                : new TrajectoryPredictionResult(origin, 0f, false);
            hasPrediction = true;

            transform.position = new Vector3(LastPrediction.Point.x, LastPrediction.Point.y, transform.position.z);
            SetVisible(LastPrediction.Hit || showMaximumRangeWhenNoHit);
        }

        public void ApplyThrowEvent(HammerThrowEvent throwEvent)
        {
            switch (throwEvent.Phase)
            {
                case HammerThrowPhase.Started:
                case HammerThrowPhase.Released:
                    activeBody = ResolveBody(throwEvent.Source);
                    activeRoot = activeBody != null ? activeBody.transform.root : throwEvent.Source != null ? throwEvent.Source.transform.root : null;
                    eventPosition = throwEvent.Position;
                    predictionOrigin = throwEvent.Position;
                    var direction = throwEvent.Direction.sqrMagnitude > 0f ? throwEvent.Direction.normalized : Vector2.right;
                    var inferredSpeed = throwEvent.ExpectedDistance > 0f
                        ? throwEvent.ExpectedDistance / Mathf.Max(0.01f, fallbackFlightTime)
                        : fallbackLaunchSpeed;
                    eventVelocity = direction * inferredSpeed;
                    expectedDistance = throwEvent.ExpectedDistance;
                    predictionActive = true;
                    hasPrediction = false;
                    break;

                case HammerThrowPhase.Impacted:
                case HammerThrowPhase.Exploded:
                case HammerThrowPhase.Cancelled:
                    predictionActive = false;
                    hasPrediction = false;
                    activeBody = null;
                    activeRoot = null;
                    expectedDistance = 0f;
                    SetVisible(false);
                    break;
            }
        }

        private Rigidbody2D ResolveBody(GameObject source)
        {
            if (hammerBodyOverride != null)
            {
                return hammerBodyOverride;
            }

            if (source != null && source.TryGetComponent<Rigidbody2D>(out var sourceBody))
            {
                return sourceBody;
            }

            return null;
        }

        private void EnsureRenderer()
        {
            if (crosshairRenderer == null)
            {
                crosshairRenderer = GetComponent<SpriteRenderer>();
            }

            if (crosshairRenderer == null)
            {
                crosshairRenderer = gameObject.AddComponent<SpriteRenderer>();
            }

            if (replacementSprite != null)
            {
                crosshairRenderer.sprite = replacementSprite;
            }
            else if (crosshairRenderer.sprite == null)
            {
                generatedTexture = CreateCrosshairTexture(32, 3);
                generatedSprite = Sprite.Create(generatedTexture, new Rect(0f, 0f, 32f, 32f), Vector2.one * 0.5f, 32f);
                generatedSprite.name = "Generated Camera Crosshair";
                crosshairRenderer.sprite = generatedSprite;
            }
        }

        private void ApplyViewSettings()
        {
            if (crosshairRenderer == null)
            {
                return;
            }

            crosshairRenderer.color = color;
            crosshairRenderer.sortingOrder = sortingOrder;
            transform.localScale = Vector3.one * worldSize;
        }

        private void SetVisible(bool visible)
        {
            if (crosshairRenderer != null)
            {
                crosshairRenderer.enabled = visible;
            }
        }

        private static Texture2D CreateCrosshairTexture(int size, int thickness)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Generated Camera Crosshair Texture",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            var pixels = new Color32[size * size];
            var center = size / 2;
            var radius = size / 3;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = Mathf.Abs(x - center);
                    var dy = Mathf.Abs(y - center);
                    var onHorizontal = dy < thickness && dx >= radius / 2 && dx <= radius;
                    var onVertical = dx < thickness && dy >= radius / 2 && dy <= radius;
                    pixels[y * size + x] = onHorizontal || onVertical
                        ? new Color32(255, 255, 255, 255)
                        : new Color32(255, 255, 255, 0);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnHammerThrow(HammerThrowEvent throwEvent) => ApplyThrowEvent(throwEvent);
    }
}
