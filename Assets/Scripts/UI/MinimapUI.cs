using UnityEngine;

namespace CatchUp
{
    internal sealed class MinimapUI
    {
        private readonly RectTransform dot;
        private readonly Vector2 size = new Vector2(322, 202);

        internal MinimapUI(FlowUI ui, Transform root)
        {
            RectTransform map = FlowUI.Box(root, 770, -320, 340, 220, FlowUI.Ink).rectTransform;
            Rect bounds = HouseLayoutData.Bounds;
            foreach (var room in HouseLayoutData.Rooms)
            {
                Rect area = room.Area;
                float x = (area.center.x / bounds.width - 0.5f) * size.x;
                float y = (0.5f - area.center.y / bounds.height) * size.y;
                FlowUI.Box(map, x, y, area.width / bounds.width * size.x, area.height / bounds.height * size.y,
                    new Color32(95, 82, 90, 255));
                FlowUI.Box(map, x, y, area.width / bounds.width * size.x - 2,
                    area.height / bounds.height * size.y - 2, room.Tint);
            }

            dot = ui.Text(map, "●", 0, 0, 20, 24, 18, new Color32(210, 24, 38, 255)).rectTransform;
        }

        internal void SetPosition(Vector2 position) =>
            dot.anchoredPosition = Vector2.Scale(position - Vector2.one * 0.5f, size);
    }
}
