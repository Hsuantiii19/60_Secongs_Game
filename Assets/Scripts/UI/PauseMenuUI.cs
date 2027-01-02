using System;
using UnityEngine;

namespace CatchUp
{
    internal static class PauseMenuUI
    {
        internal static void Build(FlowUI ui, RectTransform mask, RectTransform root, Action resume, Action restart,
            Action volume, Action menu)
        {
            // A future blur provider can replace this opaque room mask when pausing.
            mask.GetComponent<UnityEngine.UI.Image>().color = new Color32(28, 23, 32, 255);
            FlowUI.Box(root, 0, 0, 560, 600, FlowUI.Paper);
            ui.Text(root, "暫停", 0, -235, 490, 90, 56, FlowUI.Ink);
            ui.Button(root, "繼續", 0, -120, 360, 76, resume);
            ui.Button(root, "重新開始", 0, -22, 360, 76, restart);
            ui.Button(root, "音量設定", 0, 76, 360, 76, volume);
            ui.Button(root, "回主選單", 0, 174, 360, 76, menu);
        }
    }
}
