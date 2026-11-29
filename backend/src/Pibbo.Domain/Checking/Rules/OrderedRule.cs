using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking.Rules;

/// <summary><c>ordered</c>: of two whole numbers, the first is less than the second, or no more when <c>orEqual</c>.</summary>
public sealed class OrderedRule : IContentRule
{
    public string Name => "ordered";

    public IEnumerable<string> ValidateOptions(ContentKind kind, JsonElement options)
    {
        var problems = RuleOptions.Only(Name, options, "fields", "orEqual").ToList();
        if (problems.Count > 0)
        {
            return problems;
        }

        if (!options.TryGetProperty("fields", out var fields)
            || fields.ValueKind != JsonValueKind.Array
            || fields.GetArrayLength() != 2
            || fields.EnumerateArray().Any(field => field.ValueKind != JsonValueKind.String || kind.FieldAt(field.GetString()!) is not IntegerField))
        {
            problems.Add("The rule ordered needs fields: the paths of two whole-number fields that are not in a list.");
        }

        if (options.TryGetProperty("orEqual", out var orEqual) && orEqual.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            problems.Add("The orEqual of ordered must be true or false.");
        }

        return problems;
    }

    public IEnumerable<ContentProblem> Check(RuleContext context)
    {
        var paths = context.Options.GetProperty("fields").EnumerateArray().Select(path => path.GetString()!).ToArray();
        var first = context.Read(paths[0]).FirstOrDefault();
        var second = context.Read(paths[1]).FirstOrDefault();
        if (first is null || second is null
            || !JsonWhole.TryRead(first.Value, out var smaller)
            || !JsonWhole.TryRead(second.Value, out var larger))
        {
            yield break;
        }

        var orEqual = context.Flag("orEqual");
        if (smaller > larger || (smaller == larger && !orEqual))
        {
            yield return context.Problem(
                second.Path,
                ContentCodes.RuleOrdered,
                orEqual ? $"This must be no less than {paths[0]}." : $"This must be more than {paths[0]}.");
        }
    }
}
