using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking.Rules;

/// <summary><c>covers</c>: a map has an entry for each value of a list, such as a line for each step.</summary>
public sealed class CoversRule : IContentRule
{
    public string Name => "covers";

    public IEnumerable<string> ValidateOptions(ContentKind kind, JsonElement options)
    {
        var problems = RuleOptions.Only(Name, options, "map", "keys").ToList();
        if (problems.Count > 0)
        {
            return problems;
        }

        if (RuleOptions.FieldOf(kind, options, Name, "map", problems) is not (null or MapField))
        {
            problems.Add("The map of covers must name a map field.");
        }

        var keys = RuleOptions.FieldOf(kind, options, Name, "keys", problems);
        if (keys is not null && keys is not IntegerField && !RuleOptions.HoldsWords(keys))
        {
            problems.Add("The keys of covers must name whole numbers or words.");
        }

        return problems;
    }

    public IEnumerable<ContentProblem> Check(RuleContext context)
    {
        var mapPath = context.Text("map")!;
        var keysPath = context.Text("keys")!;
        var map = context.Read(mapPath).FirstOrDefault();
        if (map is null || map.Value.ValueKind != JsonValueKind.Object)
        {
            yield break;
        }

        foreach (var value in context.Read(keysPath))
        {
            if ((Entries.KeyOf(value.Value) ?? RuleOptions.Word(value.Value)) is { } key && !map.Value.TryGetProperty(key, out _))
            {
                yield return context.Problem(
                    ContentPath.Field(map.Path, key),
                    ContentCodes.RuleCovers,
                    $"This needs an entry for each of {keysPath}.");
            }
        }
    }
}
