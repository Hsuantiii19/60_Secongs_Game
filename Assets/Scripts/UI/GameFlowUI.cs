using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CatchUp
{
    public sealed class GameFlowUI : MonoBehaviour
    {
        // Enable in development to skip the menu and briefing on Play.
        private static readonly bool StartInScavenging = false;
        private GameManager game;
        private ScavengingSceneBootstrap house;
        private FlowUI ui;
        private RectTransform canvas;
        private RectTransform page;
        private RectTransform modal;
        private RectTransform pause;
        private MainMenuUI menu;
        private DailyInfoUI daily;
        private TransitionUI transition;
        private ScavengingHUD hud;
        private ScavengingTimer timer;
        private float elapsed;
        private int periods;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Launch()
        {
            string scene = SceneManager.GetActiveScene().name;
            if (scene != "SampleScene" && scene != "ScavengingPrototype")
                return;
            if (FindAnyObjectByType<GameFlowUI>() == null)
                new GameObject(nameof(GameFlowUI)).AddComponent<GameFlowUI>();
        }

        private void Awake()
        {
            game = GameManager.Instance;
            house = FindAnyObjectByType<ScavengingSceneBootstrap>(FindObjectsInactive.Include);
            if (house == null)
                house = new GameObject("Scavenging Prototype").AddComponent<ScavengingSceneBootstrap>();
            house.gameObject.SetActive(true);

            ui = new FlowUI(FlowUI.LoadFont());
            var screen = new GameObject("Game UI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            screen.transform.SetParent(transform, false);
            canvas = (RectTransform)screen.transform;
            var overlay = screen.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 20;
            var scaler = screen.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            FlowUI.EnsureEvents(transform);

            game.StateChanged += ShowState;
            game.PauseChanged += ShowPause;
            ShowState(game.State);
            if (StartInScavenging && (Application.isEditor || Debug.isDebugBuild))
            {
                game.StartNewGame();
                game.BeginScavenging();
            }
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true && Escape())
                return;

            float delta = Time.unscaledDeltaTime;
            elapsed += delta;
            switch (game.State)
            {
                case GameState.MainMenu:
                    menu.Tick(delta);
                    break;
                case GameState.DailyBriefing:
                    daily.Tick(elapsed);
                    if (elapsed >= 4f)
                        game.BeginScavenging();
                    break;
                case GameState.Scavenging:
                    if (game.IsPaused)
                        break;
                    Vector2 door = HouseLayoutData.Anchors[ScavengingRules.ExitPointId];
                    bool atDoor = Vector2.Distance(house.Player.transform.position, door) <= ScavengingRules.InteractionDistance;
                    timer.Tick(Time.deltaTime, atDoor && Keyboard.current?.eKey.wasPressedThisFrame == true);
                    if (game.State == GameState.Scavenging)
                        hud.Refresh(game.Session.RemainingSeconds, atDoor, house.Player.NormalizedHousePosition);
                    break;
                case GameState.Transit:
                    if (transition.Tick(elapsed))
                        game.CompleteTransit();
                    break;
            }
        }

        private bool Escape()
        {
            if (modal != null)
            {
                CloseModal();
                return true;
            }
            if (game.State != GameState.Scavenging)
                return false;
            if (!house.Interactions.DismissContainer())
                game.SetPaused(!game.IsPaused);
            return true;
        }

        private void ShowState(GameState state)
        {
            elapsed = 0f;
            CloseModal();
            FlowUI.Remove(pause);
            pause = null;
            FlowUI.Remove(page);
            page = Layer("Phase");
            RectTransform root = Reference(page);
            AudioManager audio = AudioManager.Instance;
            switch (state)
            {
                case GameState.MainMenu:
                    house.End();
                    audio.PlayBgm(AudioKeys.Menu);
                    audio.PlaySfx(AudioKeys.Alarm);
                    menu = new MainMenuUI(ui, page, root, game.StartNewGame, () => Rules(0), Volume, Quit, Gallery);
                    break;
                case GameState.DailyBriefing:
                    house.End();
                    periods = 0;
                    audio.PlayBgm(AudioKeys.Menu);
                    daily = new DailyInfoUI(ui, page, root, game.Session, () => game.BeginScavenging());
                    break;
                case GameState.Scavenging:
                    house.Begin(ui.Font);
                    audio.StopBgm();
                    audio.PlayBgm(AudioKeys.Scavenge);
                    timer = new ScavengingTimer(game);
                    hud = new ScavengingHUD(ui, root, game.Session, () => game.SetPaused(true));
                    hud.Refresh(game.Session.RemainingSeconds, false, house.Player.NormalizedHousePosition);
                    break;
                case GameState.Transit:
                    house.Player.CanMove = false;
                    house.Interactions.DismissContainer();
                    transition = new TransitionUI(ui, page, root, game.Session.RemainingSeconds <= 0f);
                    break;
                case GameState.Classroom:
                    house.End();
                    audio.PlayBgm(AudioKeys.Classroom);
                    ClassroomHandoffPlaceholderUI.Build(ui, page, root, game.Session, Simulate, game.ReturnToMainMenu);
                    break;
                case GameState.Ending:
                    EndingDefinition ending = CatchUpCatalog.Endings.First(entry => entry.Id == game.EndingId);
                    audio.StopBgm();
                    bool failed = ending.Type == "fail";
                    audio.PlayBgm(failed ? AudioKeys.GameOver : AudioKeys.Victory);
                    audio.PlaySfx(failed ? AudioKeys.Fail : AudioKeys.Success);
                    EndingUI.Build(ui, page, root, game.Session, ending, periods, game.StartNewGame, game.ReturnToMainMenu);
                    break;
            }
        }

        private void ShowPause(bool paused)
        {
            if (!paused)
            {
                CloseModal();
                FlowUI.Remove(pause);
                pause = null;
                return;
            }
            if (game.State != GameState.Scavenging)
                return;

            pause = FlowUI.Cover(canvas, FlowUI.Ink);
            PauseMenuUI.Build(ui, pause, Reference(pause), () => game.SetPaused(false), game.StartNewGame,
                Volume, game.ReturnToMainMenu);
        }

        private void Simulate(int satiety, int spirit, int violations, int completedPeriods, bool clear, bool useItem)
        {
            if (game.State != GameState.Classroom || (!Application.isEditor && !Debug.isDebugBuild))
                return;

            GameSessionData session = game.Session;
            session.Satiety = satiety;
            session.Spirit = spirit;
            session.Violations = violations;
            if (useItem && session.Bag.Count > 0)
                session.MarkItemUsed(session.Bag[0].Id);
            periods = completedPeriods;
            game.CompleteClassroom(clear);
        }

        private void Rules(int selected)
        {
            string[] tabs = { "搜刮", "上課", "勝負" };
            string[] rules =
            {
                "你有 60 秒在家中搜刮。WASD 或方向鍵移動，靠近後左鍵拾取或開容器。\n\n背包只有 12 格，右鍵可丟棄。到玄關按 E 出門，每剩滿 10 秒，起始精神 +2。",
                "帶著背包上課。上課時會遇到需要做選擇的事件，部分選項需要指定道具。\n\n每節下課通常扣 12 飽食與 8 精神，可用道具補充。午餐可用多件消耗品。",
                "違規達 3 次、飽食或精神歸零都會失敗。\n\n撐過第 8 節可通關。空包與壓線生還有隱藏結局，其他通關依飽食、精神與違規評為 S、A 或 B。"
            };
            RectTransform panel = Dialog("規則說明", 900, 640);
            for (int i = 0; i < tabs.Length; i++)
            {
                int tab = i;
                Button button = ui.Button(panel, tabs[i], -240 + i * 240, -140, 210, 64, () => Rules(tab), 29);
                button.interactable = i != selected;
            }

            ui.Text(panel, rules[selected], 0, 65, 740, 310, 34, FlowUI.Ink, TextAnchor.MiddleLeft);
        }

        private void Volume()
        {
            RectTransform panel = Dialog("音量設定", 760, 430);
            AudioManager audio = AudioManager.Instance;
            ui.Volume(panel, -27, "音樂", audio.BgmVolume, audio.SetBgmVolume);
            ui.Volume(panel, 76, "音效", audio.SfxVolume, audio.SetSfxVolume);
            ui.Button(panel, "試聽音效", 72, 155, 195, 50, () => { }, 23);
        }

        private void Quit()
        {
            RectTransform panel = Dialog("真的要蹺課嗎？", 620, 340);
            ui.Button(panel, "是", -118, 56, 190, 76, () =>
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });
            ui.Button(panel, "否", 118, 56, 190, 76, CloseModal);
        }

        private void Gallery()
        {
            RectTransform panel = Dialog("結局圖鑑", 1350, 800);
            for (int i = 0; i < CatchUpCatalog.Endings.Count; i++)
            {
                EndingDefinition ending = CatchUpCatalog.Endings[i];
                float x = -459 + i % 4 * 306;
                float y = -117 + i / 4 * 284;
                if (EndingGalleryStorage.Has(ending.Id))
                {
                    ui.Button(panel, ending.Name, x, y, 284, 255, () => GalleryDetails(ending), 25);
                    continue;
                }

                var card = FlowUI.Box(panel, x, y, 284, 255, new Color32(100, 91, 98, 255)).rectTransform;
                FlowUI.Box(card, 0, -42, 66, 66, Color.black);
                FlowUI.Box(card, 0, 37, 112, 102, Color.black);
                ui.Text(card, "未解鎖", 0, 102, 240, 40, 23, FlowUI.Paper);
            }
        }

        private void GalleryDetails(EndingDefinition ending)
        {
            AudioManager.Instance.PlaySfx(AudioKeys.CardFlip);
            RectTransform panel = Dialog(ending.Name, 850, 450);
            ui.Text(panel, ending.Illustration + "\n\n" + ending.Dialogue, 0, 0, 740, 210, 32, FlowUI.Ink);
            ui.Button(panel, "回圖鑑", 0, 155, 245, 64, Gallery, 28);
        }

        private RectTransform Dialog(string title, float width, float height)
        {
            CloseModal();
            modal = FlowUI.Cover(canvas, new Color(0.07f, 0.04f, 0.09f, 0.8f));
            Transform root = Reference(modal);
            RectTransform panel = FlowUI.Box(root, 0, 0, width, height, FlowUI.Paper, true).rectTransform;
            ui.Text(panel, title, 0, -height / 2 + 59, width - 140, 86, 49, FlowUI.Ink);
            ui.Button(panel, "×", width / 2 - 43, -height / 2 + 43, 50, 50, CloseModal);
            return panel;
        }

        private void CloseModal()
        {
            FlowUI.Remove(modal);
            modal = null;
        }

        private RectTransform Layer(string name)
        {
            RectTransform layer = FlowUI.Rect(canvas, name, 0, 0, 0, 0);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            return layer;
        }

        private static RectTransform Reference(Transform parent) => FlowUI.Rect(parent, "1920 × 1080", 0, 0, 1920, 1080);

        private void OnDestroy()
        {
            if (game != null)
            {
                game.StateChanged -= ShowState;
                game.PauseChanged -= ShowPause;
                game.SetPaused(false);
            }
            if (ui != null && ui.Font != null && ui.Font.name != "LegacyRuntime")
                Destroy(ui.Font);
        }
    }
}
