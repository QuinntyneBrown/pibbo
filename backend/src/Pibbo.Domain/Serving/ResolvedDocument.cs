using System.Text.Json.Nodes;

namespace Pibbo.Domain.Serving;

/// <summary>
/// A document ready to serve: its body with every embedded reference filled in, the path of every
/// picture and recording it names, and the numbers it can say with their entries, so a screen
/// needs one request and can have every file ready before its first round.
/// </summary>
public sealed record ResolvedDocument(
    string Id,
    string Kind,
    JsonObject Content,
    IReadOnlyList<string> Pictures,
    IReadOnlyList<string> Recordings,
    IReadOnlyDictionary<int, JsonObject> Numbers);
