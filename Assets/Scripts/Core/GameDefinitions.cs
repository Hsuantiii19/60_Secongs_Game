using System;
using System.Collections.Generic;

namespace CatchUp
{
    public enum GameState { MainMenu, DailyBriefing, Scavenging, Transit, Classroom, Ending }
    public enum Weather { Sunny, Rain, ColdWave }
    public enum SpawnKind { Open, Container }

    public static class ScavengingRules
    {
        public const int PixelsPerUnit = 100;
        public const float HouseWidth = 38.4f;
        public const float HouseHeight = 24.8f;
        public const float MoveSpeed = 3.3f;
        public const float InteractionDistance = 1.2f;
        public const float ContainerOpenSeconds = 1.5f;
        public const float DurationSeconds = 60f;
        public const string PlayerStartPointId = "bedside_start";
        public const string ExitPointId = "front_door";
    }

    public sealed record GuaranteedEvent(string EventId, string Message)
    {
        public static IReadOnlyList<GuaranteedEvent> All { get; } = Array.AsReadOnly(new[]
        {
            new GuaranteedEvent("E04", "聽說今天會抽查課本"),
            new GuaranteedEvent("E05", "老師昨天說要小考…"),
            new GuaranteedEvent("E09", "今天好像要抽組上台"),
            new GuaranteedEvent("E18", "作業是今天交對吧？")
        });
    }

    public sealed record SpawnPoint(string Id, string Name, SpawnKind Kind);
    public sealed record ItemDefinition(string Id, string Name, int Slots, int Uses, string Description,
        string PrimarySpawnId, string BackupSpawnId);
    public sealed record EventOption(string Label, IReadOnlyList<string> RequiredItemIds, string Result);
    public sealed record EventDefinition(string Id, string Category, string Title, string Text,
        IReadOnlyList<EventOption> Options);
    public sealed record EndingDefinition(string Id, string Name, string Type, int Priority, string Condition,
        string Illustration, string Dialogue);
}
