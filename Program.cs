using EventPlanner.Models;
using EventPlanner.Services;
using Spectre.Console;

namespace EventPlanner
{
    public class Program
    {
        static List<Event> allEvents = new List<Event>();
        static List<Resource> allResources = new List<Resource>();
        private static bool hasChanges = false;

        public static async Task Main(string[] args)
        {
            Console.Title = "Event Planner Pro";
            allEvents = DataManager.LoadEvents();
            allResources = DataManager.LoadResources();
            
            bool running = true;
            while (running)
            {
                UiService.ClearScreen();
                UiService.ShowHeader("Main Menu");
                var choice = UiService.GetMenuSelection("What would you like to do?", new List<string>
                {
                    "Create New Event",
                    "View & Manage Events",
                    "Manage Resources",
                    "Exit (without saving)",
                    "Save and Exit"
                });

                switch (choice)
                {
                    case "Create New Event": CreateNewEvent(); break;
                    case "View & Manage Events": ShowEventManagementMenu(); break;
                    case "Manage Resources": ShowResourceManagerMenu(); break;
                    case "Exit (without saving)":
                        if (hasChanges && UiService.GetConfirmation("You have unsaved changes. Are you sure you want to exit?"))
                        {
                            running = false;
                        }
                        else if (!hasChanges)
                        {
                            running = false;
                        }
                        break;
                    case "Save and Exit":
                        hasChanges = true;
                        running = false;
                        break;
                }
            }

            if (hasChanges)
            {
                await AnsiConsole.Status()
                    .Spinner(Spinner.Known.Dots)
                    .StartAsync("Saving data...", async ctx => 
                    {
                        await DataManager.SaveAllAsync(allEvents, allResources);
                    });
                UiService.ShowMessage("Data saved successfully!");
            }
            
            AnsiConsole.MarkupLine("[green]Goodbye![/]");
        }
        
        private static void CreateNewEvent()
        {
            hasChanges = true; 
            UiService.ClearScreen();
            UiService.ShowHeader("Create New Event");
            var typeChoice = UiService.GetMenuSelection("What type of event is it?", new List<string> { "Party", "Meeting" });

            Event newEvent;
            if (typeChoice == "Party")
            {
                var party = new Party();
                party.DressCode = UiService.GetRequiredString("Dress Code: ");
                newEvent = party;
            }
            else
            {
                var meeting = new Meeting();
                meeting.MeetingUrl = UiService.GetRequiredString("Meeting URL: ");
                newEvent = meeting;
            }

            newEvent.EventName = UiService.GetRequiredString("Event Name: ");
            newEvent.EventDate = UiService.GetDate("Event Date (YYYY-MM-DD): ");
            newEvent.Venue = UiService.GetRequiredString("Venue: ");
            newEvent.MaxCapacity = UiService.GetInt("Max Capacity: ", 1, 10000);

            allEvents.Add(newEvent);
            UiService.ShowMessage($"Event '[yellow]{newEvent.EventName}[/]' created successfully!");
            Thread.Sleep(1500);
        }

        private static void DeleteEvent(Event eventToDelete)
        {
            if (UiService.GetConfirmation($"Are you sure you want to PERMANENTLY DELETE '[yellow]{eventToDelete.EventName}[/]'?"))
            {
                hasChanges = true;
                allEvents.Remove(eventToDelete);
                UiService.ShowMessage("Event deleted successfully.", isError: true);
            }
            else
            {
                UiService.ShowMessage("Deletion cancelled.");
            }
            Thread.Sleep(1500);
        }

        private static void EditEvent(Event eventToEdit)
        {
            hasChanges = true;
            UiService.ClearScreen();
            UiService.ShowHeader($"Editing '[yellow]{eventToEdit.EventName}[/]'");

            eventToEdit.EventName = UiService.GetRequiredString($"Event Name ({eventToEdit.EventName}): ");
            eventToEdit.EventDate = UiService.GetDate($"Event Date ({eventToEdit.EventDate:yyyy-MM-dd}): ");
            eventToEdit.Venue = UiService.GetRequiredString($"Venue ({eventToEdit.Venue}): ");
            eventToEdit.MaxCapacity = UiService.GetInt($"Max Capacity ({eventToEdit.MaxCapacity}): ", 1, 10000);

            if (eventToEdit is Party party)
            {
                party.DressCode = UiService.GetRequiredString($"Dress Code ({party.DressCode}): ");
            }
            else if (eventToEdit is Meeting meeting)
            {
                meeting.MeetingUrl = UiService.GetRequiredString($"Meeting URL ({meeting.MeetingUrl}): ");
            }
            
            UiService.ShowMessage("Event updated successfully!");
            Thread.Sleep(1500);
        }
        
        private static void CreateNewResource()
        {
            hasChanges = true;
            UiService.ClearScreen();
            UiService.ShowHeader("Create New Resource");
            var typeChoice = UiService.GetMenuSelection("Resource Type:", new List<string> { "Room", "Projector" });
            
            Resource newResource;
            if (typeChoice == "Room")
            {
                var room = new Room();
                room.Capacity = UiService.GetInt("Room Capacity: ", 1, 1000);
                newResource = room;
            }
            else
            {
                var projector = new Projector();
                projector.Resolution = UiService.GetRequiredString("Projector Resolution (e.g., 1080p, 4K): ");
                newResource = projector;
            }
            
            newResource.Name = UiService.GetRequiredString("Resource Name: ");
            allResources.Add(newResource);
            UiService.ShowMessage("Resource created successfully!");
            Thread.Sleep(1500);
        }

        private static void DeleteResource(Resource resourceToDelete)
        {
            bool isUsed = allEvents.Any(ev => ev.RequiredResourceIds.Contains(resourceToDelete.Id));
            if (isUsed)
            {
                UiService.ShowMessage("Cannot delete resource: It is currently assigned to one or more events.", isError: true);
                Thread.Sleep(2500);
                return;
            }

            if (UiService.GetConfirmation($"Are you sure you want to delete '[yellow]{resourceToDelete.Name}[/]'?"))
            {
                hasChanges = true;
                allResources.Remove(resourceToDelete);
                UiService.ShowMessage("Resource deleted.");
            }
            else
            {
                UiService.ShowMessage("Deletion cancelled.");
            }
            Thread.Sleep(1500);
        }
        
        private static bool IsResourceAvailable(Guid resourceId, Event currentEvent)
        {
            var currentStart = currentEvent.GetStartDateTime();
            var currentEnd = currentEvent.GetEndDateTime();

            if (currentStart == null || currentEnd == null) return true;

            var conflictingEvents = allEvents.Where(ev => 
                ev.Id != currentEvent.Id && 
                ev.RequiredResourceIds.Contains(resourceId)
            );

            foreach (var otherEvent in conflictingEvents)
            {
                var otherStart = otherEvent.GetStartDateTime();
                var otherEnd = otherEvent.GetEndDateTime();

                if (otherStart == null || otherEnd == null) continue;

                if (currentStart < otherEnd && currentEnd > otherStart)
                {
                    return false;
                }
            }

            return true;
        }
        
        private static void ShowResourceManagerMenu()
        {
            bool inMenu = true;
            while (inMenu)
            {
                UiService.ClearScreen();
                UiService.ShowHeader("Resource Management");
                UiService.DisplayResourcesTable(allResources);

                var choice = UiService.GetMenuSelection("Select an option:", new List<string>
                {
                    "Create New Resource",
                    "Delete Resource",
                    "Back to Main Menu"
                });
                
                switch(choice)
                {
                    case "Create New Resource": CreateNewResource(); break;
                    case "Delete Resource":
                        if (!allResources.Any())
                        {
                            UiService.ShowMessage("No resources to delete.", isError: true);
                            Thread.Sleep(1500);
                            break;
                        }
                        var resourceToDelete = UiService.GetSelectionPrompt("Select a resource to delete", allResources, r => r.GetDetails());
                        if (resourceToDelete != null) DeleteResource(resourceToDelete);
                        break;
                    case "Back to Main Menu": inMenu = false; break;
                }
            }
        }

        private static void ShowEventManagementMenu()
        {
            bool inMenu = true;
            while(inMenu)
            {
                UiService.ClearScreen();
                UiService.ShowHeader("View & Manage Events");

                var filteredEvents = GetFilteredEvents();
                UiService.DisplayEventsTable(filteredEvents);
                
                var prompt = new SelectionPrompt<string>()
                    .Title("\nSelect an event to manage it, or choose an option:")
                    .PageSize(15);
                
                foreach (var ev in filteredEvents)
                {
                    prompt.AddChoice($"[yellow]{ev.EventName}[/]");
                }

                prompt.AddChoices(new[] { "[green]Filter Events[/]", "[green]Clear Filter[/]", "[red]Back to Main Menu[/]" });

                var choice = AnsiConsole.Prompt(prompt);
                var selectedEvent = filteredEvents.FirstOrDefault(ev => $"[yellow]{ev.EventName}[/]" == choice);

                if (selectedEvent != null)
                {
                    ShowSingleEventMenu(selectedEvent);
                }
                else if (choice == "[green]Filter Events[/]")
                {
                    SetFilter();
                }
                else if (choice == "[green]Clear Filter[/]")
                {
                    _currentFilter = null;
                }
                else if (choice == "[red]Back to Main Menu[/]")
                {
                    inMenu = false;
                }
            }
        }
        
        private static void ShowSingleEventMenu(Event ev)
        {
            bool inMenu = true;
            while(inMenu)
            {
                UiService.DisplayEventDetails(ev, allResources);
                var choice = UiService.GetMenuSelection($"What would you like to do with '[yellow]{ev.EventName}[/]'?", new List<string>
                {
                    "Edit Event Details",
                    "Manage Attendees",
                    "Manage Schedule",
                    "Manage Required Resources",
                    "DELETE THIS EVENT",
                    "Back to Event List"
                });
                
                switch(choice)
                {
                    case "Edit Event Details": EditEvent(ev); break;
                    case "Manage Attendees": ManageAttendeesMenu(ev); break;
                    case "Manage Schedule": ManageScheduleMenu(ev); break;
                    case "Manage Required Resources": ManageEventResourcesMenu(ev); break;
                    case "DELETE THIS EVENT": 
                        DeleteEvent(ev); 
                        inMenu = false;
                        break;
                    case "Back to Event List": inMenu = false; break;
                }
            }
        }

        private static void ManageEventResourcesMenu(Event ev)
        {
            UiService.ClearScreen();
            UiService.ShowHeader($"Managing Resources for '[yellow]{ev.EventName}[/]'");
            var choice = UiService.GetMenuSelection("Select an option:", new List<string>
            {
                "Add Resource to Event",
                "Remove Resource from Event",
                "Back"
            });

            if (choice == "Back") return;

            if (choice == "Add Resource to Event")
            {
                hasChanges = true;
                if (!allResources.Any())
                {
                    UiService.ShowMessage("No resources exist in the system to add.", isError: true);
                    Thread.Sleep(2000);
                    return;
                }
                
                var resourceToAdd = UiService.GetSelectionPrompt("Select a resource to add", allResources, r => r.GetDetails());
                if (resourceToAdd == null) return;

                if (ev.RequiredResourceIds.Contains(resourceToAdd.Id))
                {
                    UiService.ShowMessage("This resource is already assigned to this event.", isError: true);
                }
                else if (!IsResourceAvailable(resourceToAdd.Id, ev))
                {
                    UiService.ShowMessage($"[red]CONFLICT:[/] '[yellow]{resourceToAdd.Name}[/]' is already booked during this event's time frame.", isError: true);
                }
                else
                {
                    ev.RequiredResourceIds.Add(resourceToAdd.Id);
                    UiService.ShowMessage("Resource added successfully.");
                }
                Thread.Sleep(2500);
            }
            else if (choice == "Remove Resource from Event")
            {
                if (!ev.RequiredResourceIds.Any())
                {
                    UiService.ShowMessage("This event has no resources to remove.", isError: true);
                    Thread.Sleep(2000);
                    return;
                }

                var assignedResources = allResources.Where(r => ev.RequiredResourceIds.Contains(r.Id)).ToList();
                var resourceToRemove = UiService.GetSelectionPrompt("Select a resource to remove", assignedResources, r => r.GetDetails());
                if (resourceToRemove == null) return;
                
                hasChanges = true;
                ev.RequiredResourceIds.Remove(resourceToRemove.Id);
                UiService.ShowMessage("Resource removed.");
                Thread.Sleep(1500);
            }
        }

        private static void ManageAttendeesMenu(Event ev)
        {
            UiService.ClearScreen();
            UiService.ShowHeader($"Managing Attendees for '[yellow]{ev.EventName}[/]'");
            var choice = UiService.GetMenuSelection("Select an option:", new List<string>
            {
                "Add New Attendee",
                "Remove Attendee",
                "Back"
            });

            if (choice == "Back") return;

            if(choice == "Add New Attendee")
            {
                if (ev.IsFull())
                {
                    UiService.ShowMessage("Cannot add attendee: Event is at full capacity.", isError: true);
                    Thread.Sleep(2000);
                    return;
                }

                hasChanges = true;
                var type = UiService.GetMenuSelection("Attendee Type:", new List<string> { "Standard", "VIP", "Speaker" });
                Attendee newAttendee;
                if (type == "VIP") newAttendee = new VIP { Perks = UiService.GetRequiredString("VIP Perks: ") };
                else if (type == "Speaker") newAttendee = new Speaker { Topic = UiService.GetRequiredString("Speaker's Topic: ") };
                else newAttendee = new StandardAttendee();
                
                newAttendee.Name = UiService.GetRequiredString("Name: ");
                newAttendee.Email = UiService.GetRequiredString("Email: ");
                ev.AddAttendee(newAttendee);
                UiService.ShowMessage("Attendee added.");
                Thread.Sleep(1000);
            }
            else if (choice == "Remove Attendee")
            {
                if (!ev.Attendees.Any()) {
                    UiService.ShowMessage("No attendees to remove.", isError: true);
                    Thread.Sleep(1000);
                    return;
                }
                var attendeeToRemove = UiService.GetSelectionPrompt("Select attendee to remove", ev.Attendees, a => a.GetDetails());
                if (attendeeToRemove == null) return;
                
                hasChanges = true;
                ev.Attendees.Remove(attendeeToRemove);
                UiService.ShowMessage("Attendee removed.");
                Thread.Sleep(1000);
            }
        }
        
        private static void ManageScheduleMenu(Event ev)
        {
            UiService.ClearScreen();
            UiService.ShowHeader($"Managing Schedule for '[yellow]{ev.EventName}[/]'");
            var choice = UiService.GetMenuSelection("Select an option:", new List<string>
            {
                "Add Schedule Item",
                "Remove Schedule Item",
                "Back"
            });

            if (choice == "Back") return;

            if (choice == "Add Schedule Item")
            {
                hasChanges = true;
                var type = UiService.GetMenuSelection("Item Type:", new List<string> { "Talk", "Coffee Break" });
                
                ScheduleItem newItem;
                if (type == "Talk")
                {
                    var talk = new Talk();
                    talk.Title = UiService.GetRequiredString("Talk Title: ");
                    talk.SpeakerName = UiService.GetRequiredString("Speaker Name: ");
                    newItem = talk;
                }
                else
                {
                    newItem = new CoffeeBreak();
                }

                newItem.StartTime = UiService.GetTime("Start Time (e.g., 14:30): ");
                newItem.EndTime = UiService.GetTime("End Time (e.g., 15:00): ");

                ev.Schedule.Add(newItem);
                UiService.ShowMessage("Schedule item added.");
                Thread.Sleep(1500);
            }
            else if (choice == "Remove Schedule Item")
            {
                if (!ev.Schedule.Any())
                {
                    UiService.ShowMessage("No schedule items to remove.", isError: true);
                    Thread.Sleep(1500);
                    return;
                }

                var itemToRemove = UiService.GetSelectionPrompt("Select item to remove", ev.Schedule, i => i.GetDetails());
                if (itemToRemove == null) return;
                
                hasChanges = true;
                ev.Schedule.Remove(itemToRemove);
                UiService.ShowMessage("Schedule item removed.");
                Thread.Sleep(1500);
            }
        }
        
        private static Func<Event, bool>? _currentFilter = null;

        private static List<Event> GetFilteredEvents()
        {
            if (_currentFilter == null)
            {
                return allEvents;
            }
            return allEvents.Where(_currentFilter).ToList();
        }

        private static void SetFilter()
        {
            UiService.ClearScreen();
            UiService.ShowHeader("Set Filter");
            var choice = UiService.GetMenuSelection("Filter by:", new List<string> { "Name", "Date", "Type" });

            switch(choice)
            {
                case "Name":
                    string name = UiService.GetRequiredString("Enter name to search for: ");
                    _currentFilter = ev => ev.EventName.ToLower().Contains(name.ToLower());
                    break;
                case "Date":
                    DateTime date = UiService.GetDate("Enter date to find events on (YYYY-MM-DD): ");
                    _currentFilter = ev => ev.EventDate.Date == date.Date;
                    break;
                case "Type":
                    var type = UiService.GetMenuSelection("Enter type:", new List<string> { "Party", "Meeting" });
                    if (type == "Party") _currentFilter = ev => ev is Party;
                    else _currentFilter = ev => ev is Meeting;
                    break;
            }
        }
    }
}
