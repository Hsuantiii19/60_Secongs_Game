using System;
using System.Collections.Generic;
using Rush.Events;
using Rush.Shared;
using UnityEngine;

namespace Rush.Unity
{
    /// <summary>掛在 School 場景的空物件上。正式 UI 讀 Day、呼叫 Day 的三個方法即可。</summary>
    public class ClassroomController : MonoBehaviour
    {
        [Header("單獨測試用（沒有經過搜刮場景時才生效）")]
        public List<string> testItems = new List<string>
        {
            ItemIds.Phone, ItemIds.StudentId, ItemIds.MathBook, ItemIds.PencilCase, ItemIds.ContactBook,
            ItemIds.RiceBall, ItemIds.Water, ItemIds.Lunchbox, ItemIds.Cookies, ItemIds.Tissue
        };
        public Weather testWeather = Weather.Sunny;
        public string testHintEvent = "E04";
        public float testSecondsLeft = 14;

        public DaySession Day { get; private set; }

        void Awake() => StartDay();

        public void StartDay()
        {
            var problems = DataValidator.Check(GameData.Items, GameData.Events);
            problems.InsertRange(0, GameData.Errors);
            foreach (var error in problems)
                Debug.LogError("[資料錯誤] " + error);

            var input = GameSession.Scavenge ?? new ScavengeResult
            {
                itemIds = new List<string>(testItems),
                briefing = new DayBriefing { weather = testWeather, hintEventId = testHintEvent },
                secondsLeft = testSecondsLeft
            };
            Day = new DaySession(GameData.Items, GameData.Events, input, new System.Random());
        }
    }
}
