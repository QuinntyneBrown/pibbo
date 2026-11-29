using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking.Rules;

/// <summary>
/// <c>numbers-recorded</c>: every number an activity can say is in the numbers document with its
/// recording, and its dance beat when asked. The numbers are every whole number from <c>from</c>
/// to <c>to</c>, or 0 and each multiple of each of <c>steps</c> up to <c>hops</c> of them.
/// </summary>
public sealed class NumbersRecordedRule : IContentRule
{
    /// <summary>The most numbers one use may say; a range beyond it is refused, not counted.</summary>
    public const int MaxNumbers = 1001;

    public string Name => "numbers-recorded";

    public IEnumerable<string> ValidateOptions(ContentKind kind, JsonElement options)
    {
        var problems = RuleOptions.Only(Name, options, "from", "to", "steps", "hops", "beat").ToList();
        if (problems.Count > 0)
        {
            return problems;
        }

        var hasRange = options.TryGetProperty("from", out var from) | options.TryGetProperty("to", out var to);
        var hasSteps = options.TryGetProperty("steps", out _) | options.TryGetProperty("hops", out _);
        if (hasRange == hasSteps)
        {
            problems.Add("The rule numbers-recorded needs either from and to, or steps and hops.");
            return problems;
        }

        if (hasRange)
        {
            ValidateBound(kind, from, "from", problems);
            ValidateBound(kind, to, "to", problems);
        }
        else
        {
            if (RuleOptions.FieldOf(kind, options, Name, "steps", problems) is not (null or IntegerField))
            {
                problems.Add("The steps of numbers-recorded must name whole numbers.");
            }

            if (RuleContext.TextOption(options, "hops") is not { } hops || kind.FieldAt(hops) is not IntegerField)
            {
                problems.Add("The hops of numbers-recorded must name a whole-number field that is not in a list.");
            }
        }

        if (options.TryGetProperty("beat", out var beat) && beat.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            problems.Add("The beat of numbers-recorded must be true or false.");
        }

        return problems;
    }

    public IEnumerable<ContentProblem> Check(RuleContext context)
    {
        var said = Said(context);
        if (said is null)
        {
            yield return context.Problem(Where(context), ContentCodes.RuleNumbersRecorded, "This would say more numbers than the service allows.");
            yield break;
        }

        if (said.Count == 0)
        {
            yield break;
        }

        if (NumbersDocument.In(context.Set) is not { } numbers)
        {
            yield return context.Problem(string.Empty, ContentCodes.RuleNumbersRecorded, "The numbers document is not there, so no number can be said.");
            yield break;
        }

        var beat = context.Flag("beat");
        if (said.Any(number => !numbers.IsRecorded(number, beat)))
        {
            yield return context.Problem(
                Where(context),
                ContentCodes.RuleNumbersRecorded,
                beat
                    ? "Every number this can say needs a recording and a beat in the numbers document."
                    : "Every number this can say needs a recording in the numbers document.");
        }
    }

    public IEnumerable<int> Numbers(RuleContext context) => Said(context)?.Select(number => (int)number) ?? [];

    public IEnumerable<int> Beats(RuleContext context) => context.Flag("beat") ? Numbers(context) : [];

    /// <summary>The numbers this use says, in order; null when there would be too many.</summary>
    private static SortedSet<long>? Said(RuleContext context)
    {
        var said = new SortedSet<long>();
        if (context.Options.TryGetProperty("steps", out _))
        {
            var hops = Values(context, context.Text("hops")!).DefaultIfEmpty(-1).Max();
            var steps = Values(context, context.Text("steps")!).ToList();
            if (hops < 0 || steps.Count == 0)
            {
                return said;
            }

            if (hops > MaxNumbers || hops * steps.Count > MaxNumbers || steps.Any(step => Math.Abs(step) > int.MaxValue / MaxNumbers))
            {
                return null;
            }

            said.Add(0);
            foreach (var step in steps)
            {
                for (var hop = 1L; hop <= hops; hop++)
                {
                    said.Add(step * hop);
                }
            }

            return said;
        }

        if (Bound(context, "from", smallest: true) is not { } from || Bound(context, "to", smallest: false) is not { } to)
        {
            return said;
        }

        if (to - from >= MaxNumbers || from < int.MinValue || to > int.MaxValue)
        {
            return null;
        }

        for (var number = from; number <= to; number++)
        {
            said.Add(number);
        }

        return said;
    }

    /// <summary>A bound: a whole number, or a field's value (a list's smallest for from, largest for to), times and plus.</summary>
    private static long? Bound(RuleContext context, string option, bool smallest)
    {
        var bound = context.Options.GetProperty(option);
        if (JsonWhole.TryRead(bound, out var literal))
        {
            return literal;
        }

        var values = Values(context, bound.GetProperty("field").GetString()!).ToList();
        if (values.Count == 0)
        {
            return null;
        }

        var value = smallest ? values.Min() : values.Max();
        var times = bound.TryGetProperty("times", out var timesJson) && JsonWhole.TryRead(timesJson, out var t) ? t : 1;
        var plus = bound.TryGetProperty("plus", out var plusJson) && JsonWhole.TryRead(plusJson, out var p) ? p : 0;
        try
        {
            return checked((value * times) + plus);
        }
        catch (OverflowException)
        {
            return null;
        }
    }

    /// <summary>The whole numbers at a path: an integer field's value, or each of a list's.</summary>
    private static IEnumerable<long> Values(RuleContext context, string path)
    {
        foreach (var value in context.Read(path))
        {
            if (JsonWhole.TryRead(value.Value, out var number))
            {
                yield return number;
            }
            else if (value.Value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in value.Value.EnumerateArray())
                {
                    if (JsonWhole.TryRead(item, out var each))
                    {
                        yield return each;
                    }
                }
            }
        }
    }

    /// <summary>Where a problem is: the field the largest number comes from, or the document when the numbers are fixed.</summary>
    private static string Where(RuleContext context)
    {
        if (context.Text("hops") is { } hops)
        {
            return hops;
        }

        var to = context.Options.GetProperty("to");
        return to.ValueKind == JsonValueKind.Object && to.TryGetProperty("field", out var field) && field.ValueKind == JsonValueKind.String
            ? field.GetString()!
            : string.Empty;
    }

    private static void ValidateBound(ContentKind kind, JsonElement bound, string option, List<string> problems)
    {
        if (bound.ValueKind == JsonValueKind.Undefined)
        {
            problems.Add($"The rule numbers-recorded needs {option}.");
            return;
        }

        if (JsonWhole.TryRead(bound, out _))
        {
            return;
        }

        if (bound.ValueKind != JsonValueKind.Object
            || bound.EnumerateObject().Any(property => property.Name is not ("field" or "times" or "plus"))
            || !bound.TryGetProperty("field", out var field)
            || field.ValueKind != JsonValueKind.String
            || RulePath.FieldAt(kind, field.GetString()!) is not IntegerField)
        {
            problems.Add($"The {option} of numbers-recorded must be a whole number, or a field of whole numbers with times and plus.");
            return;
        }

        if ((bound.TryGetProperty("times", out var times) && (!JsonWhole.TryRead(times, out var t) || t < 1 || t > 1000))
            || (bound.TryGetProperty("plus", out var plus) && (!JsonWhole.TryRead(plus, out var p) || p < -1000 || p > 1000)))
        {
            problems.Add($"The times of {option} must be 1 to 1000 and its plus -1000 to 1000.");
        }
    }
}
