using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using EventPlanner.Models;
using Spectre.Console;

namespace EventPlanner.Services
{
    public static class UiService
    {
        public static void ClearScreen() => AnsiConsole.Clear();

        public static void ShowHeader(string headerText)
        {
            AnsiConsole.Write(new Rule($"[bold cyan]{headerText}[/]").LeftJustified());
        }

        public static void ShowMessage(string message, bool isError = false)
        {
            var color = isError ? "red" : "green";
            AnsiConsole.MarkupLine($"[{color}]{message}[/]");
        }

        public static string GetRequiredString(string prompt)
        {
            return AnsiConsole.Prompt(
                new TextPrompt<string>(prompt)
                    .PromptStyle("yellow")
                    .ValidationErrorMessage("[red]This field cannot be empty.[/]")
                    .Validate(input => !string.IsNullOrWhiteSpace(input)));
        }

        public static int GetInt(string prompt, int min, int max)
        {
            return AnsiConsole.Prompt(
                new TextPrompt<int>(prompt)
                    .PromptStyle("yellow")
                    .ValidationErrorMessage($"[red]Please enter a number between {min} and {max}.[/]")
                    .Validate(val => val >= min && val <= max));
        }
        
        public static DateTime GetDate(string prompt)
        {
            return AnsiConsole.Prompt(
                new TextPrompt<DateTime>(prompt)
                    .PromptStyle("yellow")
                    .ValidationErrorMessage("[red]Please enter a valid date (e.g., YYYY-MM-DD).[/]"));
        }

        public static TimeSpan GetTime(string prompt)
        {
             return AnsiConsole.Prompt(
                new TextPrompt<TimeSpan>(prompt)
                    .PromptStyle("yellow")
                    .ValidationErrorMessage("[red]Please enter a valid time (e.g., 14:30 or 2:30 PM).[/]"));
        }

        public static bool GetConfirmation(string prompt)
        {
            return AnsiConsole.Confirm(prompt);
        }

        public static string GetMenuSelection(string title, List<string> choices)
        {
            var prompt = new SelectionPrompt<string>()
                .Title(title)
                .PageSize(10)
                .AddChoices(choices);
            return AnsiConsole.Prompt(prompt);
        }

        // --- UPDATED: This method now adds a "Go Back" option to the list ---
        public static T? GetSelectionPrompt<T>(string title, List<T> choices, Func<T, string> displaySelector) where T : class
        {
            if (!choices.Any())
            {
                ShowMessage("No items to select.", true);
                Thread.Sleep(1500);
                return null;
            }

            const string goBack = "[red]Go Back[/]";
            
            // Get the display strings for each choice
            var displayChoices = choices.Select(displaySelector).ToList();
            // Add our "Go Back" option
            displayChoices.Add(goBack);

            var prompt = new SelectionPrompt<string>()
                .Title(title)
                .PageSize(10)
                .AddChoices(displayChoices);

            var selection = AnsiConsole.Prompt(prompt);

            // If the user selected "Go Back", return null
            if (selection == goBack)
            {
                return null;
            }

            // Otherwise, find the original object that matches the selected string
            int selectedIndex = displayChoices.IndexOf(selection);
            // This check prevents an out-of-bounds error if something goes wrong
            if (selectedIndex >= 0 && selectedIndex < choices.Count)
            {
                return choices[selectedIndex];
            }

            return null; // Should not happen in normal operation
        }

        public static void DisplayEventsTable(List<Event> events)
        {
            var table = new Table().Expand();
            table.Title = new TableTitle("Current Events");
            table.AddColumn("Name");
            table.AddColumn("Date");
            table.AddColumn("Type");
            table.AddColumn("Venue");
            table.AddColumn("Capacity");

            if (!events.Any())
            {
                table.AddRow(new Markup("[grey]No events found.[/]"));
            }
            else
            {
                foreach (var ev in events)
                {
                    string type = ev is Party ? "[magenta]Party[/]" : "[blue]Meeting[/]";
                    string capacity = ev.IsFull() ? $"[red]{ev.Attendees.Count}/{ev.MaxCapacity}[/]" : $"[green]{ev.Attendees.Count}/{ev.MaxCapacity}[/]";
                    table.AddRow($"[yellow]{ev.EventName}[/]", ev.EventDate.ToShortDateString(), type, ev.Venue, capacity);
                }
            }
            AnsiConsole.Write(table);
        }

        public static void DisplayResourcesTable(List<Resource> resources)
        {
            var table = new Table().Expand();
            table.Title = new TableTitle("Available Resources");
            table.AddColumn("Name");
            table.AddColumn("Type");
            table.AddColumn("Details");

            if (!resources.Any())
            {
                table.AddRow(new Markup("[grey]No resources found.[/]"));
            }
            else
            {
                foreach (var res in resources)
                {
                    if (res is Room room)
                    {
                        table.AddRow($"[yellow]{room.Name}[/]", "[blue]Room[/]", $"Capacity: {room.Capacity}");
                    }
                    else if (res is Projector projector)
                    {
                        table.AddRow($"[yellow]{projector.Name}[/]", "[magenta]Projector[/]", $"Resolution: {projector.Resolution}");
                    }
                }
            }
            AnsiConsole.Write(table);
        }

        public static void DisplayEventDetails(Event ev, List<Resource> allResources)
        {
            ClearScreen();
            var header = new Rule($"[bold yellow]{Markup.Escape(ev.EventName)}[/]").LeftJustified();
            AnsiConsole.Write(header);

            var mainTable = new Table().NoBorder().Expand();
            mainTable.AddColumn("");
            mainTable.AddColumn("");

            mainTable.AddRow($"[bold]Date:[/] {ev.EventDate:yyyy-MM-dd}", $"[bold]Venue:[/] {Markup.Escape(ev.Venue)}");
            mainTable.AddRow($"[bold]Type:[/] { (ev is Party ? "Party" : "Meeting") }", $"[bold]Capacity:[/] {ev.Attendees.Count}/{ev.MaxCapacity}");
            AnsiConsole.Write(mainTable);
            
            var scheduleTable = new Table().Border(TableBorder.Rounded);
            scheduleTable.Title = new TableTitle("Schedule");
            scheduleTable.AddColumn("Time");
            scheduleTable.AddColumn("Details");
            if (ev.Schedule.Any())
            {
                foreach (var item in ev.Schedule.OrderBy(s => s.StartTime))
                {
                    scheduleTable.AddRow(
                        new Markup($"[dim]{item.StartTime:hh\\:mm} - {item.EndTime:hh\\:mm}[/]"),
                        new Markup(Markup.Escape(item.GetDetails().Split(':').LastOrDefault()?.Trim() ?? "")));
                }
            }
            else
            {
                scheduleTable.AddRow(new Markup("[grey]None[/]"), new Markup(""));
            }

            var resourceTable = new Table().Border(TableBorder.Rounded);
            resourceTable.Title = new TableTitle("Required Resources");
            resourceTable.AddColumn("Resource");
            if (ev.RequiredResourceIds.Any())
            {
                foreach (var resId in ev.RequiredResourceIds)
                {
                    var resource = allResources.FirstOrDefault(r => r.Id == resId);
                    resourceTable.AddRow(resource?.GetDetails() ?? "[red]Unknown Resource[/]");
                }
            }
            else
            {
                resourceTable.AddRow("[grey]None[/]");
            }

            var attendeeTable = new Table().Border(TableBorder.Rounded);
            attendeeTable.Title = new TableTitle("Attendees");
            attendeeTable.AddColumn("Attendee Details");
            if (ev.Attendees.Any())
            {
                foreach (var attendee in ev.Attendees)
                {
                    attendeeTable.AddRow(attendee.GetDetails());
                }
            }
            else
            {
                attendeeTable.AddRow("[grey]None[/]");
            }

            var layout = new Columns(scheduleTable, resourceTable, attendeeTable);
            AnsiConsole.Write(layout);
        }
    }
}
