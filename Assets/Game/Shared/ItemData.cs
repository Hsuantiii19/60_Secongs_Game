using System;
using System.Collections.Generic;

namespace Rush.Shared
{
    /// <summary>欄位名稱要和 items.json 一樣。</summary>
    [Serializable]
    public class ItemData
    {
        public string id;
        public int no;
        public string name;
        public int slots;
        public int uses;            // 0 = 不限次數
        public bool usableAtBreak;
        public bool lunchOnly;      // 只有午餐時間能用
        public bool freeAction;     // 不佔下課的使用機會
        public int breakHunger;
        public int breakSpirit;
        public int breakBattery;
        public int batteryCost;
        public int sideChance;      // 副作用機率 %
        public int sideSpirit;
    }

    [Serializable]
    public class ItemFile { public ItemData[] items; }
}
