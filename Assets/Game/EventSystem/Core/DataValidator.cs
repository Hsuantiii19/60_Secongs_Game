using System.Collections.Generic;
using System.Linq;
using Rush.Shared;

namespace Rush.Events
{
    /// <summary>企劃改完 JSON 後，一執行就會指出哪裡寫錯。</summary>
    public static class DataValidator
    {
        public static List<string> Check(ItemData[] items, EventData[] events)
        {
            var errors = new List<string>();
            var ids = new HashSet<string>();
            foreach (var i in items)
                if (!ids.Add(i.id)) errors.Add("道具 id 重複：" + i.id);

            var seen = new HashSet<string>();
            foreach (var e in events)
            {
                if (!seen.Add(e.id)) errors.Add("事件 id 重複：" + e.id);
                if (e.options == null || e.options.Length < 2 || e.options.Length > 4)
                { errors.Add(e.id + "：選項要有 2～4 個"); continue; }
                if (!e.options.Any(o => (o.requires == null || o.requires.Length == 0) && !o.needsBattery))
                    errors.Add(e.id + "：至少要有一個不需道具的選項");
                foreach (var o in e.options)
                    foreach (var r in o.requires ?? new string[0])
                        if (!ids.Contains(r)) errors.Add($"{e.id}「{o.label}」：沒有這個道具 {r}");
            }
            foreach (var f in new[] { "F1", "F2", "F3", "F4" })
                if (!seen.Contains(f)) errors.Add("缺少固定事件 " + f);
            if (!events.Any(e => e.kind == "period1")) errors.Add("缺少第 1 節事件");
            if (!events.Any(e => e.kind == "period8")) errors.Add("缺少第 8 節事件");
            if (events.Count(e => e.kind == "middle") < 8) errors.Add("第 2～7 節事件至少要 8 個");
            return errors;
        }
    }
}
