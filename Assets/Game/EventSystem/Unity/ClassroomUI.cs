// 教室畫面。只讀 DaySession 的狀態，按鈕呼叫 Choose / UseItem / Continue。
// 圖片放 Resources/Art、聲音放 Resources/Audio（檔名見各處的 Art() / Play() / Music()），沒放就用色塊、不出聲。
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Rush.Events;
using Rush.Shared;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Rush.Unity
{
    [RequireComponent(typeof(ClassroomController))]
    public class ClassroomUI : MonoBehaviour
    {
        static readonly Color Ink = new Color(0.23f, 0.23f, 0.25f), Paper = new Color(0.98f, 0.95f, 0.87f),
            Board = new Color(0.13f, 0.32f, 0.25f), Wall = new Color(0.86f, 0.88f, 0.86f),
            Wood = new Color(0.72f, 0.53f, 0.33f), Red = new Color(0.82f, 0.18f, 0.15f),
            Orange = new Color(0.95f, 0.62f, 0.2f), Blue = new Color(0.3f, 0.58f, 0.86f), Grey = new Color(0.7f, 0.7f, 0.68f);

        // 由 ClassroomBridge 接上遊戲流程
        public System.Action Finished, Restarted, ToMenu;
        public System.Func<bool> IsPaused = () => false;
        bool finished;

        ClassroomController controller;
        Font font;   // 芫荽（手寫風，SIL OFL 授權，見 Resources/Fonts/OFL.txt）
        RectTransform page;
        AudioSource bell, typingSound;
        Phase shownPhase;
        int chalkedPeriod = -1;
        string chalkedTitle;
        Text typing;
        GameObject options;
        string fullText;
        Coroutine typer;
        bool bookOpen;
        Image bookGlow;        // 收起來的日記本的光暈
        bool bookHovered;
        float bookShownAt;
        Text tooltip;          // 滑鼠旁的物品名稱
        RectTransform bagPanel;   // 點背包圖示打開的道具視窗
        readonly List<string> lost = new List<string>();   // 這次選擇用掉的道具

        DaySession Day => controller.Day;

        void Start()
        {
            controller = GetComponent<ClassroomController>();
            font = Resources.Load<Font>("Fonts/Iansui-Regular");
            if (font == null) font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft JhengHei", "Arial" }, 32);
            bell = gameObject.AddComponent<AudioSource>();
            typingSound = gameObject.AddComponent<AudioSource>();
            typingSound.clip = Resources.Load<AudioClip>("Audio/SFX/sfx_typing");
            typingSound.loop = true;
            typingSound.playOnAwake = false;

            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasObject = new GameObject("ClassroomCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;   // 蓋住占位畫面和結局畫面（20），暫停選單是 40
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var backdrop = Box(canvasObject.transform, 0, 0, 0, 0, Wall);
            Stretch(backdrop);
            page = Center(canvasObject.transform, "Page");
            Show();
        }

        void Update()
        {
            // 日記本每 5 秒發光閃一次，滑鼠移上去時一直亮
            if (bookGlow != null)
            {
                float t = (Time.unscaledTime - bookShownAt) % 5f;
                SetAlpha(bookGlow, bookHovered ? 1 : t < 1.2f ? Mathf.Sin(t / 1.2f * Mathf.PI) : 0);
            }
            // 物品名稱跟著滑鼠
            if (tooltip != null && Mouse.current != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    page, Mouse.current.position.ReadValue(), null, out var mouse))
                tooltip.rectTransform.anchoredPosition =
                    new Vector2(Mathf.Min(mouse.x + 990, 1500), -Mathf.Max(0, 470 - mouse.y));
            if (IsPaused()) typingSound.Pause();
            else typingSound.UnPause();
            if (typer != null && !IsPaused() && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                FinishTyping();
        }

        // ---------- 畫面 ----------
        // 平常只看得到教室、桌上的道具和角落的日記本；事件、結果、下課都在日記本裡。
        void Show()
        {
            if (typer != null) StopCoroutine(typer);
            typer = null;
            typingSound.Stop();
            // 進入下課、通關放學時敲鐘
            if (Day.Phase != shownPhase)
            {
                shownPhase = Day.Phase;
                bool dismissed = Day.Phase == Phase.Ended && Day.Ending <= Ending.RankB;
                if (Day.Phase == Phase.Break || dismissed) Bell();
            }
            bookGlow = null;
            bookHovered = false;
            tooltip = null;
            bagPanel = null;
            Clear(page);
            var background = Box(page, 0, 0, 1920, 1080, Wall);
            Art(background, "bg_drawn");   // 沒有素材庫背景時的備用
            Art(background, "bg_classroom");
            if (Day.Phase == Phase.Break) Art(background, "bg_break");
            if (Day.Period >= 7) Art(background, "bg_evening");
            if (Day.Phase == Phase.Ended)
            {
                if (!finished) { finished = true; Finished?.Invoke(); }
                ShowEnding();
                return;
            }

            Room();
            // 最後才建立，名稱才會蓋在所有東西上面
            tooltip = Label(page, "", 0, 0, 420, 70, 46, Color.white, TextAnchor.MiddleLeft);
            tooltip.gameObject.AddComponent<Outline>().effectColor = Ink;
        }

        void Room()
        {
            Clickable(Interactive(page, "icon_gear", "暫停", 30, 30, 90, 90), () => CatchUp.GameManager.Instance.SetPaused(true));
            if (bookOpen) OpenBook();
            // 右上角的背包圖示，打開日記本時也能看
            Clickable(Interactive(page, "bag_closed", "背包", 1730, 30, 150, 175), OpenBag);
            if (bookOpen) return;

            var book = Interactive(page, "book_closed", "日記本", 1720, 225, 170, 136);
            Clickable(book, () => { bookOpen = true; Show(); });
            bookGlow = book.parent.GetChild(book.GetSiblingIndex() - 1).GetComponent<Image>();
            bookShownAt = Time.unscaledTime - 4f;   // 出現 1 秒後閃第一次
        }

        /// <summary>可以指的物品：滑過去會發光並顯示名稱。光暈是 <art>_glow.png，放在物品後面。</summary>
        RectTransform Interactive(Transform parent, string art, string name, float x, float y, float w, float h)
        {
            var glow = Picture(parent, art + "_glow", x - w * 0.15f, y - h * 0.15f, w * 1.3f, h * 1.3f).GetComponent<Image>();
            SetAlpha(glow, 0);
            var thing = Picture(parent, art, x, y, w, h);
            thing.GetComponent<Image>().raycastTarget = true;
            var trigger = thing.gameObject.AddComponent<EventTrigger>();
            void On(EventTriggerType type, bool inside)
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(_ =>
                {
                    tooltip.text = inside ? name : "";
                    if (art == "book_closed") bookHovered = inside;
                    else SetAlpha(glow, inside ? 1 : 0);
                });
                trigger.triggers.Add(entry);
            }
            On(EventTriggerType.PointerEnter, true);
            On(EventTriggerType.PointerExit, false);
            return thing;
        }

        static void SetAlpha(Image image, float alpha) =>
            image.color = new Color(1, 1, 1, image.sprite == null ? 0 : alpha);

        void Outlined(Transform parent, string text, float x, float y, float w, float h, int size) =>
            Label(parent, text, x, y, w, h, size, Color.white, TextAnchor.MiddleCenter)
                .gameObject.AddComponent<Outline>().effectColor = Ink;

        // 背包裡的道具，蓋在目前畫面上，不重畫底下的日記本
        void OpenBag()
        {
            if (bagPanel != null) { CloseBag(); return; }
            bagPanel = Box(page, 0, 0, 1920, 1080, new Color(0, 0, 0, 0.6f));
            Clickable(bagPanel, CloseBag);
            var sheet = Box(bagPanel, 300, 160, 1320, 790, Paper);
            sheet.GetComponent<Image>().raycastTarget = true;   // 點視窗裡面不要關掉
            Label(sheet, "背包", 460, 20, 400, 90, 64, Ink, TextAnchor.MiddleCenter);
            Clickable(Picture(sheet, "arrow_back", 40, 30, 130, 74), CloseBag);
            var here = Day.Bag.ToList();
            if (here.Count == 0) Label(sheet, "空空的", 360, 340, 600, 90, 56, Ink, TextAnchor.MiddleCenter);
            for (int i = 0; i < here.Count; i++)
            {
                var id = here[i];
                var item = Day.Item(id);
                int inRow = Mathf.Min(5, here.Count - i / 5 * 5);
                float size = 150 + item.slots * 20;
                float x = 960 - inRow * 120 + (i % 5) * 240 + 10, y = 300 + (i / 5) * 210;
                var left = id == ItemIds.Phone ? $"（電量 {Day.Battery}）" : item.uses > 0 ? $" ×{Day.UsesLeft(id)}" : "";
                Interactive(bagPanel, "icon_" + id, item.name + left, x + (220 - size) / 2, y + (200 - size) / 2, size, size);
            }
            tooltip.transform.SetAsLastSibling();
        }

        void CloseBag()
        {
            if (bagPanel == null) return;
            Destroy(bagPanel.gameObject);
            bagPanel = null;
            tooltip.text = "";
        }

        void OpenBook()
        {
            // 點書本以外的地方就闔上
            var outside = Box(page, 0, 0, 1920, 1080, new Color(0, 0, 0, 0));
            Clickable(outside, CloseBook);
            var book = Picture(page, "book_page", 530, 20, 860, 1040);
            book.GetComponent<Image>().raycastTarget = true;
            Clickable(Picture(book, "arrow_back", 690, 105, 110, 63), CloseBook);
            if (Day.Phase == Phase.Break) BreakPage(book);
            else LessonPage(book);
            Status(book);
        }

        void CloseBook() { bookOpen = false; Show(); }

        void LessonPage(RectTransform book)
        {
            Label(book, Day.Period == 0 ? "早自習" : $"第 {Day.Period} 節", 180, 100, 500, 100, 76, Ink, TextAnchor.MiddleCenter);
            if (Day.Current.title != "早自習")   // 早自習的事件名稱和頁首一樣，不重複寫
                Label(book, Day.Current.title, 150, 215, 660, 60, 42, Ink, TextAnchor.MiddleCenter);

            if (Day.Phase == Phase.Result)
            {
                var parts = Day.Message.Replace("（被抓到了！）", "").Split(new[] { " →" }, System.StringSplitOptions.None);
                Label(book, "我決定：" + parts[0], 165, 310, 630, 130, 42, Ink, TextAnchor.UpperLeft);
                Label(book, parts.Length > 1 ? parts[1].Trim() : "", 165, 460, 630, 70, 46, Ink, TextAnchor.UpperLeft);
                for (int i = 0; i < lost.Count; i++)
                {
                    Label(book, "−1", 165 + i * 180, 570, 70, 90, 46, Ink, TextAnchor.MiddleLeft);
                    Picture(book, "icon_" + lost[i], 235 + i * 180, 565, 100, 100);
                }
                if (Day.Message.Contains("被抓到"))
                    Label(book, "被抓到了！", 165, 700, 630, 90, 62, Red, TextAnchor.MiddleCenter);
                NextArrow(book, "", () => { Day.Continue(); Show(); });
                return;
            }

            // 第一次看到這一節的節次和課名時，播粉筆聲
            if (Day.Period != chalkedPeriod || Day.Current.title != chalkedTitle)
            {
                chalkedPeriod = Day.Period;
                chalkedTitle = Day.Current.title;
                Play("sfx_chalk");
            }

            var body = Label(book, "", 165, 295, 630, 150, 38, Ink, TextAnchor.UpperLeft);
            if (Day.Message != "")
                Label(book, Day.Message, 165, 445, 630, 40, 28, Red, TextAnchor.MiddleLeft);

            var group = Make(book, "Options");
            Place(group, 0, 0, 860, 1040);
            options = group.gameObject;
            int count = Day.Current.options.Length;
            float rowHeight = Mathf.Min(110, 400f / count);
            for (int i = 0; i < count; i++)
            {
                int index = i;
                var option = Day.Current.options[i];
                var reason = Day.BlockReason(option);
                var row = Box(group, 150, 495 + i * rowHeight, 660, rowHeight - 6,
                    reason == null ? new Color(1, 0.85f, 0.2f, 1) : Color.clear);
                float size = rowHeight - 14;
                var needs = option.requires ?? new string[0];
                for (int k = 0; k < Mathf.Max(1, needs.Length); k++)
                {
                    var icon = Picture(row, "icon_" + (needs.Length > 0 ? needs[k] : "none"), k * size, 4, size, size);
                    if (reason != null) icon.GetComponent<Image>().color = new Color(0.35f, 0.35f, 0.35f, 0.4f);
                }
                float textX = Mathf.Max(1, needs.Length) * size + 20;
                Label(row, reason == null ? option.label : $"{option.label}（{reason}）", textX, 0, 660 - textX, rowHeight - 6, 38,
                    reason == null ? Ink : new Color(0.45f, 0.4f, 0.35f), TextAnchor.MiddleLeft);
                if (reason == null)
                {
                    var button = Clickable(row, () => Choose(index));
                    // 滑過去像用螢光筆畫起來
                    var colors = button.colors;
                    colors.normalColor = colors.selectedColor = new Color(1, 1, 1, 0);
                    colors.highlightedColor = new Color(1, 1, 1, 0.35f);
                    colors.pressedColor = new Color(1, 1, 1, 0.55f);
                    colors.fadeDuration = 0;
                    button.colors = colors;
                }
            }
            options.SetActive(false);
            typing = body;
            fullText = Day.Current.text;
            if (CatchUp.AudioManager.Instance != null && typingSound.clip != null)
            {
                typingSound.volume = CatchUp.AudioManager.Instance.SfxVolume;
                typingSound.Play();
            }
            typer = StartCoroutine(Type());
        }

        IEnumerator Type()
        {
            for (int i = 1; i <= fullText.Length; i++)
            {
                while (IsPaused()) yield return null;
                typing.text = fullText.Substring(0, i);
                yield return new WaitForSecondsRealtime(0.05f);
            }
            FinishTyping();
        }

        void FinishTyping()
        {
            if (typer != null) StopCoroutine(typer);
            typer = null;
            typingSound.Stop();
            typing.text = fullText;
            options.SetActive(true);
        }

        void Choose(int index)
        {
            int violations = Day.Violations, hunger = Day.Hunger, spirit = Day.Spirit;
            var before = Day.Bag.ToDictionary(id => id, id => Day.UsesLeft(id));
            if (!Day.Choose(index)) return;
            lost.Clear();
            lost.AddRange(before.Keys.Where(id => !Day.Has(id) || Day.UsesLeft(id) < before[id]));
            // 被抓蓋章；沒被抓但飽食或精神下降算失敗，其他算成功
            Play(Day.Violations > violations ? "sfx_stamp"
                : Day.Hunger < hunger || Day.Spirit < spirit ? "sfx_fail" : "sfx_success");
            Show();
        }

        void BreakPage(RectTransform book)
        {
            Label(book, Day.IsLunchBreak ? "午餐時間" : "下課", 180, 100, 500, 100, 76, Ink, TextAnchor.MiddleCenter);
            Label(book, Day.IsLunchBreak ? "可以用很多件。" : "只能用一件。", 165, 210, 630, 50, 34, Ink, TextAnchor.MiddleCenter);
            Label(book, Day.Message, 165, 270, 630, 90, 34, Ink, TextAnchor.MiddleCenter);
            var usable = Day.Bag.Where(Day.CanUse).ToList();
            if (usable.Count == 0) Label(book, "沒有可以用的東西了。", 165, 500, 630, 60, 36, Ink, TextAnchor.MiddleCenter);
            for (int i = 0; i < usable.Count; i++)
            {
                var id = usable[i];
                var item = Day.Item(id);
                var thing = Picture(book, "icon_" + id, 170 + (i % 4) * 160, 380 + (i / 4) * 170, 130, 130);
                Label(thing, item.name, -10, 128, 150, 36, 28, Ink, TextAnchor.MiddleCenter);
                Clickable(thing, () => { Day.UseItem(id); Play("sfx_pickup"); Show(); });
            }
            NextArrow(book, Day.IsLunchBreak ? "去午休" : "去上課", () => { bookOpen = false; Day.Continue(); Bell(); Show(); });
        }

        void NextArrow(RectTransform book, string text, UnityEngine.Events.UnityAction click)
        {
            if (text != "") Label(book, text, 440, 805, 200, 70, 36, Ink, TextAnchor.MiddleRight);
            Clickable(Picture(book, "arrow_next", 650, 800, 150, 75), click);
        }

        // 數值用圖示畫在書頁最下面，扣掉的部分變半透明；違規用紅筆寫「正」
        void Status(RectTransform book)
        {
            Meter(book, "飽食", "icon_rice_ball", Day.Hunger, 5, Rules.MaxStat, 140, 888);
            Meter(book, "精神", "stat_spirit", Day.Spirit, 5, Rules.MaxStat, 140, 944);
            if (Day.Has(ItemIds.Phone))
                Meter(book, "電量", "stat_battery", Day.Battery, Rules.MaxBattery, Rules.MaxBattery, 535, 888);
            var tally = Day.Violations == 0 ? "無" : "一丅下".Substring(Mathf.Min(Day.Violations, 3) - 1, 1);
            Label(book, "違規 " + tally, 535, 944, 200, 52, 36, Red, TextAnchor.MiddleLeft);
        }

        // 例：飽食 50、五個圖示 → 前 2.5 個實心，後 2.5 個半透明。滑鼠移上去顯示數字。
        void Meter(RectTransform book, string name, string art, int value, int count, int max, float x, float y)
        {
            var row = Box(book, x, y, 90 + count * 52, 52, Color.clear);
            row.GetComponent<Image>().raycastTarget = true;
            var trigger = row.gameObject.AddComponent<EventTrigger>();
            void On(EventTriggerType type, string text)
            {
                var entry = new EventTrigger.Entry { eventID = type };
                entry.callback.AddListener(_ => tooltip.text = text);
                trigger.triggers.Add(entry);
            }
            On(EventTriggerType.PointerEnter, $"{name} {value}");
            On(EventTriggerType.PointerExit, "");

            Label(row, name, 0, 0, 80, 52, 32, Ink, TextAnchor.MiddleLeft);
            float filled = (float)value / max * count;
            for (int i = 0; i < count; i++)
            {
                var back = Picture(row, art, 88 + i * 52, 1, 50, 50).GetComponent<Image>();
                back.color = new Color(0.35f, 0.3f, 0.25f, 0.3f);   // 染灰，白色的飯糰淡掉後才看得到
                var front = Picture(row, art, 88 + i * 52, 1, 50, 50).GetComponent<Image>();
                front.type = Image.Type.Filled;
                front.fillMethod = Image.FillMethod.Horizontal;
                front.fillOrigin = (int)Image.OriginHorizontal.Left;
                front.fillAmount = Mathf.Clamp01(filled - i);
            }
        }

        // 結局：背景鋪滿畫面，日記本自動翻開，結果寫在上面
        void ShowEnding()
        {
            bookOpen = false;
            var (title, line, art) = Describe(Day.Ending);
            bool passed = Day.Ending <= Ending.RankB;
            var picture = Box(page, 0, 0, 1920, 1080, Wall);
            Art(picture, "bg_drawn");
            Art(picture, passed ? "bg_evening" : "bg_night");
            bool skipped = Day.Ending == Ending.EmptyHands;   // 一出門就達成，沒有上課
            if (skipped) Art(picture, "bg_classroom");
            Art(picture, art);   // 有專屬結局圖就蓋過背景

            var book = Picture(page, "book_page", 530, 20, 860, 1040);
            Label(book, title, 150, 100, 660, 100, 64, Ink, TextAnchor.MiddleCenter);
            Label(book, line, 150, 205, 660, 90, 36, Ink, TextAnchor.MiddleCenter);
            Meter(book, "飽食", "icon_rice_ball", Day.Hunger, 5, Rules.MaxStat, 150, 320);
            Meter(book, "精神", "stat_spirit", Day.Spirit, 5, Rules.MaxStat, 150, 378);
            Label(book, skipped ? "一節都沒上" : $"撐到第 {Day.Period} 節", 545, 320, 250, 52, 32, Ink, TextAnchor.MiddleLeft);
            Label(book, $"違規 {Day.Violations} 次", 545, 378, 250, 52, 32, Red, TextAnchor.MiddleLeft);


            if (PlayerPrefs.GetInt("ending_" + Day.Ending, 0) == 0)
            {
                PlayerPrefs.SetInt("ending_" + Day.Ending, 1);
                Label(book, "NEW", 660, 60, 140, 60, 44, Red, TextAnchor.MiddleCenter);
            }
            Button(book, "再睡過頭一次", 150, 850, 380, 90, Orange, () => Restarted?.Invoke());
            Button(book, "回主選單", 560, 850, 230, 90, Grey, () => ToMenu?.Invoke());

            tooltip = Label(page, "", 0, 0, 420, 70, 46, Color.white, TextAnchor.MiddleLeft);
            tooltip.gameObject.AddComponent<Outline>().effectColor = Ink;
        }

        /// <summary>名稱和台詞讀企劃的 endings.json；條件由程式判定。</summary>
        static (string, string, string) Describe(Ending e)
        {
            var (id, art) = Key(e);
            var data = GameData.Ending(id);
            return data == null ? (id, "", art) : (data.name, data.dialogue, art);
        }

        static (string, string) Key(Ending e)
        {
            switch (e)
            {
                case Ending.RankS: return ("END_S", "ending_s");
                case Ending.RankA: return ("END_A", "ending_a");
                case Ending.RankB: return ("END_B", "ending_b");
                case Ending.Starved: return ("END_HUNGER", "ending_starved");
                case Ending.SoulOut: return ("END_SANITY", "ending_soul");
                case Ending.Office: return ("END_VIOLATION", "ending_office");
                case Ending.EmptyHands: return ("END_HIDDEN_EMPTY", "ending_empty");
                default: return ("END_HIDDEN_CLUTCH", "ending_close");
            }
        }

        static RectTransform Picture(Transform parent, string name, float x, float y, float w, float h)
        {
            var t = Box(parent, x, y, w, h, Color.white);
            var image = t.GetComponent<Image>();
            image.sprite = Resources.Load<Sprite>("Art/" + name);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return t;
        }

        Button Clickable(RectTransform t, UnityEngine.Events.UnityAction click)
        {
            t.GetComponent<Image>().raycastTarget = true;
            var button = t.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => Play("sfx_click"));
            button.onClick.AddListener(click);
            return button;
        }

        // 音效沿用組員的 AudioManager，會跟著他的音量設定
        void Play(string name)
        {
            if (CatchUp.AudioManager.Instance != null) CatchUp.AudioManager.Instance.PlaySfx(name);
        }

        // 上課鐘音檔有 26 秒，只播前面幾秒再淡出
        void Bell()
        {
            bell.clip = Resources.Load<AudioClip>("Audio/SFX/sfx_school_bell");
            if (bell.clip == null) return;
            StopCoroutine(nameof(FadeBell));
            bell.volume = CatchUp.AudioManager.Instance != null ? CatchUp.AudioManager.Instance.SfxVolume : 1;
            bell.Play();
            StartCoroutine(nameof(FadeBell));
        }

        IEnumerator FadeBell()
        {
            yield return new WaitForSecondsRealtime(4);
            while (bell.volume > 0)
            {
                bell.volume -= Time.unscaledDeltaTime;
                yield return null;
            }
            bell.Stop();
        }

        // ---------- 小工具（座標以左上角為 0,0，和設計文件一樣） ----------
        static RectTransform Make(Transform parent, string name)
        {
            var t = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(parent, false);
            return t;
        }

        static void Place(RectTransform t, float x, float y, float w, float h)
        {
            t.anchorMin = t.anchorMax = t.pivot = new Vector2(0, 1);
            t.anchoredPosition = new Vector2(x, -y);
            t.sizeDelta = new Vector2(w, h);
        }

        static void Stretch(RectTransform t)
        {
            t.anchorMin = Vector2.zero;
            t.anchorMax = Vector2.one;
            t.offsetMin = t.offsetMax = Vector2.zero;
        }

        static RectTransform Center(Transform parent, string name)
        {
            var t = Make(parent, name);
            t.anchorMin = t.anchorMax = t.pivot = new Vector2(0.5f, 0.5f);
            t.sizeDelta = new Vector2(1920, 1080);
            return t;
        }

        static RectTransform Box(Transform parent, float x, float y, float w, float h, Color color)
        {
            var t = Make(parent, "Box");
            Place(t, x, y, w, h);
            t.gameObject.AddComponent<Image>().color = color;
            return t;
        }

        static readonly Dictionary<string, Sprite> skins = new Dictionary<string, Sprite>();

        /// <summary>套上手繪外框（九宮格拉伸），保留原本的顏色。border 是圖上圓角的像素，corner 是畫面上的大小。</summary>
        static RectTransform Skin(RectTransform t, string name, float border, float corner)
        {
            if (!skins.TryGetValue(name, out var sprite) || sprite == null)
            {
                var source = Resources.Load<Sprite>("Art/" + name);
                if (source == null) return t;
                sprite = Sprite.Create(source.texture, source.textureRect, new Vector2(0.5f, 0.5f), 100, 0,
                    SpriteMeshType.FullRect, Vector4.one * border);
                skins[name] = sprite;
            }
            var image = t.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = border / corner;
            return t;
        }

        static RectTransform Panel(Transform parent, float x, float y, float w, float h, Color color) =>
            Skin(Box(parent, x, y, w, h, color), "ui_panel", 30, 20);

        static void Art(RectTransform t, string name)
        {
            var sprite = Resources.Load<Sprite>("Art/" + name);
            if (sprite == null) return;
            var image = t.GetComponent<Image>();
            image.sprite = sprite;
            image.color = Color.white;
            if (sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
        }

        Text Label(Transform parent, string content, float x, float y, float w, float h, int size, Color color, TextAnchor anchor)
        {
            var t = Make(parent, "Text");
            Place(t, x, y, w, h);
            var text = t.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = anchor;
            text.text = content;
            text.raycastTarget = false;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = size;
            return text;
        }

        Button Button(Transform parent, string content, float x, float y, float w, float h, Color color, UnityEngine.Events.UnityAction click)
        {
            var t = Skin(Box(parent, x, y, w, h, color), "ui_button", 70, Mathf.Min(30, h * 0.4f));
            var button = t.gameObject.AddComponent<Button>();
            button.onClick.AddListener(() => Play("sfx_click"));
            button.onClick.AddListener(click);
            Label(t, content, 10, 5, w - 20, h - 10, 32, Ink, TextAnchor.MiddleCenter);
            return button;
        }

        static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                var child = t.GetChild(i).gameObject;
                child.transform.SetParent(null);
                Destroy(child);
            }
        }
    }
}
