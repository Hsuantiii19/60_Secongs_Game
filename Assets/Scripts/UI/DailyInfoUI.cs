using UnityEngine;
using UnityEngine.UI;
using System;

namespace CatchUp
{
    internal sealed class DailyInfoUI
    {
        private readonly RectTransform weather;
        private readonly RectTransform notice;
        private bool notificationSoundPlayed;

        internal DailyInfoUI(FlowUI ui, Transform page, Transform root, GameSessionData session, Action skip)
        {
            Image screen = FlowUI.Cover(page, new Color32(58, 44, 59, 255)).GetComponent<Image>();
            screen.transform.SetAsFirstSibling();
            screen.gameObject.AddComponent<Button>().onClick.AddListener(() => skip());
            RectTransform phone = FlowUI.Box(root, 0, 0, 520, 776, FlowUI.Ink).rectTransform;
            FlowUI.Box(phone, 0, 0, 484, 730, new Color32(220, 204, 197, 255));
            FlowUI.Box(phone, 0, -338, 125, 15, FlowUI.Ink);
            ui.Text(phone, "今日情報", 0, -255, 440, 86, 49, FlowUI.Ink);
            weather = Card(ui, phone, "天氣", FlowUI.Forecast(session.Weather), -160);
            notice = Card(ui, phone, "班群", FlowUI.Notice(session), 12);
            ui.Text(phone, "點一下跳過", 0, 290, 430, 52, 26, FlowUI.Ink);
            Tick(0);
        }

        internal void Tick(float elapsed)
        {
            Move(weather, elapsed - 0.18f, 92f);
            Move(notice, elapsed - 0.74f, -78f);
            if (!notificationSoundPlayed && weather.gameObject.activeSelf)
            {
                notificationSoundPlayed = true;
                AudioManager.Instance.PlaySfx(AudioKeys.Typing);
            }
        }

        private static void Move(RectTransform card, float elapsed, float target)
        {
            card.gameObject.SetActive(elapsed >= 0);
            float t = Mathf.Clamp01(elapsed / 0.4f);
            card.anchoredPosition = new Vector2(0, target + 94f * (1f - Mathf.Sin(t * Mathf.PI * 0.5f)));
        }

        private static RectTransform Card(FlowUI ui, Transform parent, string heading, string copy, float y)
        {
            RectTransform card = FlowUI.Box(parent, 0, y, 430, 137, FlowUI.Paper).rectTransform;
            ui.Text(card, heading, -132, -35, 135, 38, 24, FlowUI.Accent);
            ui.Text(card, copy, 0, 27, 410, 65, 33, FlowUI.Ink);
            return card;
        }
    }
}
