using System;
using System.Collections.Generic;

namespace CatchUp
{
    public sealed class GameSessionData
    {
        public const int BagCapacity = 12;

        private readonly List<ItemDefinition> bag = new List<ItemDefinition>();
        private readonly List<string> used = new List<string>();
        private readonly List<string> unused = new List<string>();
        private int satiety = 50;
        private int spirit = 60;
        private int violations;
        private int phoneBattery = 3;
        private float remainingSeconds = ScavengingRules.DurationSeconds;

        public Weather Weather { get; }
        public string GuaranteedEventId { get; }
        public int Satiety { get => satiety; set => satiety = Math.Clamp(value, 0, 100); }
        public int Spirit { get => spirit; set => spirit = Math.Clamp(value, 0, 100); }
        public int Violations { get => violations; set => violations = Math.Clamp(value, 0, 3); }
        public int PhoneBattery { get => phoneBattery; set => phoneBattery = Math.Clamp(value, 0, 3); }
        public bool PhoneDisabled { get; set; }
        public bool HomeworkDoneAtNap { get; set; }
        public bool FreeBorrowOrPeek { get; set; }
        public bool StartedEmptyBag { get; private set; }
        public bool PendingToiletUrgency { get; set; }
        public IReadOnlyList<string> UsedItemIds { get; }
        public IReadOnlyList<string> UnusedItemIds { get; }
        public IReadOnlyList<ItemDefinition> Bag { get; }
        public int UsedSlots { get; private set; }
        public bool HasDeparted { get; private set; }
        public float RemainingSeconds
        {
            get => remainingSeconds;
            set
            {
                if (!HasDeparted)
                    remainingSeconds = float.IsNaN(value) ? 0f : Math.Clamp(value, 0f, ScavengingRules.DurationSeconds);
            }
        }

        public GameSessionData(Weather weather, string guaranteedEventId)
        {
            Weather = weather;
            GuaranteedEventId = guaranteedEventId;
            Bag = bag.AsReadOnly();
            UsedItemIds = used.AsReadOnly();
            UnusedItemIds = unused.AsReadOnly();
        }

        public bool CanAddItem(ItemDefinition item)
        {
            return !HasDeparted && item != null && !string.IsNullOrWhiteSpace(item.Id) &&
                item.Slots > 0 && item.Slots <= BagCapacity - UsedSlots &&
                bag.FindIndex(existing => existing.Id == item.Id) < 0;
        }

        public bool TryAddItem(ItemDefinition item)
        {
            if (!CanAddItem(item))
                return false;

            bag.Add(item);
            UsedSlots += item.Slots;
            return true;
        }

        public bool TryRemoveItem(string itemId, out ItemDefinition item)
        {
            item = null;
            if (HasDeparted)
                return false;

            int index = bag.FindIndex(entry => entry.Id == itemId);
            if (index < 0)
                return false;

            item = bag[index];
            bag.RemoveAt(index);
            UsedSlots -= item.Slots;
            return true;
        }

        public static int CalculateDepartureBonus(float seconds)
        {
            if (float.IsNaN(seconds))
                return 0;

            return (int)Math.Floor(Math.Clamp(seconds, 0f, ScavengingRules.DurationSeconds) / 10f) * 2;
        }

        public bool TryDepart(bool early)
        {
            if (HasDeparted)
                return false;

            if (!early)
                RemainingSeconds = 0f;

            Spirit += CalculateDepartureBonus(RemainingSeconds);
            StartedEmptyBag = bag.Count == 0;
            foreach (ItemDefinition item in bag)
                unused.Add(item.Id);

            HasDeparted = true;
            return true;
        }

        public bool MarkItemUsed(string itemId)
        {
            if (!HasDeparted || !unused.Remove(itemId))
                return false;

            used.Add(itemId);
            return true;
        }

        public string GetFailureEndingId()
        {
            if (Violations >= 3) return "END_VIOLATION";
            if (Satiety == 0) return "END_HUNGER";
            if (Spirit == 0) return "END_SANITY";
            return null;
        }

        public string GetEndingId(bool cleared)
        {
            string failure = GetFailureEndingId();
            if (failure != null || !cleared || !HasDeparted) return failure;
            if (StartedEmptyBag) return "END_HIDDEN_EMPTY";
            if (Spirit < 10) return "END_HIDDEN_CLUTCH";
            if (Violations == 0 && Satiety >= 50 && Spirit >= 50) return "END_S";
            if (Violations <= 1 && Satiety >= 30 && Spirit >= 30) return "END_A";
            return "END_B";
        }
    }
}
