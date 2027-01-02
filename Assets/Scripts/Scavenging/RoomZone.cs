using System;
using UnityEngine;

namespace CatchUp
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class RoomZone : MonoBehaviour
    {
        private Rect area;
        private Action<RoomZone> playerEntered;

        internal void Initialize(Rect roomArea, Action<RoomZone> onPlayerEntered)
        {
            area = roomArea;
            playerEntered = onPlayerEntered;
            BoxCollider2D zone = GetComponent<BoxCollider2D>();
            zone.size = roomArea.size;
            zone.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other) => ReportRoom(other);
        private void OnTriggerStay2D(Collider2D other) => ReportRoom(other);

        private void ReportRoom(Collider2D other)
        {
            Rigidbody2D body = other.attachedRigidbody;
            if (body != null && area.Contains(body.position) && body.TryGetComponent<PlayerController>(out _))
                playerEntered?.Invoke(this);
        }
    }
}
