using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Unbroken.LaunchBox.Plugins.Data;
using Unbroken.LaunchBox.Windows.Data;

namespace Skyhoshi.Launchbox.AuditExport.DuplicationFinder;

public sealed class GameEntry: Game, IGame
{
    //public string Name { get; set; } = string.Empty;

    //public string? Platform { get; set; }

    //public List<string> Genres { get; } = new();

    //public string? ReleaseYear { get; set; }

    //public string? Developer { get; set; }

    //public string? Publisher { get; set; }

    //public string? Series { get; set; }

    //public string? Players { get; set; }

    //public string? Rating { get; set; }

    public string PrimaryGenre => Genres.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? "Unknown";

    public string PrimaryGroupKey()
    {
        return $"{NormalizeTitle(Title)}|{NormalizeText(Platform)}|{NormalizeText(PrimaryGenre)}";
    }

    public string FamilyGroupKey()
    {
        return string.Join("|",
            NormalizeText(Platform),
            NormalizeText(Developer),
            NormalizeText(Publisher),
            NormalizeText(Series),
            NormalizeYear(ReleaseYear.ToString()));
    }

    public static GameEntry? From(object game)
    {
        var entry = new GameEntry
        {
            Id = GetString(game, "Id") ?? string.Empty,
            Title = GetString(game, "Title", "Name", "GameTitle", "DisplayName") ?? string.Empty,
            Platform = GetString(game, "Platform", "PlatformName", "System"),
            ReleaseYear = GetInt(game, "ReleaseYear", "Year", "ReleaseDate", "DateReleased"),
            Developer = GetString(game, "Developer", "Developers"),
            Publisher = GetString(game, "Publisher", "Publishers"),
            Series = GetString(game, "Series", "Franchise"),
           //Players = GetString(game, "PlayMode", "Players", "MaxPlayers"),
            Rating = GetString(game, "Rating", "ContentRating", "Esrb")
        };

        //entry.Genres.AddRange(GetCollection(game, "Genres", "GenresString", "Genre"));

        return string.IsNullOrWhiteSpace(entry.Title) ? null : entry;
    }

    private static int? GetInt(object instance, params string[] names)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
        foreach (var name in names)
        {
            var value = instance.GetType().GetProperty(name, flags)?.GetValue(instance);
            if (value is null)
            {
                continue;
            }
            if (value is int intValue)
            {
                return intValue;
            }
            if (int.TryParse(Convert.ToString(value, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
            {
                return parsed;
            }
        }
        return null;
    }

    private static string? GetString(object instance, params string[] names)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;

        foreach (var name in names)
        {
            var value = instance.GetType().GetProperty(name, flags)?.GetValue(instance);
            var text = value is null ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(text))
            {
                return text.Trim();
            }
        }

        return null;
    }

    private static List<string> GetCollection(object instance, params string[] names)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public;
        var values = new List<string>();

        foreach (var name in names)
        {
            var value = instance.GetType().GetProperty(name, flags)?.GetValue(instance);
            if (value is null)
            {
                continue;
            }

            if (value is string text)
            {
                AddSplit(values, text);
            }
            else if (value is IEnumerable enumerable)
            {
                foreach (var item in enumerable)
                {
                    AddSplit(values, item is null ? null : Convert.ToString(item, CultureInfo.InvariantCulture));
                }
            }

            if (values.Count > 0)
            {
                break;
            }
        }

        return values.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static void AddSplit(List<string> values, string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        foreach (var part in text.Split(new[] { ',', ';', '|', '/' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            values.Add(part);
        }
    }

    private static string NormalizeYear(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        if (DateTime.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out var date))
        {
            return date.Year.ToString(CultureInfo.InvariantCulture);
        }

        return NormalizeText(value);
    }

    private static string NormalizeTitle(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var text = Regex.Replace(value, @"(?i)\b(HD|Remastered|Enhanced|Deluxe|Anniversary|Ultimate|Complete|Classic|Collection|Bundle)\b", " ");
        return NormalizeText(text);
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var text = Regex.Replace(value, @"[^\p{L}\p{Nd}]+", " ");
        return Regex.Replace(text, @"\s+", " ").Trim().ToLowerInvariant();
    }
}