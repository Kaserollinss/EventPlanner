using System.Text.Json;
using System.Text.Json.Serialization;
using EventPlanner.Models;
using Spectre.Console;

namespace EventPlanner.Services
{
    public static class DataManager
    {
        private static readonly string ProjectRoot = GetProjectRootDirectory() ?? AppContext.BaseDirectory;        
        private static readonly string DataDirectory = Path.Combine(ProjectRoot, "Data");        
        private static readonly string EventsFilePath = Path.Combine(DataDirectory, "events.json");
        private static readonly string ResourcesFilePath = Path.Combine(DataDirectory, "resources.json");

        private static readonly JsonSerializerOptions options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            Converters = { new JsonStringEnumConverter() }
        };

        private static string? GetProjectRootDirectory()
        {
            string currentDir = AppContext.BaseDirectory;
            while (currentDir != null)
            {
                if (Directory.EnumerateFiles(currentDir, "*.csproj").Any())
                {
                    return currentDir;
                }
                currentDir = Directory.GetParent(currentDir)?.FullName;
            }
            return null;
        }

        public static async Task SaveAllAsync(List<Event> events, List<Resource> resources)
        {
            Directory.CreateDirectory(DataDirectory);
            await SaveAsync(events, EventsFilePath);
            await SaveAsync(resources, ResourcesFilePath);
        }

        private static async Task SaveAsync<T>(List<T> data, string filePath)
        {
            try
            {
                string jsonString = JsonSerializer.Serialize(data, options);
                await File.WriteAllTextAsync(filePath, jsonString);
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Fatal error saving to {filePath}: {Markup.Escape(ex.Message)}[/]");
            }
        }

        public static List<Event> LoadEvents() => Load<Event>(EventsFilePath);
        public static List<Resource> LoadResources() => Load<Resource>(ResourcesFilePath);

        private static List<T> Load<T>(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return new List<T>();
            }
            try
            {
                string jsonString = File.ReadAllText(filePath);
                var data = JsonSerializer.Deserialize<List<T>>(jsonString, options);
                return data ?? new List<T>();
            }
            catch (JsonException jsonEx)
            {
                AnsiConsole.MarkupLine($"[red]Error parsing {filePath}: The JSON file is likely malformed.[/]");
                AnsiConsole.MarkupLine($"[red]Details: {Markup.Escape(jsonEx.Message)}[/]");
                return new List<T>();
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red] error loading from {filePath}: {Markup.Escape(ex.Message)}[/]");
                return new List<T>();
            }
        }
    }
}
