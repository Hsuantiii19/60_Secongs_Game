using System.Collections.Generic;
using UnityEngine;

namespace CatchUp
{
    public sealed class ItemSpawnManager : MonoBehaviour
    {
        private readonly Dictionary<string, ContainerInteractable> containers = new();
        private readonly List<ItemPickup> ground = new();
        private Sprite sprite;
        private Material material;

#if UNITY_EDITOR || DEBUG
        private int primaryRolls;
        private int totalRolls;
#endif

        internal IReadOnlyList<ItemPickup> Ground => ground;
        internal IEnumerable<ContainerInteractable> Containers => containers.Values;

        internal void Initialize(Sprite blockSprite, Material blockMaterial)
        {
            sprite = blockSprite;
            material = blockMaterial;
            foreach (SpawnPoint point in CatchUpCatalog.SpawnPoints)
            {
                if (point.Kind != SpawnKind.Container)
                    continue;

                var container = new GameObject(point.Name).AddComponent<ContainerInteractable>();
                container.transform.SetParent(transform, false);
                Rect area = HouseLayoutData.ContainerAreas[point.Id];
                container.Initialize(point, area, HouseLayoutData.Anchors[point.Id]);
                containers.Add(point.Id, container);
                Draw(container.transform, area.center, area.size, new Color32(108, 108, 112, 255), 2);
                DashEdge(container.transform, area.min, Vector2.right, area.width);
                DashEdge(container.transform, new Vector2(area.xMin, area.yMax), Vector2.right, area.width);
                DashEdge(container.transform, area.min, Vector2.up, area.height);
                DashEdge(container.transform, new Vector2(area.xMax, area.yMin), Vector2.up, area.height);
            }
        }

        internal void Reroll()
        {
            foreach (ItemPickup pickup in ground)
            {
                pickup.gameObject.SetActive(false);
                Destroy(pickup.gameObject);
            }
            ground.Clear();
            foreach (ContainerInteractable container in containers.Values)
                container.Contents.Clear();

            Physics2D.SyncTransforms();
#if UNITY_EDITOR || DEBUG
            int primaryThisRoll = 0;
#endif
            foreach (ItemDefinition item in CatchUpCatalog.Items)
            {
                bool primary = Random.value < 0.7f;
                string id = primary ? item.PrimarySpawnId : item.BackupSpawnId;
#if UNITY_EDITOR || DEBUG
                primaryThisRoll += primary ? 1 : 0;
#endif
                if (containers.TryGetValue(id, out ContainerInteractable container))
                    container.Contents.Add(item);
                else
                    Drop(item, HouseLayoutData.Anchors[id]);
            }
#if UNITY_EDITOR || DEBUG
            primaryRolls += primaryThisRoll;
            totalRolls += CatchUpCatalog.Items.Count;
            Debug.Log($"搜刮配置｜本局主／備 {primaryThisRoll}/{CatchUpCatalog.Items.Count - primaryThisRoll} 件，"
                + $"累計主位置 {primaryRolls}/{totalRolls}（{(float)primaryRolls / totalRolls:P1}）");
#endif
        }

        internal void Drop(ItemDefinition item, Vector2 anchor)
        {
            Vector2 position = FindSpace(anchor);
            var pickup = new GameObject(item.Name).AddComponent<ItemPickup>();
            pickup.transform.SetParent(transform, false);
            pickup.transform.position = position;
            pickup.Initialize(item);
            pickup.Outline = Draw(pickup.transform, position, Vector2.one * (ItemPickup.Size + 0.09f),
                Color.white, 4);
            pickup.Highlight(false);
            Draw(pickup.transform, position, Vector2.one * ItemPickup.Size, ItemTint(item.Slots), 5);
            ground.Add(pickup);
        }

        internal void Remove(ItemPickup pickup)
        {
            ground.Remove(pickup);
            pickup.gameObject.SetActive(false);
            Destroy(pickup.gameObject);
        }

        internal static Color ItemTint(int slots) => slots switch
        {
            1 => new Color32(39, 115, 107, 255),
            2 => new Color32(62, 91, 154, 255),
            _ => new Color32(132, 72, 130, 255)
        };

        private Vector2 FindSpace(Vector2 anchor)
        {
            if (IsFree(anchor))
                return anchor;

            for (int ring = 1; ring <= 3; ring++)
            {
                for (int step = 0; step < 12; step++)
                {
                    float angle = step * Mathf.PI / 6f;
                    Vector2 candidate = anchor + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (ring * 0.47f);
                    if (IsFree(candidate))
                        return candidate;
                }
            }

            return anchor;
        }

        private bool IsFree(Vector2 point)
        {
            if (!HouseLayoutData.Bounds.Contains(point))
                return false;
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(point, ItemPickup.Size * 0.5f))
            {
                if (!hit.isTrigger && hit.attachedRigidbody == null)
                    return false;
            }
            foreach (ItemPickup pickup in ground)
            {
                if ((pickup.Position - point).sqrMagnitude < 0.47f * 0.47f)
                    return false;
            }

            return true;
        }

        private void DashEdge(Transform parent, Vector2 start, Vector2 direction, float length)
        {
            for (float offset = 0f; offset < length; offset += 0.29f)
            {
                float dash = Mathf.Min(0.17f, length - offset);
                Vector2 size = direction.x > 0 ? new Vector2(dash, 0.055f) : new Vector2(0.055f, dash);
                Draw(parent, start + direction * (offset + dash * 0.5f), size, Color.white, 3);
            }
        }

        private SpriteRenderer Draw(Transform parent, Vector2 position, Vector2 size, Color tint, int order)
        {
            var renderer = new GameObject("Marker").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(parent, false);
            renderer.transform.position = position;
            renderer.sprite = sprite;
            if (material != null)
                renderer.sharedMaterial = material;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = size;
            renderer.color = tint;
            renderer.sortingOrder = order;
            return renderer;
        }
    }
}
