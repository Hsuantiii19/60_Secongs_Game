using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CatchUp
{
    internal sealed class FlowUI
    {
        internal static readonly Color Ink = new Color32(42, 32, 43, 255);
        internal static readonly Color Paper = new Color32(255, 237, 207, 255);
        internal static readonly Color Accent = new Color32(114, 60, 67, 255);
        internal Font Font { get; }

        internal FlowUI(Font font) => Font = font;

        internal static Font LoadFont()
        {
            string[] installed = Font.GetOSInstalledFontNames();
            foreach (string family in new[] { "Microsoft JhengHei", "PingFang TC", "Noto Sans CJK TC",
                         "Noto Sans TC", "Microsoft YaHei" })
            {
                if (Array.IndexOf(installed, family) >= 0)
                {
                    Font font = Font.CreateDynamicFontFromOSFont(family, 44);
                    if (font != null)
                        return font;
                }
            }

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        internal static void EnsureEvents(Transform owner)
        {
            EventSystem events = EventSystem.current ?? UnityEngine.Object.FindAnyObjectByType<EventSystem>();
            if (events == null)
            {
                events = new GameObject("CatchUp EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();
                events.transform.SetParent(owner, false);
            }

            foreach (BaseInputModule module in events.GetComponents<BaseInputModule>())
            {
                if (module is not InputSystemUIInputModule)
                    module.enabled = false;
            }

            if (!events.TryGetComponent(out InputSystemUIInputModule input))
                input = events.gameObject.AddComponent<InputSystemUIInputModule>();
            if (input.actionsAsset == null)
                input.AssignDefaultActions();
            input.enabled = true;
        }

        internal static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x, -y);
            return rect;
        }

        internal static Image Box(Transform parent, float x, float y, float w, float h, Color color, bool block = false)
        {
            Image image = Rect(parent, "Panel", x, y, w, h).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = block;
            return image;
        }

        internal static RectTransform Cover(Transform parent, Color color)
        {
            RectTransform rect = Box(parent, 0, 0, 0, 0, color, true).rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            return rect;
        }

        internal Text Text(Transform parent, string value, float x, float y, float w, float h, int size,
            Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            Text text = Rect(parent, value, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = Font;
            text.fontSize = size;
            text.text = value;
            text.alignment = alignment;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        internal Button Button(Transform parent, string value, float x, float y, float w, float h, Action action,
            int fontSize = 34, bool hover = false)
        {
            Image image = Box(parent, x, y, w, h, Accent, true);
            ButtonLabel(image.transform, value, w, h, fontSize);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.88f, 0.78f);
            colors.disabledColor = new Color(0.48f, 0.48f, 0.48f);
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                AudioManager.Instance.PlaySfx(AudioKeys.Click);
                action();
            });

            if (hover)
            {
                EventTrigger trigger = image.gameObject.AddComponent<EventTrigger>();
                AddHover(trigger, EventTriggerType.PointerEnter, 1.05f);
                AddHover(trigger, EventTriggerType.PointerExit, 1f);
            }

            return button;
        }

        private void ButtonLabel(Transform parent, string value, float width, float height, int size) =>
            Text(parent, value, 0, 0, width - 12, height, size, Paper);

        private static void AddHover(EventTrigger trigger, EventTriggerType kind, float scale)
        {
            var entry = new EventTrigger.Entry { eventID = kind };
            entry.callback.AddListener(_ => trigger.transform.localScale = Vector3.one * scale);
            trigger.triggers.Add(entry);
        }

        internal void Volume(Transform parent, float y, string label, float initial, Action<float> set)
        {
            Text(parent, label, -232, y, 170, 52, 30, Ink);
            Image track = Box(parent, 72, y, 376, 20, Ink, true);
            Slider slider = track.gameObject.AddComponent<Slider>();
            RectTransform rail = Rect(track.transform, "Handle rail", 0, 0, 346, 20);
            Image handle = Box(rail, 0, 0, 30, 46, Accent, true);
            slider.targetGraphic = handle;
            slider.handleRect = handle.rectTransform;
            slider.SetValueWithoutNotify(initial);
            slider.onValueChanged.AddListener(value => set(value));
        }

        internal static string Forecast(Weather weather) => weather switch
        {
            Weather.Rain => "雨",
            Weather.ColdWave => "寒流",
            _ => "晴"
        };

        internal static string Notice(GameSessionData session)
        {
            foreach (GuaranteedEvent notice in GuaranteedEvent.All)
                if (notice.EventId == session.GuaranteedEventId)
                    return notice.Message;
            return string.Empty;
        }

        internal static void Remove(Transform part)
        {
            if (part == null)
                return;
            part.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(part.gameObject);
        }
    }
}
