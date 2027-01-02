using System;
using System.Linq;
using UnityEngine;

namespace CatchUp
{
    internal static class ClassroomHandoffPlaceholderUI
    {
        private static readonly (string Name, int Satiety, int Spirit, int Violations, int Periods, bool Clear)[] Cases =
        {
            ("S", 70, 70, 0, 8, true), ("A", 42, 40, 1, 8, true), ("B", 18, 25, 2, 8, true),
            ("兩手空空", 60, 60, 0, 8, true), ("壓線生還", 34, 6, 0, 8, true),
            ("餓昏", 0, 48, 0, 3, false), ("靈魂出竅", 42, 0, 0, 4, false),
            ("學務處喝茶", 42, 38, 3, 5, false)
        };

        internal static void Build(FlowUI ui, Transform page, Transform root, GameSessionData session,
            Action<int, int, int, int, bool, bool> simulate, Action menu)
        {
            FlowUI.Cover(page, new Color32(39, 56, 57, 255)).SetAsFirstSibling();
            FlowUI.Box(root, 0, -92, 1300, 590, FlowUI.Paper);
            ui.Text(root, "教室交接", 0, -330, 1100, 100, 60, FlowUI.Ink);
            ui.Text(root, $"天氣 {FlowUI.Forecast(session.Weather)}    保證事件 {session.GuaranteedEventId}\n" +
                $"起始飽食 {session.Satiety}    精神 {session.Spirit}    違規 {session.Violations}\n" +
                $"手機電量 {session.PhoneBattery} 格    空包出門 {(session.StartedEmptyBag ? "是" : "否")}",
                0, -205, 1150, 172, 34, FlowUI.Ink);
            string bag = session.Bag.Count == 0 ? "空空如也" :
                string.Join("、", session.Bag.Select(item => $"{item.Name}（{item.Slots}）"));
            ui.Text(root, $"帶入背包　{session.UsedSlots}/12 格\n{bag}", 0, -40, 1150, 152, 32, FlowUI.Ink);
            ui.Button(root, "回主選單", 0, 432, 280, 68, menu, 28);
            if (!Debug.isDebugBuild && !Application.isEditor)
                return;

            ui.Text(root, "開發驗收｜模擬結局", 0, 181, 920, 62, 33, FlowUI.Ink);
            bool simulateUse = false;
            if (session.Bag.Count > 0)
            {
                var use = ui.Button(root, "首件道具：保留", -415, 432, 350, 68, () => { }, 26);
                var label = use.GetComponentInChildren<UnityEngine.UI.Text>();
                use.onClick.AddListener(() =>
                {
                    simulateUse = !simulateUse;
                    label.text = simulateUse ? "首件道具：模擬使用" : "首件道具：保留";
                });
            }

            for (int i = 0; i < Cases.Length; i++)
            {
                var test = Cases[i];
                var button = ui.Button(root, test.Name, -421 + i % 4 * 281, 256 + i / 4 * 74, 260, 59,
                    () => simulate(test.Satiety, test.Spirit, test.Violations, test.Periods, test.Clear, simulateUse), 26);
                if (test.Clear)
                    button.interactable = session.StartedEmptyBag == (i == 3);
            }
        }
    }
}
