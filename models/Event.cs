using System.Text.Json.Serialization;
using EventPlanner.Services;

namespace EventPlanner.Models
{
    [JsonDerivedType(typeof(Party), typeDiscriminator: "party")]
    [JsonDerivedType(typeof(Meeting), typeDiscriminator: "meeting")]
    public abstract class Event
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string EventName { get; set; } = string.Empty;
        public DateTime EventDate { get; set; }
        public string Venue { get; set; } = string.Empty;
        public int MaxCapacity { get; set; } = 100;

        public List<Attendee> Attendees { get; set; } = new List<Attendee>();
        public List<ScheduleItem> Schedule { get; set; } = new List<ScheduleItem>();
        public List<Guid> RequiredResourceIds { get; set; } = new List<Guid>();

        public bool IsFull() => Attendees.Count >= MaxCapacity;

        public void AddAttendee(Attendee attendee)
        {
            if (!IsFull())
            {
                Attendees.Add(attendee);
            }
            else
            {
                UiService.ShowMessage("Event is at full capacity.", isError: true);
            }
        }

        public virtual string GetEventHeader() => $"Event: {EventName} on {EventDate.ToShortDateString()} at {Venue}";
        
        // NEW: Helper method to get the event's absolute start time.
        public DateTime? GetStartDateTime()
        {
            if (!Schedule.Any()) return null;
            var minTime = Schedule.Min(s => s.StartTime);
            return EventDate.Date + minTime;
        }

        // NEW: Helper method to get the event's absolute end time.
        public DateTime? GetEndDateTime()
        {
            if (!Schedule.Any()) return null;
            var maxTime = Schedule.Max(s => s.EndTime);
            return EventDate.Date + maxTime;
        }
    }

    public class Party : Event
    {
        public string DressCode { get; set; } = "Casual";
        public override string GetEventHeader() => $"{base.GetEventHeader()} | Type: Party (Dress Code: {DressCode})";
    }

    public class Meeting : Event
    {
        public string MeetingUrl { get; set; } = string.Empty;
        public override string GetEventHeader() => $"{base.GetEventHeader()} | Type: Meeting (URL: {MeetingUrl})";
    }
}