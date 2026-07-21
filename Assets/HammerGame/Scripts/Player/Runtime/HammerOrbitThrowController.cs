using System.Collections;
using System.Collections.Generic;
using HammerGame.Core.Damage;
using HammerGame.Core.Events;
using HammerGame.Core.Flow;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

namespace HammerGame.Player
{
    public sealed class HammerOrbitThrowController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform orbitAnchor;
        [SerializeField] private Rigidbody2D hammerBody;
        [SerializeField] private Collider2D hammerCollider;
        [SerializeField] private LineRenderer tetherRenderer;
        [SerializeField] private EdgeCollider2D tetherCollider;
        [SerializeField] private PlayerMovement2D movement;
        [SerializeField] private InputActionReference throwAction;

        [Header("Orbit")]
        [SerializeField, Min(0.01f)] private float orbitRadius = 1.5f;
        [SerializeField, Min(0f)] private float initialSpinSpeed = 90f;
        [SerializeField, Min(0f)] private float spinAcceleration = 45f;
        [SerializeField, Min(0f)] private float maximumSpinSpeed = 540f;
        [SerializeField, Min(0f)] private float poweredDamageThreshold = 360f;

        [Header("Throw")]
        [SerializeField] private HammerThrowProfile normalThrow = new HammerThrowProfile();
        [SerializeField] private HammerThrowProfile bossThrow = new HammerThrowProfile();
        [SerializeField] private bool useBossThrowProfile;
        [SerializeField, Min(0f)] private float returnDelay = 0.25f;

        [Header("Collision and Damage")]
        [SerializeField] private LayerMask obstacleLayers;
        [SerializeField, Min(0f)] private float baseDamage = 10f;
        [SerializeField] private string damageKind = "hammer";

        [Header("Events")]
        [SerializeField] private HammerThrowEventChannel throwEvents;
        [SerializeField] private UnityEvent<Vector2> explosionVisual = new UnityEvent<Vector2>();

        private readonly HashSet<Collider2D> damagedColliders = new HashSet<Collider2D>();
        private HammerMotionModel model;
        private Coroutine returnRoutine;
        private bool keyboardThrowWasPressed;

        public HammerMotionState State => model?.State ?? HammerMotionState.Orbiting;
        public float SpinSpeed => model?.SpinSpeed ?? 0f;
        public bool IsPowered => model != null && model.IsPowered;

        private Transform Anchor => orbitAnchor != null ? orbitAnchor : transform;
        private HammerThrowProfile ActiveProfile => useBossThrowProfile ? bossThrow : normalThrow;

        private void Awake()
        {
            model = new HammerMotionModel(initialSpinSpeed, spinAcceleration, maximumSpinSpeed, poweredDamageThreshold);
            movement = movement != null ? movement : GetComponent<PlayerMovement2D>();
            ConfigurePhysicsReferences();
            UpdateOrbitPosition();
            UpdateTether();
        }

        private void OnEnable()
        {
            throwAction?.action.Enable();
        }

        private void OnDisable()
        {
            throwAction?.action.Disable();
            if (returnRoutine != null)
            {
                StopCoroutine(returnRoutine);
                returnRoutine = null;
            }
        }

        private void Update()
        {
            if (ReadThrowPressed())
            {
                TryThrow(movement != null ? movement.FacingDirection : Vector2.right);
            }
        }

        private void FixedUpdate()
        {
            if (model.State == HammerMotionState.Orbiting)
            {
                model.TickOrbit(Time.fixedDeltaTime);
                UpdateOrbitPosition();
            }
            else if (model.State == HammerMotionState.Flying)
            {
                var distance = model.TickFlight(Time.fixedDeltaTime, ActiveProfile);
                hammerBody.MovePosition(hammerBody.position + model.ThrowDirection * distance);
                if (model.State == HammerMotionState.Landed)
                {
                    ExplodeAndReturn(hammerBody.position);
                }
            }

            UpdateTether();
        }

        public bool TryThrow(Vector2 direction)
        {
            if (!model.StartThrow(direction, ActiveProfile))
            {
                return false;
            }

            damagedColliders.Clear();
            RaiseThrowEvent(HammerThrowPhase.Started, Anchor.position);
            RaiseThrowEvent(HammerThrowPhase.Released, hammerBody.position);
            return true;
        }

        public void SetBossThrowProfile(bool enabled)
        {
            useBossThrowProfile = enabled;
        }

        public void RedirectActiveThrow(Vector2 direction)
        {
            model?.RedirectThrow(direction);
        }

        public void HandleContact(HammerContactPart part, Collider2D other, Vector2 point)
        {
            if (other == null || other == hammerCollider || other == tetherCollider)
            {
                return;
            }

            if (other.transform == transform || other.transform.IsChildOf(transform))
            {
                return;
            }

            if (part == HammerContactPart.Hammer && model.State == HammerMotionState.Flying && TryDamage(other, point))
            {
                return;
            }

            if (IsInLayerMask(other.gameObject.layer, obstacleLayers))
            {
                model.ReverseOrbit();
                if (model.State == HammerMotionState.Flying && ActiveProfile.StopOnObstacle && model.Land())
                {
                    RaiseThrowEvent(HammerThrowPhase.Impacted, point);
                    ExplodeAndReturn(point);
                }
                return;
            }
        }

        private bool TryDamage(Collider2D other, Vector2 point)
        {
            if (!damagedColliders.Add(other))
            {
                return true;
            }

            var receiver = other.GetComponentInParent<IDamageReceiver>();
            if (receiver == null || !receiver.CanReceiveDamage)
            {
                return false;
            }

            var damage = new DamageInfo(baseDamage * model.DamageMultiplier, gameObject, point, model.ThrowDirection, damageKind);
            var result = receiver.ReceiveDamage(damage);
            if (!result.Accepted)
            {
                return false;
            }

            RaiseThrowEvent(HammerThrowPhase.Impacted, point);
            if (!ActiveProfile.StopOnDamageHit || model.Land())
            {
                ExplodeAndReturn(point);
            }

            return true;
        }

        private void ExplodeAndReturn(Vector2 point)
        {
            if (returnRoutine != null)
            {
                return;
            }

            RaiseThrowEvent(HammerThrowPhase.Exploded, point);
            explosionVisual?.Invoke(point);
            returnRoutine = StartCoroutine(ReturnToOrbit());
        }

        private IEnumerator ReturnToOrbit()
        {
            if (returnDelay > 0f)
            {
                yield return new WaitForSeconds(returnDelay);
            }

            model.ResetToOrbit(model.OrbitAngleDegrees);
            damagedColliders.Clear();
            UpdateOrbitPosition();
            UpdateTether();
            returnRoutine = null;
        }

        private void RaiseThrowEvent(HammerThrowPhase phase, Vector2 position)
        {
            throwEvents?.Raise(new HammerThrowEvent(
                phase,
                gameObject,
                position,
                model.ThrowDirection,
                model.SpinSpeed,
                model.TargetDistance,
                useBossThrowProfile));
        }

        private void UpdateOrbitPosition()
        {
            if (hammerBody == null)
            {
                return;
            }

            var radians = model.OrbitAngleDegrees * Mathf.Deg2Rad;
            var offset = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * orbitRadius;
            hammerBody.MovePosition((Vector2)Anchor.position + offset);
            hammerBody.MoveRotation(model.OrbitAngleDegrees);
        }

        private void UpdateTether()
        {
            if (hammerBody == null)
            {
                return;
            }

            var start = (Vector2)Anchor.position;
            var end = hammerBody.position;
            if (tetherRenderer != null)
            {
                tetherRenderer.useWorldSpace = true;
                tetherRenderer.positionCount = 2;
                tetherRenderer.SetPosition(0, start);
                tetherRenderer.SetPosition(1, end);
            }

            if (tetherCollider != null)
            {
                tetherCollider.points = new[]
                {
                    (Vector2)tetherCollider.transform.InverseTransformPoint(start),
                    (Vector2)tetherCollider.transform.InverseTransformPoint(end)
                };
            }
        }

        private void ConfigurePhysicsReferences()
        {
            if (hammerBody != null)
            {
                hammerBody.bodyType = RigidbodyType2D.Kinematic;
                hammerBody.gravityScale = 0f;
                hammerBody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }

            if (hammerCollider != null)
            {
                hammerCollider.isTrigger = true;
            }

            if (tetherCollider != null)
            {
                tetherCollider.isTrigger = true;
            }
        }

        private bool ReadThrowPressed()
        {
            if (throwAction != null)
            {
                return throwAction.action.WasPressedThisFrame();
            }

            var keyboard = Keyboard.current;
            var pressed = keyboard != null && keyboard.spaceKey.isPressed;
            var justPressed = pressed && !keyboardThrowWasPressed;
            keyboardThrowWasPressed = pressed;
            return justPressed;
        }

        private static bool IsInLayerMask(int layer, LayerMask mask)
        {
            return (mask.value & (1 << layer)) != 0;
        }
    }
}
