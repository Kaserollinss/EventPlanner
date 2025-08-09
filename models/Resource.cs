using System;
using System.Text.Json.Serialization;
using Spectre.Console;

namespace EventPlanner.Models
{
    [JsonDerivedType(typeof(Room), typeDiscriminator: "room")]
    [JsonDerivedType(typeof(Projector), typeDiscriminator: "projector")]
    public abstract class Resource
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = string.Empty;

        public abstract string GetDetails();
    }

    public class Room : Resource
    {
        public int Capacity { get; set; }
        public override string GetDetails() => $"[blue]Room:[/] [yellow]{Markup.Escape(Name)}[/] (Capacity: {Capacity})";
    }

    public class Projector : Resource
    {
        public string Resolution { get; set; } = "1080p";
        public override string GetDetails() => $"[magenta]Projector:[/] [yellow]{Markup.Escape(Name)}[/] (Resolution: {Resolution})";
    }
}
