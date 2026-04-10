using System.Collections.Generic;
using System.Linq;

public static class KeywordJudge
{
    public static ServeResult Evaluate(
        IEnumerable<string> cupKeywordCodes,
        IEnumerable<string> goodKeywordCodes,
        IEnumerable<string> normalKeywordCodes)
    {
        HashSet<string> cup = Normalize(cupKeywordCodes);
        HashSet<string> good = Normalize(goodKeywordCodes);
        HashSet<string> normal = Normalize(normalKeywordCodes);

        if (cup.Overlaps(good)) return ServeResult.Good;
        if (cup.Overlaps(normal)) return ServeResult.Normal;
        return ServeResult.Bad;
    }

    private static HashSet<string> Normalize(IEnumerable<string> src)
    {
        if (src == null) return new HashSet<string>();

        return src
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToLowerInvariant())
            .ToHashSet();
    }
}
