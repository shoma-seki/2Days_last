using HammerGame.Camera.Prediction;
using HammerGame.Core.Flow;
using NUnit.Framework;
using UnityEngine;

namespace HammerGame.Camera.Tests
{
    public sealed class LandingCrosshair2DTests
    {
        [Test]
        public void ExpectedDistance_PlacesReticleAtThrowEndpoint()
        {
            var source = new GameObject("Landing crosshair test source");
            var crosshairObject = new GameObject("Landing crosshair test reticle");

            try
            {
                var body = source.AddComponent<Rigidbody2D>();
                body.gravityScale = 0f;
                body.position = new Vector2(1f, 2f);
                var crosshair = crosshairObject.AddComponent<LandingCrosshair2D>();

                crosshair.ApplyThrowEvent(new HammerThrowEvent(
                    HammerThrowPhase.Released,
                    source,
                    body.position,
                    Vector2.right,
                    0f,
                    4f,
                    false));
                crosshairObject.SendMessage("LateUpdate");

                Assert.That(crosshair.PredictionActive, Is.True);
                Assert.That(crosshair.HasPrediction, Is.True);
                Assert.That(crosshair.LastPrediction.Point.x, Is.EqualTo(5f).Within(0.001f));
                Assert.That(crosshair.LastPrediction.Point.y, Is.EqualTo(2f).Within(0.001f));
            }
            finally
            {
                Object.DestroyImmediate(crosshairObject);
                Object.DestroyImmediate(source);
            }
        }

        [Test]
        public void TerminalEvent_HidesAndClearsPrediction()
        {
            var crosshairObject = new GameObject("Landing crosshair terminal test");

            try
            {
                var crosshair = crosshairObject.AddComponent<LandingCrosshair2D>();
                crosshair.ApplyThrowEvent(new HammerThrowEvent(
                    HammerThrowPhase.Released,
                    crosshairObject,
                    Vector2.zero,
                    Vector2.right,
                    0f,
                    2f,
                    false));
                crosshair.ApplyThrowEvent(new HammerThrowEvent(
                    HammerThrowPhase.Impacted,
                    crosshairObject,
                    Vector2.right * 2f,
                    Vector2.right,
                    0f,
                    2f,
                    false));

                Assert.That(crosshair.PredictionActive, Is.False);
                Assert.That(crosshair.HasPrediction, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(crosshairObject);
            }
        }
    }
}
