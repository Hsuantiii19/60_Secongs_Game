using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CatchUp
{
    internal static class EndingUI
    {
        internal static void Build(FlowUI ui, Transform page, Transform root, GameSessionData session,
            EndingDefinition ending, int periods, Action restart, Action menu)
        {
            FlowUI.Cover(page, new Color32(64, 44, 54, 255)).SetAsFirstSibling();
            ui.Text(root, ending.Name, 0, -422, 1620, 120, 70, FlowUI.Paper);
            DrawArt(ui, root, ending);
            ui.Text(root, ending.Dialogue, -451, 289, 800, 80, 26, FlowUI.Paper);
            FlowUI.Box(root, 470, -36, 860, 600, FlowUI.Paper);
            ui.Text(root, $"撐過節數　{periods}/8\n飽食度　{session.Satiety}　　精神值　{session.Spirit}\n違規次數　{session.Violations}",
                470, -214, 760, 180, 36, FlowUI.Ink, TextAnchor.MiddleLeft);
            ui.Text(root, $"用掉的道具\n{Names(session, session.UsedItemIds)}", 470, -27, 760, 160,
                28, FlowUI.Ink, TextAnchor.UpperLeft);
            ui.Text(root, $"沒用到的道具\n{Names(session, session.UnusedItemIds)}", 470, 146, 760, 192,
                28, FlowUI.Ink, TextAnchor.UpperLeft);
            ui.Button(root, "再睡過頭一次", -195, 420, 345, 84, restart);
            ui.Button(root, "回主選單", 195, 420, 345, 84, menu);

            if (EndingGalleryStorage.Unlock(ending.Id))
            {
                AudioManager.Instance.PlaySfx(AudioKeys.CardFlip);
                var stamp = FlowUI.Box(root, 779, -415, 155, 78, FlowUI.Accent).rectTransform;
                stamp.localEulerAngles = new Vector3(0, 0, 11);
                ui.Text(stamp, "NEW", 0, 0, 145, 72, 44, FlowUI.Paper);
            }
        }

        private static void DrawArt(FlowUI ui, Transform root, EndingDefinition ending)
        {
            Color sky = ending.Type == "fail" ? new Color32(104, 106, 143, 255) : new Color32(234, 157, 112, 255);
            Transform art = FlowUI.Box(root, -451, -36, 800, 600, sky).transform;
            FlowUI.Box(art, 0, 184, 800, 232, FlowUI.Accent);
            FlowUI.Box(art, -205, -118, 195, 211, FlowUI.Paper);
            FlowUI.Box(art, -205, -118, 10, 211, sky);
            FlowUI.Box(art, -205, -118, 195, 10, sky);
            FlowUI.Box(art, 83, -72, 100, 111, FlowUI.Ink);
            FlowUI.Box(art, 83, 43, 149, 135, FlowUI.Ink);
            FlowUI.Box(art, 83, 124, 355, 36, FlowUI.Paper);
            ui.Text(art, ending.Illustration, 0, 224, 750, 105, 32, FlowUI.Paper);
        }

        private static string Names(GameSessionData session, IReadOnlyList<string> ids) => ids.Count == 0 ? "無" :
            string.Join("、", session.Bag.Where(item => ids.Contains(item.Id)).Select(item => item.Name));
    }
}
