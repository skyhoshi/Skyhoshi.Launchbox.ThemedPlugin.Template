using System.Text;

namespace Skyhoshi.Launchbox.AuditExport.DuplicationFinder;

public sealed class GameGroup
{
    public string PrimaryKey { get; set; } = string.Empty;

    public string SecondaryKey { get; set; } = string.Empty;

    public string PrimaryName { get; set; } = string.Empty;

    public string? Platform { get; set; }

    public string PrimaryGenre { get; set; } = string.Empty;

    public List<GameEntry> Games { get; } = new();

    public string ToDisplayString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Group: {PrimaryName} [{Platform ?? "Unknown"}] / {PrimaryGenre} :: family={SecondaryKey}");

        foreach (var game in Games.OrderBy(g => g.Title, StringComparer.OrdinalIgnoreCase))
        {
            //var details = new[]
            //{
            //    game.ReleaseYear,
            //    game.Developer,
            //    game.Publisher,
            //    game.Series,
            //    game.PlayMode,
            //    game.Rating
            //};

            //var meta = string.Join(" | ", details.AsEnumerable().Where(v => !string.IsNullOrWhiteSpace(v)));
            //sb.AppendLine(string.IsNullOrWhiteSpace(meta)
            //    ? $"  - {game.Title}"
            //    : $"  - {game.Title} :: {meta}");
        }

        return sb.ToString().Trim();
    }
}