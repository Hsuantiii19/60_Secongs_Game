using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using CatchUp;
using UnityEditor;
using UnityEngine;

namespace CatchUp.Editor
{
    public static class CatchUpDataImporter
    {
        private const string OutputPath = "Assets/Scripts/Core/CatchUpCatalog.Generated.cs";
        private const int ExpectedTotalSlots = 25;

        // Source IDs are persistent. Keep these keys when editing display names or array order.
        private static readonly Dictionary<int, string> ItemIds = new Dictionary<int, string>
        {
            { 1, "math_textbook" }, { 2, "handout_folder" }, { 3, "pencil_case" },
            { 4, "student_id" }, { 5, "phone" }, { 6, "earphones" },
            { 7, "power_bank" }, { 8, "rice_ball" }, { 9, "cookies" },
            { 10, "water_bottle" }, { 11, "energy_drink" }, { 12, "lunchbox" },
            { 13, "tissues" }, { 14, "umbrella" }, { 15, "school_jacket" },
            { 16, "mask" }, { 17, "contact_book" }, { 18, "coin_purse" },
            { 19, "report_poster" }
        };

        private static readonly Dictionary<string, string> Aliases = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "課本", "math_textbook" },
            { "講義", "handout_folder" },
            { "咖啡", "energy_drink" },
            { "外套", "school_jacket" },
            { "聯絡簿", "contact_book" },
            { "報告海報", "report_poster" }
        };

        // Named locations from the floor plan. Container entries are the interaction targets themselves.
        private static readonly SpawnPoint[] SpawnPoints =
        {
            new SpawnPoint(ScavengingRules.PlayerStartPointId, "床邊起點", SpawnKind.Open),
            new SpawnPoint(ScavengingRules.ExitPointId, "玄關大門", SpawnKind.Open),
            new SpawnPoint("bedroom_desk", "我的書桌", SpawnKind.Open),
            new SpawnPoint("living_coffee_table", "客廳茶几", SpawnKind.Open),
            new SpawnPoint("study_computer_desk", "書房電腦桌", SpawnKind.Open),
            new SpawnPoint("study_sofa_bed", "沙發床", SpawnKind.Open),
            new SpawnPoint("bedroom_drawer", "我的抽屜", SpawnKind.Container),
            new SpawnPoint("dining_table", "餐桌", SpawnKind.Open),
            new SpawnPoint("bedside_cabinet", "我的床頭櫃", SpawnKind.Open),
            new SpawnPoint("rear_balcony_laundry_basket", "後陽台洗衣籃", SpawnKind.Container),
            new SpawnPoint("bedroom_bed", "我的床上", SpawnKind.Open),
            new SpawnPoint("living_sofa", "客廳沙發", SpawnKind.Open),
            new SpawnPoint("study_drawer", "書房抽屜", SpawnKind.Container),
            new SpawnPoint("living_tv_cabinet", "電視櫃", SpawnKind.Open),
            new SpawnPoint("kitchen_fridge", "冰箱", SpawnKind.Container),
            new SpawnPoint("dining_snack_cabinet", "零食櫃", SpawnKind.Container),
            new SpawnPoint("kitchen_sink", "廚房水槽旁", SpawnKind.Open),
            new SpawnPoint("bathroom_shelf", "浴室置物架", SpawnKind.Open),
            new SpawnPoint("parents_vanity", "爸媽房梳妝台", SpawnKind.Open),
            new SpawnPoint("entry_umbrella_stand", "玄關傘桶", SpawnKind.Open),
            new SpawnPoint("front_balcony", "前陽台", SpawnKind.Open),
            new SpawnPoint("bedroom_wardrobe", "我的衣櫃", SpawnKind.Container),
            new SpawnPoint("entry_shoe_cabinet", "玄關鞋櫃", SpawnKind.Container),
            new SpawnPoint("study_bookcase_side", "書房書櫃旁", SpawnKind.Open),
            new SpawnPoint("living_behind_sofa", "客廳沙發後", SpawnKind.Open)
        };

        [MenuItem("Tools/CatchUp/Validate and Import Design Data")]
        public static void Import()
        {
            try
            {
                string root = Path.GetDirectoryName(Application.dataPath);
                string source = BuildSource(Path.Combine(root, "DesignDocs"), out string report, out string warning);
                string output = Path.Combine(root, OutputPath);
                if (!File.Exists(output) || File.ReadAllText(output) != source)
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(output));
                    File.WriteAllText(output, source, new UTF8Encoding(false));
                    AssetDatabase.ImportAsset(OutputPath);
                }

                Debug.Log(report);
                if (warning != null)
                    Debug.LogWarning(warning);
            }
            catch (Exception exception)
            {
                Debug.LogError("CatchUp 匯入失敗：" + exception.Message);
            }
        }

        public static string BuildSource(string designFolder, out string report, out string warning)
        {
            ItemRow[] items = Read<ItemsFile>(designFolder, "items.json")?.items;
            EventRow[] events = Read<EventsFile>(designFolder, "events.json")?.events;
            EndingRow[] endings = Read<EndingsFile>(designFolder, "endings.json")?.endings;
            Require(items != null && events != null && endings != null, "JSON 缺少資料陣列。");
            Require(items.All(item => item != null) && events.All(entry => entry != null) &&
                endings.All(ending => ending != null), "資料陣列含有 null。");

            CheckIds(items.Select(item => item.id.ToString(CultureInfo.InvariantCulture)), "道具來源");
            CheckIds(ItemIds.Values, "穩定道具");
            CheckIds(events.Select(entry => entry.id), "事件");
            CheckIds(endings.Select(ending => ending.id), "結局");
            CheckIds(SpawnPoints.Select(point => point.Id), "出生點／容器");
            CheckIds(SpawnPoints.Select(point => point.Name), "出生點／容器名稱");

            var itemNames = new Dictionary<string, string>(StringComparer.Ordinal);
            var pointByName = SpawnPoints.ToDictionary(point => point.Name, StringComparer.Ordinal);
            foreach (ItemRow item in items)
            {
                Require(ItemIds.TryGetValue(item.id, out string stableId), $"道具 {item.id} 缺少穩定英文 ID。");
                Require(item.slots > 0 && item.slots <= GameSessionData.BagCapacity && item.uses >= -1,
                    $"道具 {item.id} 的格數或使用次數無效。");
                Require(!string.IsNullOrWhiteSpace(item.name) && itemNames.TryAdd(item.name, stableId),
                    $"道具名稱空白或重複：{item.name}");
                Require(!string.IsNullOrWhiteSpace(item.primaryLocation) && pointByName.ContainsKey(item.primaryLocation),
                    $"道具 {item.id} 的主要出生點／容器未登錄：{item.primaryLocation}");
                Require(!string.IsNullOrWhiteSpace(item.backupLocation) && pointByName.ContainsKey(item.backupLocation),
                    $"道具 {item.id} 的備用出生點／容器未登錄：{item.backupLocation}");
                Require(item.primaryLocation != item.backupLocation, $"道具 {item.id} 的主要與備用位置相同。");
            }

            Require(items.Length == ItemIds.Count, "道具來源 ID 與穩定 ID 對照表不完整。");
            Require(items.Sum(item => item.slots) == ExpectedTotalSlots, $"道具格數總和應為 {ExpectedTotalSlots}。");

            var activeIds = new HashSet<string>(itemNames.Values, StringComparer.Ordinal);
            foreach (var alias in Aliases)
            {
                Require(activeIds.Contains(alias.Value), $"別名 {alias.Key} 指向不存在的道具 {alias.Value}。");
                if (itemNames.TryGetValue(alias.Key, out string canonicalId))
                    Require(canonicalId == alias.Value, $"別名 {alias.Key} 與正式道具名稱衝突。");
                else
                    itemNames.Add(alias.Key, alias.Value);
            }

            foreach (EventRow entry in events)
            {
                Require(entry.options != null && entry.options.Length > 0, $"{entry.id} 缺少選項。");
                foreach (OptionRow option in entry.options)
                {
                    Require(option != null && option.requiredItems != null, $"{entry.id} 缺少選項資料或道具需求陣列。");
                    foreach (string itemName in option.requiredItems)
                        Require(!string.IsNullOrWhiteSpace(itemName) && itemNames.ContainsKey(itemName),
                            $"{entry.id} 選項「{option.label}」有未登錄的道具名稱：{itemName}");
                }
            }

            foreach (GuaranteedEvent notice in GuaranteedEvent.All)
                Require(events.Any(entry => entry.id == notice.EventId && entry.category == "period_2_7"),
                    $"保證事件 {notice.EventId} 不在第 2–7 節的事件資料中。");

            string[] requiredEndings =
            {
                "END_VIOLATION", "END_HUNGER", "END_SANITY", "END_HIDDEN_EMPTY",
                "END_HIDDEN_CLUTCH", "END_S", "END_A", "END_B"
            };
            foreach (string id in requiredEndings)
                Require(endings.Any(ending => ending.id == id), $"缺少結局 {id}。");

            report = $"CatchUp 驗證通過：{items.Length} 件道具／{ExpectedTotalSlots} 格，{events.Length} 個事件，" +
                $"{endings.Length} 個結局，{SpawnPoints.Length} 個位置（{SpawnPoints.Count(point => point.Kind == SpawnKind.Container)} 個容器）。" +
                "\n道具名稱／簡稱 → itemId\n" +
                string.Join("\n", itemNames.OrderBy(pair => pair.Key, StringComparer.Ordinal)
                    .Select(pair => $"{pair.Key} → {pair.Value}"));
            string drinkName = items.Single(item => ItemIds[item.id] == "energy_drink").name;
            string[] coffeeOptions = events.SelectMany(entry => entry.options
                .Where(option => option.requiredItems.Any(name => itemNames[name] == "energy_drink") &&
                    (option.requiredItems.Contains("咖啡") || (option.label?.Contains("咖啡") ?? false)))
                .Select(option => $"{entry.id}「{option.label}」")).ToArray();
            warning = drinkName != "咖啡" && coffeeOptions.Length > 0
                ? $"名稱未對齊：{string.Join("、", coffeeOptions)} 使用「咖啡」，道具目錄為「{drinkName}」。" +
                    "咖啡 → energy_drink，事件文案與效果文字依原始 JSON 保留。"
                : null;

            return Render(items, events, endings, itemNames, pointByName);
        }

        private static string Render(ItemRow[] items, EventRow[] events, EndingRow[] endings,
            Dictionary<string, string> itemNames, Dictionary<string, SpawnPoint> points)
        {
            var source = new StringBuilder("// Auto-generated by CatchUpDataImporter. Do not edit.\n");
            source.Append("using System;\nusing System.Collections.Generic;\n\nnamespace CatchUp\n{\n    public static class CatchUpCatalog\n    {\n");
            WriteList(source, "SpawnPoint", "SpawnPoints", SpawnPoints.OrderBy(point => point.Id, StringComparer.Ordinal)
                .Select(point => $"new SpawnPoint({Quote(point.Id)}, {Quote(point.Name)}, SpawnKind.{point.Kind})"));
            WriteList(source, "ItemDefinition", "Items", items.OrderBy(item => item.id).Select(item =>
                $"new ItemDefinition({Quote(ItemIds[item.id])}, {Quote(item.name)}, {Number(item.slots)}, {Number(item.uses)}, " +
                $"{Quote(item.description)}, {Quote(points[item.primaryLocation].Id)}, {Quote(points[item.backupLocation].Id)})"));
            WriteList(source, "EventDefinition", "Events", events.OrderBy(entry => entry.id, StringComparer.Ordinal).Select(entry =>
                $"new EventDefinition({Quote(entry.id)}, {Quote(entry.category)}, {Quote(entry.title)}, {Quote(entry.text)},\n" +
                "                Array.AsReadOnly(new EventOption[]\n                {\n" +
                string.Concat(entry.options.Select(option =>
                    $"                    new EventOption({Quote(option.label)}, Array.AsReadOnly(new string[] {{ " +
                    string.Join(", ", option.requiredItems.Select(name => Quote(itemNames[name]))) +
                    $" }}), {Quote(option.result)}),\n")) + "                }))"));
            WriteList(source, "EndingDefinition", "Endings", endings.OrderBy(ending => ending.id, StringComparer.Ordinal)
                .Select(ending => $"new EndingDefinition({Quote(ending.id)}, {Quote(ending.name)}, {Quote(ending.type)}, " +
                    $"{Number(ending.priority)}, {Quote(ending.condition)}, {Quote(ending.illustration)}, {Quote(ending.dialogue)})"));
            return source.Append("    }\n}\n").ToString();
        }

        private static void WriteList(StringBuilder source, string type, string name, IEnumerable<string> entries)
        {
            source.Append($"        public static IReadOnlyList<{type}> {name} {{ get; }} = Array.AsReadOnly(new {type}[]\n        {{\n");
            foreach (string entry in entries)
                source.Append($"            {entry},\n");
            source.Append("        });\n\n");
        }

        private static T Read<T>(string folder, string filename)
        {
            return JsonUtility.FromJson<T>(File.ReadAllText(Path.Combine(folder, filename)));
        }

        private static void CheckIds(IEnumerable<string> ids, string label)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string id in ids)
                Require(!string.IsNullOrWhiteSpace(id) && seen.Add(id), $"{label} ID 空白或重複：{id}");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidDataException(message);
        }

        private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);

        private static string Quote(string value)
        {
            if (value == null)
                return "null";

            var literal = new StringBuilder("\"");
            foreach (char character in value)
            {
                if (character == '"' || character == '\\')
                    literal.Append('\\').Append(character);
                else if (char.IsControl(character) || character == '\u2028' || character == '\u2029')
                    literal.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                else
                    literal.Append(character);
            }
            return literal.Append('"').ToString();
        }

#pragma warning disable CS0649 // JsonUtility populates the source fields.
        [Serializable] private sealed class ItemsFile { public ItemRow[] items; }
        [Serializable] private sealed class EventsFile { public EventRow[] events; }
        [Serializable] private sealed class EndingsFile { public EndingRow[] endings; }

        [Serializable]
        private sealed class ItemRow
        {
            public int id, slots, uses;
            public string name, description, primaryLocation, backupLocation;
        }

        [Serializable]
        private sealed class EventRow
        {
            public string id, category, title, text;
            public OptionRow[] options;
        }

        [Serializable]
        private sealed class OptionRow
        {
            public string label, result;
            public string[] requiredItems;
        }

        [Serializable]
        private sealed class EndingRow
        {
            public int priority;
            public string id, name, type, condition, illustration, dialogue;
        }
#pragma warning restore CS0649
    }
}
