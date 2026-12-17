using System.Collections;

namespace Skyhoshi.Launchbox.AuditExport.DuplicationFinder;

public static class GameSimilarityGrouper
{
    public static IReadOnlyList<GameGroup> GroupGames(IEnumerable? games)
    {
        if (games is null)
        {
            return Array.Empty<GameGroup>();
        }

        var groups = new Dictionary<string, GameGroup>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in games)
        {
            if (item is null)
            {
                continue;
            }

            var game = GameEntry.From(item);
            if (game is null)
            {
                continue;
            }

            var key = game.PrimaryGroupKey();
            if (!groups.TryGetValue(key, out var group))
            {
                group = new GameGroup
                {
                    PrimaryKey = key,
                    SecondaryKey = game.FamilyGroupKey(),
                    PrimaryName = game.Title,
                    Platform = game.Platform,
                    PrimaryGenre = game.PrimaryGenre
                };

                groups[key] = group;
            }

            group.Games.Add(game);
        }

        return groups.Values
            .OrderBy(g => g.SecondaryKey, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g.Platform ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g.PrimaryName, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}