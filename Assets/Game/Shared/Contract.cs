// 三個人共用的「交接介面」。要改這個檔案，先在群組講一聲。
using System;
using System.Collections.Generic;

namespace Rush.Shared
{
    public enum Weather { Sunny, Rain, Cold }

    /// <summary>道具 id。名稱、格數、次數寫在 Resources/Data/items.json。</summary>
    public static class ItemIds
    {
        public const string MathBook = "math_book", Handout = "handout", PencilCase = "pencil_case",
            StudentId = "student_id", Phone = "phone", Earphones = "earphones", PowerBank = "power_bank",
            RiceBall = "rice_ball", Cookies = "cookies", Water = "water", EnergyDrink = "energy_drink",
            Lunchbox = "lunchbox", Tissue = "tissue", Umbrella = "umbrella", Jacket = "jacket",
            Mask = "mask", ContactBook = "contact_book", Coins = "coins", Poster = "poster";
    }

    /// <summary>今日情報：搜刮開始前抽一次。</summary>
    [Serializable]
    public class DayBriefing
    {
        public Weather weather;
        public string hintEventId;
        public string hintText;

        static readonly string[,] Hints =
        {
            { "E04", "聽說今天會抽查課本" }, { "E05", "老師昨天說要小考…" },
            { "E09", "今天好像要抽組上台" }, { "E18", "作業是今天交對吧？" }
        };

        public static DayBriefing Roll(Random rng)
        {
            int h = rng.Next(Hints.GetLength(0));
            return new DayBriefing { weather = (Weather)rng.Next(3), hintEventId = Hints[h, 0], hintText = Hints[h, 1] };
        }
    }

    /// <summary>搜刮系統的輸出，也是事件系統唯一的輸入。</summary>
    [Serializable]
    public class ScavengeResult
    {
        public List<string> itemIds = new List<string>();
        public DayBriefing briefing = new DayBriefing();
        public float secondsLeft;
    }

    /// <summary>跨場景傳資料用。</summary>
    public static class GameSession
    {
        public static ScavengeResult Scavenge;
    }
}
