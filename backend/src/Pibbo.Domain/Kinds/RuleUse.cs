using System.Text.Json;

namespace Pibbo.Domain.Kinds;

/// <summary>A content rule a kind turns on, and its options: the rule's object in the kind file, less its name.</summary>
public sealed record RuleUse(string Rule, JsonElement Options);
