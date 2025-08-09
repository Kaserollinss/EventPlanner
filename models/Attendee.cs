using System;
using System.Text.Json.Serialization;
using Spectre.Console;

namespace EventPlanner.Models
{
    [JsonDerivedType(typeof(StandardAttendee), typeDiscriminator: "standard")]
    [JsonDerivedType(typeof(VIP), typeDiscriminator: "vip")]
    [JsonDerivedType(typeof(Speaker), typeDiscriminator: "speaker")]
    public abstract class Attendee
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        public virtual string GetDetails() => $"[bold]{Markup.Escape(Name)}[/] ({Markup.Escape(Email)})";
    }

    public class StandardAttendee : Attendee
    {
        public override string GetDetails() => base.GetDetails() + " [grey]Standard[/]";
    }

    public class VIP : Attendee
    {
        public string Perks { get; set; } = "Front-row seating";
        public override string GetDetails() => base.GetDetails() + $" [gold1]VIP[/] ({Markup.Escape(Perks)})";
    }

    public class Speaker : Attendee
    {
        public string Topic { get; set; } = string.Empty;
        public override string GetDetails() => base.GetDetails() + $" [blue]Speaker[/] - {Markup.Escape(Topic)}";
    }
}
