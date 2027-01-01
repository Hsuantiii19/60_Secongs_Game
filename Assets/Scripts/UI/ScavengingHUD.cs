using System;
using UnityEngine;
using UnityEngine.UI;

namespace CatchUp
{
    internal sealed class ScavengingHUD
    {
        private readonly Text countdown;
        private readonly Text exitHint;
        private readonly Image[] edges;
        private readonly MinimapUI minimap;

        internal ScavengingHUD(FlowUI ui, Transform root, GameSessionData session, Action pause)
        {
            RectTransform top = FlowUI.Box(root, 0, -490, 1920, 100, FlowUI.Ink, true).rectTransform;
            string icon = session.Weather switch { Weather.Rain => "☂", Weather.ColdWave => "❄", _ => "☀" };
            ui.Text(top, $"{icon}　{FlowUI.Forecast(session.Weather)}", -751, 0, 340, 96, 38, FlowUI.Paper);
            countdown = ui.Text(top, "60.0 秒", 0, 0, 440, 96, 64, FlowUI.Paper);
            ui.Text(top, "班群｜" + FlowUI.Notice(session), 530, 0, 530, 94, 25, FlowUI.Paper);
            ui.Button(top, "暫停", 860, 0, 130, 59, pause, 28);
            minimap = new MinimapUI(ui, root);
            exitHint = ui.Text(root, "按 E 出門", 0, 327, 460, 76, 40, Color.white);
            exitHint.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2, -2);

            edges = new[]
            {
                FlowUI.Box(root, 0, -432, 1920, 16, Color.clear),
                FlowUI.Box(root, 0, 372, 1920, 16, Color.clear),
                FlowUI.Box(root, -952, -30, 16, 790, Color.clear),
                FlowUI.Box(root, 952, -30, 16, 790, Color.clear)
            };
        }

        internal void Refresh(float seconds, bool atDoor, Vector2 player)
        {
            countdown.text = $"{Mathf.Ceil(seconds * 10f) / 10f:0.0} 秒";
            countdown.color = seconds <= 10f ? new Color32(255, 105, 111, 255) : FlowUI.Paper;
            float intensity = seconds <= 10f ? Mathf.Lerp(0.15f, 0.7f, Mathf.PingPong(seconds * 2.5f, 1f)) : 0f;
            foreach (Image edge in edges)
                edge.color = new Color(0.85f, 0.03f, 0.12f, intensity);

            exitHint.gameObject.SetActive(atDoor);
            minimap.SetPosition(player);
        }
    }
}
