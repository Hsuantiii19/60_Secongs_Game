using System;
using System.Collections.Generic;
using System.Linq;
using Rush.Shared;

namespace Rush.Events
{
    /// <summary>決定第 1～8 節各發生什麼事件。</summary>
    public static class EventDeck
    {
        public static List<string> Draw(EventData[] all, ScavengeResult input, Random rng)
        {
            string weather = input.briefing.weather.ToString();

            List<EventData> Pool(string kind) => all.Where(e => e.kind == kind
                && e.excludeWeather != weather
                && (string.IsNullOrEmpty(e.requiresToDraw) || input.itemIds.Contains(e.requiresToDraw))).ToList();

            var middle = Pool("middle");
            var chosen = middle.Where(e => e.id == input.briefing.hintEventId || e.forceWeather == weather).ToList();
            var rest = middle.Except(chosen).ToList();
            while (chosen.Count < Rules.Periods - 2) chosen.Add(Take(rest, rng));

            var plan = new List<string> { Take(Pool("period1"), rng).id };
            while (chosen.Count > 0) plan.Add(Take(chosen, rng).id);
            plan.Add(Take(Pool("period8"), rng).id);
            return plan;
        }

        static EventData Take(List<EventData> list, Random rng)
        {
            int i = rng.Next(list.Count);
            var e = list[i];
            list.RemoveAt(i);
            return e;
        }
    }
}
