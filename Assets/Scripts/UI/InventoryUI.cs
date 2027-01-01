using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CatchUp
{
    public sealed class InventoryUI : MonoBehaviour
    {
        private static readonly Color PanelTint = new Color32(40, 35, 43, 250);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private readonly List<RaycastResult> hits = new();
        private RectTransform canvas;
        private RectTransform bagEntries;
        private RectTransform containerEntries;
        private RectTransform tooltip;
        private RectTransform spinner;
        private RectTransform flights;
        private Image bag;
        private Text usage;
        private Text feedback;
        private Text containerTitle;
        private Text tooltipText;
        private GameObject containerWindow;
        private GameObject ownedEventSystem;
        private Font font;
        private float feedbackTime;

        internal void Initialize(Font uiFont)
        {
            font = uiFont;
            canvas = (RectTransform)transform;
            var overlay = GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 10;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            EnsureEventSystem();

            RectTransform bar = Rect("Inventory", canvas, BottomCenter, new Vector2(0, 80), new Vector2(1920, 160));
            bag = Paint(bar, PanelTint, true);
            for (int i = 0; i < GameSessionData.BagCapacity; i++)
            {
                RectTransform slot = Rect("Slot", bar, Vector2.one * 0.5f,
                    new Vector2(-650 + i * 105, 0), new Vector2(100, 100));
                Paint(slot, new Color32(69, 62, 74, 255));
            }
            bagEntries = Rect("Items", bar, Vector2.one * 0.5f, Vector2.zero, bar.sizeDelta);
            usage = Label("已用 0/12", bar, new Vector2(700, 0), new Vector2(250, 80), 34);
            feedback = Label("塞不下了！", bar, new Vector2(0, 103), new Vector2(350, 45), 32);
            feedback.gameObject.AddComponent<Outline>();
            feedback.transform.SetAsLastSibling();
            feedback.gameObject.SetActive(false);

            RectTransform window = Rect("Container", canvas, Vector2.one * 0.5f, new Vector2(0, 45),
                new Vector2(400, 300));
            Paint(window, PanelTint, true);
            containerWindow = window.gameObject;
            containerTitle = Label("", window, new Vector2(-26, 116), new Vector2(310, 42), 26);
            Text close = Label("×", window, new Vector2(169, 117), new Vector2(44, 44), 33);
            Click(close.rectTransform, PointerEventData.InputButton.Left, _ => CloseRequested?.Invoke());
            containerEntries = Rect("Contents", window, Vector2.one * 0.5f, Vector2.zero, window.sizeDelta);
            HideContainer();

            tooltip = Rect("Item information", canvas, Vector2.one * 0.5f, Vector2.zero, new Vector2(500, 88));
            Paint(tooltip, PanelTint);
            tooltipText = Label("", tooltip, Vector2.zero, new Vector2(484, 82), 22);
            tooltip.gameObject.SetActive(false);

            spinner = Rect("Container progress", canvas, Vector2.one * 0.5f, Vector2.zero, new Vector2(52, 52));
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4f;
                Vector2 offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 21f;
                Paint(Rect("Dot", spinner, Vector2.one * 0.5f, offset, Vector2.one * 7f),
                    new Color(1f, 1f, 1f, (i + 1) / 8f));
            }
            spinner.gameObject.SetActive(false);
            flights = Rect("Pickup animations", canvas, Vector2.one * 0.5f, Vector2.zero, canvas.sizeDelta);
        }

        internal event Action CloseRequested;

        internal void RefreshBag(GameSessionData session, Action<ItemDefinition> drop)
        {
            Clear(bagEntries);
            usage.text = $"已用 {session.UsedSlots}/12";
            int slot = 0;
            foreach (ItemDefinition item in session.Bag)
            {
                RectTransform tile = Rect(item.Name, bagEntries, Vector2.one * 0.5f,
                    BagPosition(slot, item.Slots), new Vector2(item.Slots * 105 - 9, 94));
                Paint(tile, ItemSpawnManager.ItemTint(item.Slots), true);
                Label($"{ShortName(item)}\n{item.Slots} 格", tile, Vector2.zero, tile.sizeDelta - Vector2.one * 8, 20);
                Click(tile, PointerEventData.InputButton.Right, _ => drop(item));
                slot += item.Slots;
            }
        }

        internal void ShowContainer(ContainerInteractable container, Action<ItemDefinition, Vector2> take)
        {
            containerWindow.SetActive(true);
            containerTitle.text = container.Point.Name;
            Clear(containerEntries);
            if (container.Contents.Count == 0)
                Label("裡面空了", containerEntries, Vector2.zero, new Vector2(350, 48), 26);

            for (int i = 0; i < container.Contents.Count; i++)
            {
                ItemDefinition item = container.Contents[i];
                RectTransform row = Rect(item.Name, containerEntries, Vector2.one * 0.5f,
                    new Vector2(0, 57 - i * 60), new Vector2(352, 52));
                Paint(row, ItemSpawnManager.ItemTint(item.Slots), true);
                Label($"{ShortName(item)}  ·  {item.Slots} 格", row, Vector2.zero, row.sizeDelta, 24);
                Click(row, PointerEventData.InputButton.Left, data => take(item, data.position));
            }
        }

        internal void HideContainer() => containerWindow.SetActive(false);

        internal void ShowTooltip(ItemDefinition item, Vector2 screenPosition)
        {
            tooltip.gameObject.SetActive(item != null);
            if (item == null)
                return;

            tooltipText.text = $"{item.Name}  ·  {item.Slots} 格\n{Purpose(item)}";
            Vector2 position = LocalPoint(screenPosition) + Vector2.up * 72f;
            Rect area = canvas.rect;
            tooltip.anchoredPosition = new Vector2(
                Mathf.Clamp(position.x, area.xMin + 250, area.xMax - 250),
                Mathf.Clamp(position.y, area.yMin + 207, area.yMax - 44));
        }

        internal void ShowProgress(bool active, Vector2 screenPosition, float progress = 0f)
        {
            spinner.gameObject.SetActive(active);
            if (!active)
                return;

            spinner.anchoredPosition = LocalPoint(screenPosition) + Vector2.up * 52f;
            spinner.localEulerAngles = new Vector3(0, 0, -720f * progress);
        }

        internal void ReportFull()
        {
            feedbackTime = 0.65f;
            feedback.gameObject.SetActive(true);
        }

        internal void Fly(ItemDefinition item, Vector2 screenPosition, int firstSlot)
        {
            RectTransform tile = Rect("Flying item", flights, Vector2.one * 0.5f, LocalPoint(screenPosition),
                new Vector2(110, 52));
            Paint(tile, ItemSpawnManager.ItemTint(item.Slots));
            Label(ShortName(item), tile, Vector2.zero, tile.sizeDelta, 19);
            StartCoroutine(Animate(tile, firstSlot, item.Slots));
        }

        internal void ResetFeedback()
        {
            StopAllCoroutines();
            Clear(flights);
            feedbackTime = 0f;
            feedback.gameObject.SetActive(false);
            bag.color = PanelTint;
            bag.rectTransform.anchoredPosition = new Vector2(0, 80);
        }

        internal bool BlocksWorld(Vector2 screenPosition)
        {
            EventSystem events = EventSystem.current;
            if (events == null)
                return false;

            hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = screenPosition }, hits);
            return hits.Count > 0;
        }

        private void Update()
        {
            if (feedbackTime <= 0f)
                return;

            feedbackTime = Mathf.Max(0f, feedbackTime - Time.unscaledDeltaTime);
            bag.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(feedbackTime * 85f) * feedbackTime * 20f, 80);
            bag.color = Color.Lerp(PanelTint, new Color32(176, 48, 58, 255), feedbackTime / 0.65f);
            feedback.gameObject.SetActive(feedbackTime > 0f);
        }

        private IEnumerator Animate(RectTransform tile, int slot, int slots)
        {
            Vector2 start = tile.anchoredPosition;
            for (float elapsed = 0f; elapsed < 0.3f; elapsed += Time.deltaTime)
            {
                Vector2 target = (Vector2)canvas.InverseTransformPoint(bag.rectTransform.position) +
                    BagPosition(slot, slots);
                tile.anchoredPosition = Vector2.Lerp(start, target, Mathf.SmoothStep(0f, 1f, elapsed / 0.3f));
                yield return null;
            }

            Destroy(tile.gameObject);
        }

        private void EnsureEventSystem()
        {
            EventSystem events = EventSystem.current ?? FindAnyObjectByType<EventSystem>();
            if (events == null)
            {
                ownedEventSystem = new GameObject("Scavenging EventSystem", typeof(EventSystem));
                events = ownedEventSystem.GetComponent<EventSystem>();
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

        private void OnDestroy()
        {
            if (ownedEventSystem != null)
                Destroy(ownedEventSystem);
        }

        private Vector2 LocalPoint(Vector2 screenPosition)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screenPosition, null, out Vector2 point);
            return point;
        }

        private static Vector2 BagPosition(int firstSlot, int slots) =>
            new Vector2(-650 + (firstSlot + (slots - 1) * 0.5f) * 105, 0);

        private static string Purpose(ItemDefinition item) => item.Id switch
        {
            "math_textbook" => "應付課本抽查，也能用來答題。",
            "handout_folder" => "可交作業，也能用來準備小考。",
            "pencil_case" => "可借出文具，也能用來補作業。",
            "student_id" => "遇到點名查證件時可出示。",
            "earphones" => "可在課堂犯睏或老師拖堂時使用。",
            "tissues" => "可擦拭或借給同學。",
            "umbrella" => "下雨時可以撐傘。",
            "school_jacket" => "寒流時保暖，下雨時也能派上用場。",
            "mask" => "打掃或打噴嚏時可以戴上。",
            "contact_book" => "早自習時可以交上簽好的聯絡簿。",
            "report_poster" => "小組被抽到時可以拿來上台報告。",
            _ => item.Description.Split('；')[0]
        };

        private static string ShortName(ItemDefinition item)
        {
            int detail = item.Name.IndexOf('（');
            return detail >= 0 ? item.Name.Substring(0, detail) : item.Name;
        }

        private static void Clear(Transform parent)
        {
            foreach (Transform child in parent)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Paint(RectTransform rect, Color color, bool raycast = false)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = raycast;
            return image;
        }

        private Text Label(string value, Transform parent, Vector2 position, Vector2 size, int fontSize)
        {
            Text label = Rect("Text", parent, Vector2.one * 0.5f, position, size).gameObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = fontSize;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;
            label.text = value;
            return label;
        }

        private static void Click(RectTransform target, PointerEventData.InputButton button,
            Action<PointerEventData> handler)
        {
            if (!target.TryGetComponent(out Graphic graphic))
                Paint(target, Color.clear, true);
            else
                graphic.raycastTarget = true;

            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            entry.callback.AddListener(data =>
            {
                var pointer = (PointerEventData)data;
                if (pointer.button == button)
                    handler(pointer);
            });
            target.gameObject.AddComponent<EventTrigger>().triggers.Add(entry);
        }
    }
}
