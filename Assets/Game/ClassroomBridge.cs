using System;
using System.Collections.Generic;
using System.Reflection;
using Rush.Events;
using Rush.Shared;
using Rush.Unity;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CatchUp
{
    /// <summary>搜刮（CatchUp）和教室事件系統（Rush）的接點：進教室時建立聯絡簿畫面，上完課把結果寫回 Session。</summary>
    internal sealed class ClassroomBridge : MonoBehaviour
    {
        // 兩邊道具代號不同的部分（搜刮 → 事件系統），其餘一樣
        private static readonly Dictionary<string, string> Renamed = new Dictionary<string, string>
        {
            { "math_textbook", ItemIds.MathBook }, { "handout_folder", ItemIds.Handout },
            { "water_bottle", ItemIds.Water }, { "tissues", ItemIds.Tissue },
            { "school_jacket", ItemIds.Jacket }, { "coin_purse", ItemIds.Coins },
            { "report_poster", ItemIds.Poster }
        };

        private GameManager game;
        private ClassroomController controller;
        private FlowUI ui;
        private GameObject pause;

        // 不改組員的程式：訂閱 GameManager 原本就有的 ClassroomReady
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Hook()
        {
            GameManager manager = GameManager.Instance;
            if (manager != null)
                manager.ClassroomReady += _ => Open(manager);
        }

        private static string ToEventId(string id) => Renamed.TryGetValue(id, out var mapped) ? mapped : id;

        internal static void Open(GameManager game)
        {
            GameSessionData session = game.Session;
            var input = new ScavengeResult
            {
                // 事件系統用同一套公式算提早出門的精神加成，這裡傳秒數即可，不會重複加
                secondsLeft = session.RemainingSeconds,
                briefing = new DayBriefing
                {
                    weather = session.Weather switch
                    {
                        CatchUp.Weather.Rain => Rush.Shared.Weather.Rain,
                        CatchUp.Weather.ColdWave => Rush.Shared.Weather.Cold,
                        _ => Rush.Shared.Weather.Sunny
                    },
                    hintEventId = session.GuaranteedEventId
                }
            };
            foreach (ItemDefinition item in session.Bag)
                input.itemIds.Add(ToEventId(item.Id));
            GameSession.Scavenge = input;

            var room = new GameObject("Classroom");
            var bridge = room.AddComponent<ClassroomBridge>();
            bridge.game = game;
            bridge.controller = room.AddComponent<ClassroomController>();
            var view = room.AddComponent<ClassroomUI>();
            view.IsPaused = () => game.IsPaused;
            view.Finished = bridge.Finish;
            view.Restarted = game.StartNewGame;
            view.ToMenu = game.ReturnToMainMenu;
            bridge.ui = new FlowUI(FlowUI.LoadFont());
            game.StateChanged += bridge.Leave;
            game.PauseChanged += bridge.ShowPause;
        }

        private void Finish()
        {
            DaySession day = controller.Day;
            GameSessionData session = game.Session;
            session.Satiety = day.Hunger;
            session.Spirit = day.Spirit;
            session.Violations = day.Violations;
            session.PhoneBattery = day.Battery;
            foreach (ItemDefinition item in session.Bag)
                if (((ICollection<string>)day.Used).Contains(ToEventId(item.Id)))
                    session.MarkItemUsed(item.Id);

            bool cleared = day.Ending == Ending.RankS || day.Ending == Ending.RankA || day.Ending == Ending.RankB ||
                day.Ending == Ending.EmptyHands || day.Ending == Ending.CloseCall;
            bool failedAtBreak = day.Message.StartsWith("下課了", StringComparison.Ordinal);
            int periods = day.Ending == Ending.EmptyHands ? 0 : cleared ? Rules.Periods : Math.Max(0, failedAtBreak ? day.Period : day.Period - 1);
            // 結局畫面的「撐過節數」是 GameFlowUI 的私有欄位，這裡代填，免得顯示 0
            typeof(GameFlowUI).GetField("periods", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(FindAnyObjectByType<GameFlowUI>(), periods);
            game.CompleteClassroom(cleared);
        }

        private void Update()
        {
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                game.SetPaused(!game.IsPaused);
        }

        // 直接沿用組員的暫停選單和音量滑桿
        private void ShowPause(bool paused)
        {
            ClosePause();
            if (!paused) return;
            RectTransform root = PauseLayer(out RectTransform mask);
            PauseMenuUI.Build(ui, mask, root, () => game.SetPaused(false), game.StartNewGame,
                ShowVolume, game.ReturnToMainMenu);
        }

        private void ShowVolume()
        {
            ClosePause();
            RectTransform root = PauseLayer(out _);
            FlowUI.Box(root, 0, 0, 760, 430, FlowUI.Paper, true);
            ui.Text(root, "音量設定", 0, -156, 620, 86, 49, FlowUI.Ink);
            AudioManager audio = AudioManager.Instance;
            ui.Volume(root, -27, "音樂", audio.BgmVolume, audio.SetBgmVolume);
            ui.Volume(root, 76, "音效", audio.SfxVolume, audio.SetSfxVolume);
            ui.Button(root, "返回", 0, 155, 195, 50, () => ShowPause(true), 23);
        }

        private RectTransform PauseLayer(out RectTransform mask)
        {
            pause = new GameObject("Pause", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            pause.transform.SetParent(transform, false);
            var canvas = pause.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            var scaler = pause.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            mask = FlowUI.Cover(pause.transform, new Color32(28, 23, 32, 255));
            return FlowUI.Rect(pause.transform, "1920 × 1080", 0, 0, 1920, 1080);
        }

        private void ClosePause()
        {
            if (pause == null) return;
            pause.SetActive(false);
            Destroy(pause);
            pause = null;
        }

        private void Leave(GameState state)
        {
            if (state != GameState.Classroom && state != GameState.Ending)   // 結局畫在日記本上，保留著
                Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (game == null) return;
            game.StateChanged -= Leave;
            game.PauseChanged -= ShowPause;
        }
    }
}
