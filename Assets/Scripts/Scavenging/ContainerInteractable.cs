using System.Collections.Generic;
using UnityEngine;

namespace CatchUp
{
    public sealed class ContainerInteractable : MonoBehaviour
    {
        internal SpawnPoint Point { get; private set; }
        internal Rect Area { get; private set; }
        internal Vector2 Anchor { get; private set; }
        internal List<ItemDefinition> Contents { get; } = new List<ItemDefinition>();

        internal void Initialize(SpawnPoint point, Rect area, Vector2 anchor)
        {
            Point = point;
            Area = area;
            Anchor = anchor;
            transform.position = anchor;
        }

        internal bool Contains(Vector2 point) => Area.Contains(point) ||
            (point - Anchor).sqrMagnitude <= 0.28f * 0.28f;
    }
}
