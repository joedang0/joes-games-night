using System.Diagnostics;
using System.Globalization;
using System.Text.Json;

namespace TheHaunting;

/// <param name="Fill">Settings that make the TV the only screen, at 1080p.</param>
/// <param name="Restore">Settings that put both screens back as they were.</param>
/// <param name="RestorePanel">The Deck's own screen only, in case the TV has been unplugged.</param>
public record DisplayPlan(string[] Fill, string[] Restore, string[] RestorePanel);

/// <summary>
/// Stops the black bars on a TV plugged into a Steam Deck. The Deck's screen is taller than a TV's, so copying it leaves
/// gaps at the sides. Works through kscreen-doctor, the display tool that comes with the Deck's Desktop Mode.
/// </summary>
public static class TvDisplay
{
    const string Tool = "kscreen-doctor";
    const string FullHd = "1920x1080@60";
    static readonly string[] BuiltInScreens = ["edp", "lvds", "dsi"];

    /// <summary>Null when there's nothing to change, or when it isn't clear which screen is the TV.</summary>
    public static DisplayPlan? Plan(string json)
    {
        using var document = JsonDocument.Parse(json);
        var screens = document.RootElement.GetProperty("outputs").EnumerateArray()
            .Where(screen => screen.GetProperty("connected").GetBoolean()).ToList();
        var panels = screens.Where(IsBuiltIn).ToList();
        var tvs = screens.Where(screen => !IsBuiltIn(screen)).ToList();
        if (panels.Count != 1 || tvs.Count != 1 || !Modes(tvs[0]).Any(mode => ModeName(mode) == FullHd) || IsFilled(panels[0], tvs[0]))
        {
            return null;
        }

        var tv = $"output.{Name(tvs[0])}";
        List<string> fill = [$"{tv}.enable", $"{tv}.mode.{FullHd}", $"{tv}.position.0,0", $"{tv}.scale.1", $"output.{Name(panels[0])}.disable"];
        var source = Number(tvs[0], "replicationSource");
        if (source != 0)
        {
            fill.Add($"{tv}.mirror.none");
        }

        var panelSettings = Settings(panels[0]);
        List<string> restore = [.. panelSettings, .. Settings(tvs[0])];
        if (source != 0 && source == Number(panels[0], "id"))
        {
            restore.Add($"{tv}.mirror.{Name(panels[0])}");
        }
        return new DisplayPlan([.. fill], [.. restore], panelSettings);
    }

    public static void Fill(string dataFolder)
    {
        var before = Read();
        if (before is null || Plan(before) is not { } plan)
        {
            Console.WriteLine("Display: left as it is.");
            return;
        }

        // A file left behind means the Deck was switched off mid-game, so it still holds the settings to go back to.
        var saved = SavedFile(dataFolder);
        if (!File.Exists(saved))
        {
            File.WriteAllLines(saved, [string.Join(' ', plan.Restore), string.Join(' ', plan.RestorePanel)]);
        }

        ApplyWithOrWithoutMirror(plan.Fill);
        for (var attempt = 0; attempt < 10; attempt++)
        {
            Thread.Sleep(500);
            if (Read() is { } now && Plan(now) is null)
            {
                Console.WriteLine("Display: the TV is set to 1080p. The Deck's own screen comes back when the game closes.");
                return;
            }
        }
        Console.WriteLine("Display: the TV couldn't be set to 1080p, so it's back as it was.");
        Restore(dataFolder);
    }

    public static void Restore(string dataFolder)
    {
        var saved = SavedFile(dataFolder);
        if (!File.Exists(saved))
        {
            return;
        }
        var settings = File.ReadAllLines(saved).Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToList();
        if (settings.Any(ApplyWithOrWithoutMirror))
        {
            File.Delete(saved);
        }
    }

    static bool IsFilled(JsonElement panel, JsonElement tv) =>
        !panel.GetProperty("enabled").GetBoolean() && tv.GetProperty("enabled").GetBoolean() && CurrentMode(tv) == FullHd && Scale(tv) == 1;

    static string[] Settings(JsonElement screen)
    {
        var output = $"output.{Name(screen)}";
        if (!screen.GetProperty("enabled").GetBoolean())
        {
            return [$"{output}.disable"];
        }
        var position = screen.GetProperty("pos");
        // The Deck's panel is really a portrait screen turned on its side, and forgets that while it's off.
        var rotation = Number(screen, "rotation") switch { 2 => "left", 4 => "inverted", 8 => "right", _ => "none" };
        List<string> settings =
        [
            $"{output}.enable",
            $"{output}.position.{Number(position, "x")},{Number(position, "y")}",
            $"{output}.scale.{Scale(screen).ToString(CultureInfo.InvariantCulture)}",
            $"{output}.rotation.{rotation}"
        ];
        if (CurrentMode(screen) is { } mode)
        {
            settings.Insert(1, $"{output}.mode.{mode}");
        }
        if (Number(screen, "priority") is > 0 and var priority)
        {
            settings.Add($"{output}.priority.{priority}");
        }
        return [.. settings];
    }

    static string? CurrentMode(JsonElement screen)
    {
        var current = screen.GetProperty("currentModeId").GetString();
        return Modes(screen).Where(mode => mode.GetProperty("id").GetString() == current).Select(ModeName).FirstOrDefault();
    }

    static string ModeName(JsonElement mode)
    {
        var size = mode.GetProperty("size");
        var rate = Math.Round(mode.GetProperty("refreshRate").GetDouble(), MidpointRounding.AwayFromZero);
        return $"{Number(size, "width")}x{Number(size, "height")}@{rate.ToString(CultureInfo.InvariantCulture)}";
    }

    static bool IsBuiltIn(JsonElement screen) =>
        BuiltInScreens.Any(prefix => Name(screen).StartsWith(prefix, StringComparison.OrdinalIgnoreCase));

    static IEnumerable<JsonElement> Modes(JsonElement screen) => screen.GetProperty("modes").EnumerateArray();

    static string Name(JsonElement screen) => screen.GetProperty("name").GetString()!;

    static double Scale(JsonElement screen) => Math.Round(screen.GetProperty("scale").GetDouble(), 2);

    static int Number(JsonElement element, string property) =>
        element.TryGetProperty(property, out var value) ? (int)value.GetDouble() : 0;

    static string SavedFile(string dataFolder) => Path.Combine(dataFolder, "display-before-game.txt");

    static string? Read() => Run(["-j"]) is { ExitCode: 0, Output: { Length: > 0 } output } ? output : null;

    /// <summary>Older versions refuse the whole list if it mentions copying a screen.</summary>
    static bool ApplyWithOrWithoutMirror(string[] settings) =>
        Apply(settings) || Apply(settings.Where(setting => !setting.Contains(".mirror.")));

    static bool Apply(IEnumerable<string> settings) => Run(settings) is { ExitCode: 0 };

    static (int ExitCode, string Output)? Run(IEnumerable<string> arguments)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(Tool, arguments) { RedirectStandardOutput = true, RedirectStandardError = true })!;
            var output = process.StandardOutput.ReadToEndAsync();
            _ = process.StandardError.ReadToEndAsync();
            if (!process.WaitForExit(TimeSpan.FromSeconds(8)))
            {
                process.Kill();
                return null;
            }
            return (process.ExitCode, output.Result);
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }
}
