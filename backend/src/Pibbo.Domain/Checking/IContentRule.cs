using System.Text.Json;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;

namespace Pibbo.Domain.Checking;

/// <summary>
/// A content rule: a small check a kind turns on by name, for what field types alone cannot say,
/// such as a word's sounds spelling it. It also says which numbers a document can say.
/// </summary>
public interface IContentRule
{
    string Name { get; }

    /// <summary>Why these options do not fit this kind; nothing when they fit.</summary>
    IEnumerable<string> ValidateOptions(ContentKind kind, JsonElement options);

    /// <summary>The problems of a document whose fields have passed.</summary>
    IEnumerable<ContentProblem> Check(RuleContext context);

    /// <summary>The numbers this document can say, so their entries in the numbers document are served with it.</summary>
    IEnumerable<int> Numbers(RuleContext context) => [];

    /// <summary>The numbers whose dance beat this document needs as well.</summary>
    IEnumerable<int> Beats(RuleContext context) => [];
}
