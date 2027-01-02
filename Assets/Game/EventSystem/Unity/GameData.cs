using System.Collections.Generic;
using System.Linq;
using Rush.Events;
using Rush.Shared;
using UnityEngine;

namespace Rush.Unity
{
    /// <summary>讀 Resources/Data 裡企劃的 JSON。搜刮系統也用這個拿道具 id、名稱和格數。</summary>
    public static class GameData
    {
        static ItemData[] items;
        static EventData[] events;
        static Dictionary<string, EndingData> endings;

        /// <summary>讀檔時看不懂的地方。</summary>
        public static readonly List<string> Errors = new List<string>();

        public static ItemData[] Items { get { Load(); return items; } }
        public static EventData[] Events { get { Load(); return events; } }
        public static EndingData Ending(string id) { Load(); return endings.TryGetValue(id, out var e) ? e : null; }

        static void Load()
        {
            if (items != null) return;
            Errors.Clear();
            items = TeamData.Items(Read<RawItemFile>("Data/items"), Errors);
            events = TeamData.Events(Read<RawEventFile>("Data/events"), items, Errors);
            endings = Read<EndingFile>("Data/endings").endings.ToDictionary(e => e.id);
        }

        static T Read<T>(string path) => JsonUtility.FromJson<T>(Resources.Load<TextAsset>(path).text);

        // Unity 關掉 Domain Reload 時，下次 Play 也要重新讀檔
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => items = null;
    }
}
