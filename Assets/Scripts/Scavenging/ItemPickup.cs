using UnityEngine;

namespace CatchUp
{
    public sealed class ItemPickup : MonoBehaviour
    {
        internal const float Size = 0.38f;
        internal ItemDefinition Item { get; private set; }
        internal SpriteRenderer Outline { private get; set; }
        internal Vector2 Position => transform.position;

        internal void Initialize(ItemDefinition item) => Item = item;
        internal void Highlight(bool visible) => Outline.enabled = visible;
        internal bool Contains(Vector2 point) =>
            Mathf.Abs(point.x - Position.x) <= Size * 0.6f &&
            Mathf.Abs(point.y - Position.y) <= Size * 0.6f;
    }
}
