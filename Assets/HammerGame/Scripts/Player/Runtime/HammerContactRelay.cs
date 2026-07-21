using UnityEngine;

namespace HammerGame.Player
{
    public enum HammerContactPart
    {
        Hammer,
        Tether
    }

    public sealed class HammerContactRelay : MonoBehaviour
    {
        [SerializeField] private HammerOrbitThrowController controller;
        [SerializeField] private HammerContactPart contactPart;

        public void Configure(HammerOrbitThrowController owner, HammerContactPart part)
        {
            controller = owner;
            contactPart = part;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            controller?.HandleContact(contactPart, other, other.ClosestPoint(transform.position));
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            var point = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2)transform.position;
            controller?.HandleContact(contactPart, collision.collider, point);
        }
    }
}
