using System;
using System.Globalization;
using System.IO;
using System.Security;

namespace PandaDesk;

internal sealed class WidgetSettings
{
    private static readonly string DirectoryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PandaDesk");
    private static readonly string FilePath = Path.Combine(DirectoryPath, "widget.txt");
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public double Scale { get; set; } = 0.68;
    public double Horizontal { get; set; } = 1;
    public double Vertical { get; set; } = 1;
    public bool ClickThrough { get; set; }
    public string Screen { get; set; } = "";
    public WidgetCharacter Character { get; set; } = WidgetCharacter.RedPanda;

    public static WidgetSettings Load()
    {
        WidgetSettings settings = new();
        try
        {
            string[] lines = File.ReadAllLines(FilePath);
            if (lines.Length < 5)
                return settings;

            settings.Screen = lines[0];
            settings.Scale = Number(lines[1], settings.Scale, 0.50, 1.00);
            settings.Horizontal = Number(lines[2], settings.Horizontal, 0, 1);
            settings.Vertical = Number(lines[3], settings.Vertical, 0, 1);
            settings.ClickThrough = bool.TryParse(lines[4], out bool clickThrough) && clickThrough;
            if (lines.Length >= 6 && Enum.TryParse(lines[5], out WidgetCharacter character) && Enum.IsDefined(typeof(WidgetCharacter), character))
                settings.Character = character;
        }
        catch (Exception error) when (IsFileError(error)) { }
        return settings;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(DirectoryPath);
            string temporary = FilePath + ".tmp";
            File.WriteAllLines(temporary, new[]
            {
                Screen, Scale.ToString(Invariant), Horizontal.ToString(Invariant), Vertical.ToString(Invariant),
                ClickThrough.ToString(), Character.ToString()
            });
            if (File.Exists(FilePath))
                File.Replace(temporary, FilePath, null);
            else
                File.Move(temporary, FilePath);
        }
        catch (Exception error) when (IsFileError(error)) { }
    }

    private static bool IsFileError(Exception error) =>
        error is IOException || error is UnauthorizedAccessException || error is SecurityException;

    private static double Number(string value, double fallback, double min, double max) =>
        double.TryParse(value, NumberStyles.Float, Invariant, out double parsed) && !double.IsNaN(parsed) && !double.IsInfinity(parsed)
            ? Limits.Clamp(parsed, min, max)
            : fallback;
}

internal enum WidgetCharacter
{
    RedPanda,
    HoodedChibi,
    PhotoPortrait,
    SnowLeopard,
    Yorkie
}
