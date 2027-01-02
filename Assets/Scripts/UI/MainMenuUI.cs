using System;
using UnityEngine;

namespace CatchUp
{
    internal sealed class MainMenuUI
    {
        private readonly RectTransform title;
        private readonly RectTransform alarm;
        private float elapsed;

        internal MainMenuUI(FlowUI ui, Transform page, RectTransform root, Action start,
            Action rules, Action volume, Action quit, Action gallery)
        {
            FlowUI.Cover(page, new Color32(132, 76, 70, 255)).SetAsFirstSibling();
            FlowUI.Box(root, 0, -120, 1920, 840, new Color32(222, 160, 126, 255));
            FlowUI.Box(root, -663, -217, 330, 390, new Color32(115, 70, 79, 255));
            FlowUI.Box(root, -663, -217, 306, 366, new Color32(255, 218, 157, 255));
            FlowUI.Box(root, -663, -217, 10, 366, new Color32(171, 106, 94, 255));
            FlowUI.Box(root, -663, -217, 306, 10, new Color32(171, 106, 94, 255));
            FlowUI.Box(root, -628, 305, 590, 288, new Color32(123, 75, 80, 255));
            FlowUI.Box(root, -628, 234, 563, 200, new Color32(255, 224, 187, 255));
            ImageShape(root, -690, 218, 343, 154, 11f, new Color32(195, 109, 116, 255));
            ImageShape(root, -546, 269, 400, 156, -4f, new Color32(195, 109, 116, 255));
            ImageShape(root, -603, 279, 440, 27, -6f, new Color32(221, 147, 140, 255));
            FlowUI.Box(root, 635, 290, 238, 54, new Color32(109, 65, 64, 255));
            FlowUI.Box(root, 641, 199, 163, 178, new Color32(109, 65, 64, 255));
            FlowUI.Box(root, 583, 378, 24, 168, new Color32(109, 65, 64, 255));
            FlowUI.Box(root, 699, 378, 24, 168, new Color32(109, 65, 64, 255));
            FlowUI.Box(root, 641, 202, 113, 158, FlowUI.Paper);
            ImageShape(root, 567, 157, 63, 61, 21f, FlowUI.Paper);
            ImageShape(root, 714, 157, 63, 61, -21f, FlowUI.Paper);
            FlowUI.Box(root, 641, 172, 11, 55, FlowUI.Accent);
            FlowUI.Box(root, -353, 358, 158, 111, FlowUI.Ink);
            alarm = FlowUI.Box(root, -353, 277, 139, 66, FlowUI.Accent).rectTransform;
            ui.Text(alarm, "07:30", 0, 0, 135, 62, 34, FlowUI.Paper);

            title = ui.Text(root, "早八趕課大作戰", 0, -360, 1250, 160, 102, FlowUI.Ink).rectTransform;
            ui.Text(root, "60 秒校園生存模擬", 0, -230, 950, 76, 42, FlowUI.Accent);
            ui.Button(root, "開始遊戲", 0, 20, 360, 90, start, hover: true);
            ui.Button(root, "規則說明", 0, 130, 360, 90, rules);
            ui.Button(root, "音量設定", 0, 240, 360, 90, volume);
            ui.Button(root, "結束遊戲", 0, 350, 360, 90, quit);
            ui.Button(root, "結局圖鑑", 820, 450, 200, 70, gallery, 28);
        }

        internal void Tick(float delta)
        {
            elapsed += delta;
            float t = Mathf.Clamp01(elapsed / 0.52f);
            float bounce = t < 1f ? 0f : Mathf.Sin(Mathf.Clamp01((elapsed - 0.52f) / 0.3f) * Mathf.PI) * 28f;
            title.anchoredPosition = new Vector2(0, Mathf.Lerp(680, 360, t * t) + bounce);
            alarm.anchoredPosition = new Vector2(-353 + Mathf.Sin(elapsed * 43f) * 4f, -277);
        }

        private static void ImageShape(Transform parent, float x, float y, float w, float h, float angle, Color tint) =>
            FlowUI.Box(parent, x, y, w, h, tint).transform.localEulerAngles = new Vector3(0, 0, angle);
    }
}
