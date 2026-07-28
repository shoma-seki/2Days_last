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
        [Header("接触通知（通常は変更不要）")]
        [SerializeField, Tooltip("接触情報を渡すPlayer側のHammer Orbit Throw Controllerです。")]
        private HammerOrbitThrowController controller;
        [SerializeField, Tooltip("このオブジェクトがハンマー本体か、プレイヤーとハンマーを結ぶ紐かを指定します。")]
        private HammerContactPart contactPart;

        public void Configure(HammerOrbitThrowController owner, HammerContactPart part)
        {
            controller = owner;
            contactPart = part;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            //Debug.Log(
            //    $"[HammerContact] {contactPart} が {other.name} " +
            //    $"(Layer: {LayerMask.LayerToName(other.gameObject.layer)}) とTrigger接触しました。",
            //    this);
            controller?.HandleContact(contactPart, other, other.ClosestPoint(transform.position));
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            //Debug.Log(
            //    $"[HammerContact] {contactPart} が {collision.collider.name} " +
            //    $"(Layer: {LayerMask.LayerToName(collision.gameObject.layer)}) とCollision接触しました。",
            //    this);
            var point = collision.contactCount > 0 ? collision.GetContact(0).point : (Vector2)transform.position;
            controller?.HandleContact(contactPart, collision.collider, point);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            controller?.HandleContactExit(contactPart, other);
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            controller?.HandleContactExit(contactPart, collision.collider);
        }
    }
}
