// 一整天的流程與規則。不依賴 UnityEngine，畫面只要讀狀態、呼叫三個方法：
// Choose(選項)、UseItem(道具)、Continue()。
using System;
using System.Collections.Generic;
using System.Linq;
using Rush.Shared;

namespace Rush.Events
{
    public enum Phase { Event, Result, Break, Ended }
    public enum Ending { None, RankS, RankA, RankB, Starved, SoulOut, Office, EmptyHands, CloseCall }

    public class DaySession
    {
        public int Hunger { get; private set; } = Rules.StartHunger;
        public int Spirit { get; private set; } = Rules.StartSpirit;
        public int Violations { get; private set; }
        public int Battery { get; private set; }
        public Phase Phase { get; private set; }
        public Ending Ending { get; private set; } = Ending.None;
        public EventData Current { get; private set; }
        /// <summary>目前第幾節（1～8）。早自習時是 0。</summary>
        public int Period { get; private set; }
        public bool IsLunchBreak { get; private set; }
        public string Message { get; private set; } = "";
        public IReadOnlyList<string> Plan => plan;

        /// <summary>今天用過的道具（結算畫面用）。</summary>
        public IReadOnlyCollection<string> Used => used;
        readonly HashSet<string> used = new HashSet<string>();

        readonly Dictionary<string, ItemData> items;
        readonly Dictionary<string, EventData> events;
        readonly Dictionary<string, int> bag = new Dictionary<string, int>();  // id -> 剩餘次數
        readonly List<string> plan;
        readonly Queue<string> steps = new Queue<string>();
        readonly HashSet<string> flags = new HashSet<string>();
        readonly Random rng;
        bool favor, breakActionUsed;
        int pendingSpirit;
        readonly bool startedEmpty;

        public DaySession(ItemData[] itemList, EventData[] eventList, ScavengeResult input,
                          Random rng, List<string> fixedPlan = null)
        {
            this.rng = rng;
            items = itemList.ToDictionary(i => i.id);
            events = eventList.ToDictionary(e => e.id);
            foreach (var id in input.itemIds)
                bag[id] = items[id].uses;
            startedEmpty = bag.Count == 0;
            Battery = bag.ContainsKey(ItemIds.Phone) ? Rules.MaxBattery : 0;
            int bonus = (int)(input.secondsLeft / Rules.SecondsPerBonus) * Rules.SpiritPerBonus;
            Spirit = Clamp(Rules.StartSpirit + bonus);
            plan = fixedPlan ?? EventDeck.Draw(eventList, input, rng);

            // 兩手空空就出門：直接是隱藏結局，不用上課
            if (startedEmpty) { Finish(); return; }

            // "P2" = 第 2 節事件，"D" = 下課扣值，"B" = 下課面板，"L" = 午餐下課
            steps.Enqueue("F1");
            for (int p = 1; p <= Rules.Periods; p++)
            {
                steps.Enqueue("P" + p);
                if (p == Rules.Periods) break;
                steps.Enqueue("D");
                if (p == 4) { steps.Enqueue("F2"); steps.Enqueue("L"); steps.Enqueue("F3"); }
                else steps.Enqueue("B");
                if (p == 6) steps.Enqueue("F4");
            }
            Advance();
        }

        // ---------- 查詢 ----------
        public bool Has(string id) => bag.ContainsKey(id);
        public int UsesLeft(string id) => bag.TryGetValue(id, out var n) ? n : 0;
        public ItemData Item(string id) => items[id];
        public IEnumerable<string> Bag => bag.Keys;

        /// <summary>選項不能選時回傳原因，可以選回傳 null。</summary>
        public string BlockReason(OptionData o)
        {
            foreach (var id in o.requires ?? new string[0])
            {
                if (!Has(id)) return "你沒帶" + items[id].name;
                if (items[id].uses > 0 && bag[id] <= 0) return items[id].name + "用完了";
            }
            if (o.needsBattery && Battery <= 0) return "手機沒電";
            return null;
        }

        public bool CanUse(string id)
        {
            if (Phase != Phase.Break || !Has(id)) return false;
            var it = items[id];
            if (!it.usableAtBreak) return false;
            if (it.lunchOnly && !IsLunchBreak) return false;
            if (it.uses > 0 && bag[id] <= 0) return false;
            if (it.batteryCost > 0 && Battery < it.batteryCost) return false;
            if (it.breakBattery > 0 && (!Has(ItemIds.Phone) || Battery >= Rules.MaxBattery)) return false;
            return it.freeAction || IsLunchBreak || !breakActionUsed;
        }

        // ---------- 操作 ----------
        public bool Choose(int index)
        {
            if (Phase != Phase.Event || index < 0 || index >= Current.options.Length) return false;
            var o = Current.options[index];
            if (BlockReason(o) != null) return false;

            foreach (var id in o.requires ?? new string[0])
            {
                used.Add(id);
                if (items[id].uses > 0) bag[id]--;
                SideEffect(items[id]);
            }

            bool saved = o.favor && favor;
            bool failed = !saved && o.failChance > 0 && rng.Next(100) < o.failChance;
            if (saved) favor = false;

            int h = failed ? o.failHunger : o.hunger;
            int s = failed ? o.failSpirit : o.spirit;
            int v = failed ? o.failViolation : o.violation;
            if (saved) { h = Math.Max(0, h); s = Math.Max(0, s); v = 0; }

            int batteryBefore = Battery;
            Battery = Math.Min(Rules.MaxBattery, Math.Max(0, Battery - o.batteryCost + o.addBattery));
            if (o.disablePhone) { bag.Remove(ItemIds.Phone); Battery = 0; }
            if (o.grantFavor) favor = true;
            if (!string.IsNullOrEmpty(o.setFlag)) flags.Add(o.setFlag);

            Apply(h, s, v);
            Message = Describe(o.label, h, s, v, Battery - batteryBefore, o.disablePhone) + (v > 0 ? "（被抓到了！）" : "");
            if (!CheckFail()) Phase = Phase.Result;
            return true;
        }

        public bool UseItem(string id)
        {
            if (!CanUse(id)) return false;
            var it = items[id];
            used.Add(id);
            if (it.uses > 0) bag[id]--;
            if (!it.freeAction) breakActionUsed = true;
            int batteryBefore = Battery;
            Battery = Math.Min(Rules.MaxBattery, Battery - it.batteryCost + it.breakBattery);
            Apply(it.breakHunger, it.breakSpirit, 0);
            SideEffect(it);
            Message = Describe(it.name, it.breakHunger, it.breakSpirit, 0, Battery - batteryBefore, false);
            return true;
        }

        /// <summary>看完結果、或下課按「上課去」。</summary>
        public void Continue()
        {
            if (Phase == Phase.Result || Phase == Phase.Break) Advance();
        }

        // ---------- 內部 ----------
        // 提神飲料：不管在下課或上課喝，下一節都可能尿急
        void SideEffect(ItemData it)
        {
            if (it.sideChance > 0 && rng.Next(100) < it.sideChance) pendingSpirit += it.sideSpirit;
        }

        void Advance()
        {
            while (steps.Count > 0)
            {
                var step = steps.Dequeue();
                if (step == "D")
                {
                    Apply(-Rules.DecayHunger, -Rules.DecaySpirit, 0);
                    Message = $"下課了。飽食 -{Rules.DecayHunger}、精神 -{Rules.DecaySpirit}";
                    if (CheckFail()) return;
                    continue;
                }
                if (step == "B" || step == "L")
                {
                    IsLunchBreak = step == "L";
                    if (IsLunchBreak) Message = "";   // 不要留著午餐事件的結果
                    breakActionUsed = false;
                    Phase = Phase.Break;
                    return;
                }
                if (step[0] == 'P')
                {
                    Period = int.Parse(step.Substring(1));
                    Current = events[plan[Period - 1]];
                    if (Current.id == "E18" && flags.Contains("homework_done")) Current = HandIn(Current);
                    Message = "";
                    if (pendingSpirit != 0)
                    {
                        Apply(0, pendingSpirit, 0);
                        Message = "突然尿急… 精神 " + pendingSpirit;
                        pendingSpirit = 0;
                        if (CheckFail()) return;
                    }
                }
                else
                {
                    Current = events[step];
                    Message = "";
                }
                if (Current.emptiesBattery) Battery = 0;
                Phase = Phase.Event;
                return;
            }
            Finish();
        }

        // 午休補過作業：直接交，不需要道具
        static EventData HandIn(EventData e) => new EventData
        {
            id = e.id, kind = e.kind, title = e.title, text = e.text + "你午休已經補好了。",
            options = new[] { new OptionData { label = "直接交", requires = new string[0], spirit = 10 } }
        };

        void Apply(int h, int s, int v)
        {
            Hunger = Clamp(Hunger + h);
            Spirit = Clamp(Spirit + s);
            Violations += v;
        }

        static int Clamp(int x) => Math.Max(0, Math.Min(Rules.MaxStat, x));

        bool CheckFail()
        {
            if (Violations >= Rules.MaxViolation) Ending = Ending.Office;
            else if (Hunger <= 0) Ending = Ending.Starved;
            else if (Spirit <= 0) Ending = Ending.SoulOut;
            else return false;
            Phase = Phase.Ended;
            return true;
        }

        void Finish()
        {
            if (startedEmpty) Ending = Ending.EmptyHands;
            else if (Spirit < 10) Ending = Ending.CloseCall;
            else if (Violations == 0 && Hunger >= 50 && Spirit >= 50) Ending = Ending.RankS;
            else if (Violations <= 1 && Hunger >= 30 && Spirit >= 30) Ending = Ending.RankA;
            else Ending = Ending.RankB;
            Phase = Phase.Ended;
        }

        static string Describe(string what, int h, int s, int v, int battery, bool phoneOff)
        {
            var t = what + " →";
            if (h != 0) t += $" 飽食 {h:+0;-0}";
            if (s != 0) t += $" 精神 {s:+0;-0}";
            if (v != 0) t += $" 違規 +{v}";
            if (phoneOff) t += " 手機關機了";
            else if (battery != 0) t += $" 電量 {battery:+0;-0}";
            if (h == 0 && s == 0 && v == 0 && battery == 0 && !phoneOff) t += " 沒事";
            return t;
        }
    }
}
