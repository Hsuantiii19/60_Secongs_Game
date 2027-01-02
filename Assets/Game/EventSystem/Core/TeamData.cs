// 把企劃的 JSON（中文道具名、文字寫的結果）轉成程式用的資料。
// 企劃照原本的格式改就好；看不懂的寫法會列在 errors 裡。
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Rush.Shared;

namespace Rush.Events
{
    [Serializable] public class RawItem { public int id; public string name; public int slots; public int uses; }
    [Serializable] public class RawItemFile { public RawItem[] items; }
    [Serializable] public class RawOption { public string label; public string[] requiredItems; public string result; }
    [Serializable] public class RawEvent { public string id, category, title, text; public RawOption[] options; }
    [Serializable] public class RawEventFile { public RawEvent[] events; }
    [Serializable] public class EndingData { public string id, name, illustration, dialogue; }
    [Serializable] public class EndingFile { public EndingData[] endings; }

    public static class TeamData
    {
        // 依企劃的道具編號 1～19 排列
        static readonly string[] Ids =
        {
            ItemIds.MathBook, ItemIds.Handout, ItemIds.PencilCase, ItemIds.StudentId, ItemIds.Phone,
            ItemIds.Earphones, ItemIds.PowerBank, ItemIds.RiceBall, ItemIds.Cookies, ItemIds.Water,
            ItemIds.EnergyDrink, ItemIds.Lunchbox, ItemIds.Tissue, ItemIds.Umbrella, ItemIds.Jacket,
            ItemIds.Mask, ItemIds.ContactBook, ItemIds.Coins, ItemIds.Poster
        };

        public static ItemData[] Items(RawItemFile file, List<string> errors)
        {
            var list = new List<ItemData>();
            foreach (var raw in file.items)
            {
                if (raw.id < 1 || raw.id > Ids.Length) { errors.Add($"道具編號 {raw.id}「{raw.name}」程式裡沒有"); continue; }
                var item = new ItemData
                {
                    id = Ids[raw.id - 1], no = raw.id, name = raw.name, slots = raw.slots,
                    uses = Math.Max(0, raw.uses)   // -1 = 不限
                };
                AddBreakRule(item);
                list.Add(item);
            }
            return list.ToArray();
        }

        /// <summary>下課使用的效果。企劃的 items.json 只有文字說明，數值寫在這裡。</summary>
        static void AddBreakRule(ItemData i)
        {
            switch (i.id)
            {
                // 手機的次數就是電量，不另外扣次數
                case ItemIds.Phone: i.uses = 0; i.usableAtBreak = true; i.breakSpirit = 12; i.batteryCost = 1; break;
                case ItemIds.PowerBank: i.usableAtBreak = true; i.breakBattery = 3; i.freeAction = true; break;
                case ItemIds.RiceBall: i.usableAtBreak = true; i.breakHunger = 30; break;
                case ItemIds.Cookies: i.usableAtBreak = true; i.breakHunger = 15; break;
                case ItemIds.Water: i.usableAtBreak = true; i.breakSpirit = 8; break;
                case ItemIds.EnergyDrink: i.usableAtBreak = true; i.breakSpirit = 30; i.sideChance = 30; i.sideSpirit = -5; break;
                case ItemIds.Lunchbox: i.usableAtBreak = true; i.breakHunger = 40; i.lunchOnly = true; break;
            }
        }

        public static EventData[] Events(RawEventFile file, ItemData[] items, List<string> errors)
        {
            var list = new List<EventData>();
            foreach (var raw in file.events)
            {
                var e = new EventData { id = raw.id, title = raw.title, text = raw.text };
                switch (raw.category)
                {
                    case "fixed": e.kind = "fixed"; break;
                    case "period_1": e.kind = "period1"; break;
                    case "period_2_7": e.kind = "middle"; break;
                    case "period_8": e.kind = "period8"; break;
                    default: errors.Add($"{raw.id}：沒有這種 category {raw.category}"); break;
                }
                // 「手機電量設為 0 後結算」是規則，不顯示給玩家
                if (e.text.Contains("電量設為 0"))
                {
                    e.emptiesBattery = true;
                    e.requiresToDraw = ItemIds.Phone;
                    e.text = Regex.Replace(e.text, "手機電量設為 0[^。]*。", "");
                }
                if (e.id == "E07") e.forceWeather = "Cold";
                if (e.id == "E13") { e.forceWeather = "Rain"; e.excludeWeather = "Sunny"; }
                e.options = (raw.options ?? new RawOption[0]).Select(o => Option(raw.id, o, items, errors)).ToArray();
                list.Add(e);
            }
            return list.ToArray();
        }

        static OptionData Option(string eventId, RawOption raw, ItemData[] items, List<string> errors)
        {
            var where = $"{eventId}「{raw.label}」";
            var required = new List<string>();
            foreach (var name in raw.requiredItems ?? new string[0])
            {
                var match = items.Where(i => i.name.Contains(name)).ToList();
                if (match.Count == 1) required.Add(match[0].id);
                else errors.Add($"{where}：道具名稱「{name}」對不到唯一的道具");
            }
            var o = new OptionData { label = raw.label, requires = required.ToArray() };
            o.needsBattery = required.Contains(ItemIds.Phone) && !raw.label.Contains("塞抽屜");
            o.favor = required.Count == 0 && (raw.label.Contains("借") || raw.label.Contains("偷看"));
            Result(where, raw.result ?? "", o, errors);
            return o;
        }

        class Effect
        {
            public int hunger, spirit, violation;
        }

        static void Result(string where, string text, OptionData o, List<string> errors)
        {
            text = text.Replace('−', '-').Replace('＋', '+').Replace('％', '%');

            int later = text.IndexOf("之後遇到", StringComparison.Ordinal);
            if (later >= 0) { o.setFlag = "homework_done"; text = text.Substring(0, later); }

            var always = new Effect();
            var chances = new List<(int percent, Effect effect)>();
            foreach (var part in text.Split(new[] { '；', ';', '，', ',' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var clause = part.Trim();
                var target = always;
                var chance = Regex.Match(clause, @"^(\d+)%\s*");
                if (chance.Success)
                {
                    target = new Effect();
                    chances.Add((int.Parse(chance.Groups[1].Value), target));
                    clause = clause.Substring(chance.Length);
                }

                Match m;
                if ((m = Regex.Match(clause, @"^(飽食度|精神值|違規次數)\s*([+-]\d+)$")).Success)
                {
                    int value = int.Parse(m.Groups[2].Value);
                    if (m.Groups[1].Value == "飽食度") target.hunger += value;
                    else if (m.Groups[1].Value == "精神值") target.spirit += value;
                    else target.violation += value;
                }
                else if ((m = Regex.Match(clause, @"^耗電量\s*(\d+)$")).Success) o.batteryCost = int.Parse(m.Groups[1].Value);
                else if ((m = Regex.Match(clause, @"^電量\s*\+(\d+)$")).Success) o.addBattery = int.Parse(m.Groups[1].Value);
                else if (clause == "本局手機失效") o.disablePhone = true;
                else if (clause.StartsWith("下一次")) o.grantFavor = true;
                else if (clause != "沒事" && clause != "無變化" && clause != "")
                    errors.Add($"{where}：看不懂「{clause}」");
            }

            // 一個機率 = 有機會多發生一件事；兩個機率 = 二選一
            Effect success = new Effect(), failure = new Effect();
            if (chances.Count == 1) { o.failChance = chances[0].percent; failure = chances[0].effect; }
            else if (chances.Count == 2)
            {
                if (chances[0].percent + chances[1].percent != 100) errors.Add(where + "：兩個機率加起來要是 100%");
                success = chances[0].effect;
                o.failChance = chances[1].percent;
                failure = chances[1].effect;
            }
            else if (chances.Count > 2) errors.Add(where + "：最多兩個機率");

            o.hunger = always.hunger + success.hunger;
            o.spirit = always.spirit + success.spirit;
            o.violation = always.violation + success.violation;
            if (o.failChance > 0)
            {
                o.failHunger = always.hunger + failure.hunger;
                o.failSpirit = always.spirit + failure.spirit;
                o.failViolation = always.violation + failure.violation;
            }
        }
    }
}
