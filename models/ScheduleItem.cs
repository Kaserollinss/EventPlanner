using System.Text.Json.Serialization;

namespace EventPlanner.Models
{
    [JsonDerivedType(typeof(Talk), typeDiscriminator: "talk")]
    [JsonDerivedType(typeof(CoffeeBreak), typeDiscriminator: "break")]
    public abstract class ScheduleItem
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }

        public virtual string GetDetails() => $"{StartTime:hh\\:mm} - {EndTime:hh\\:mm}";
    }

    public class Talk : ScheduleItem
    {
        public string Title { get; set; } = string.Empty;
        public string SpeakerName { get; set; } = string.Empty;

        public override string GetDetails() => $"{base.GetDetails()}: '{Title}' by {SpeakerName}";
    }

    public class CoffeeBreak : ScheduleItem
    {
        public override string GetDetails() => $"{base.GetDetails()}: Coffee Break";
    }
}
