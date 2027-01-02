using System;

namespace Rush.Events
{
    /// <summary>欄位名稱要和 events.json 一樣。沒寫的欄位就是 0 / false / 空。</summary>
    [Serializable]
    public class OptionData
    {
        public string label;
        public string[] requires;
        public bool needsBattery;
        public int batteryCost;
        public int hunger, spirit, violation;               // 成功時
        public int failChance;                              // 失敗機率 %
        public int failHunger, failSpirit, failViolation;   // 失敗時（取代上面三個）
        public bool favor;          // 屬於「借／偷看」，可被同學的人情保底
        public bool grantFavor;
        public int addBattery;
        public bool disablePhone;
        public string setFlag;
    }

    [Serializable]
    public class EventData
    {
        public string id;
        public string kind;             // fixed / period1 / middle / period8
        public string title;
        public string text;
        public OptionData[] options;
        public string forceWeather;     // 這種天氣一定出現
        public string excludeWeather;   // 這種天氣不會出現
        public string requiresToDraw;   // 沒帶這個道具就不抽
        public bool emptiesBattery;
    }

    [Serializable]
    public class EventFile { public EventData[] events; }
}
