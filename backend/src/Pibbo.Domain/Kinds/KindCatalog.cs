using System.Collections.Frozen;
using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Nodes;
using Pibbo.Domain.Checking;
using Pibbo.Domain.Content;
using Pibbo.Domain.Documents;

namespace Pibbo.Domain.Kinds;

/// <summary>
/// Every kind the backend knows, read and checked together when it starts, and the shared
/// definitions they may use. A kind that is not well formed leaves no catalog, only problems.
/// </summary>
public sealed class KindCatalog
{
    /// <summary>The problem kind named for the shared definitions file.</summary>
    public const string DefinitionsName = "definitions";

    private const int MaxFieldsWalked = 10_000;

    private static readonly JsonDocumentOptions ParseOptions = new() { MaxDepth = 64 };

    private static readonly FrozenSet<string> KindProperties = FrozenSet.Create(
        StringComparer.Ordinal, "kind", "title", "description", "activity", "singleton", "definitions", "fields", "rules");

    private KindCatalog(IReadOnlyDictionary<string, ContentKind> kinds, JsonElement definitions)
    {
        Kinds = kinds;
        Definitions = definitions;
    }

    /// <summary>The kinds by name, in ordinal order.</summary>
    public IReadOnlyDictionary<string, ContentKind> Kinds { get; }

    /// <summary>The shared definitions, by name, as the definitions file writes them.</summary>
    public JsonElement Definitions { get; }

    public ContentKind? Find(string name) => Kinds.GetValueOrDefault(name);

    /// <summary>The kind whose only document has this id, or null.</summary>
    public ContentKind? SingletonOf(string documentId) =>
        Kinds.Values.FirstOrDefault(kind => string.Equals(kind.Singleton, documentId, StringComparison.Ordinal));

    /// <summary>
    /// Reads every kind file (its name, without <c>.json</c>, to its text) and the shared
    /// definitions, and checks each against the language of the content README and the rules.
    /// </summary>
    public static KindCatalogResult Read(IReadOnlyDictionary<string, string> kindFiles, string? definitionsJson, RuleLibrary rules)
    {
        ArgumentNullException.ThrowIfNull(kindFiles);
        ArgumentNullException.ThrowIfNull(rules);
        var problems = new List<KindProblem>();
        var (definitions, sharedJson) = ReadDefinitions(definitionsJson, problems);
        var shared = new FieldReader(DefinitionsName, problems, sharedJson, null);
        foreach (var name in sharedJson.Keys.Order(StringComparer.Ordinal))
        {
            shared.Definition(name, ContentPath.Field(DefinitionsName, name));
        }

        var kinds = new SortedDictionary<string, (ContentKind Kind, List<(string Path, Field Field)> Fields)>(StringComparer.Ordinal);
        foreach (var (name, text) in kindFiles.OrderBy(file => file.Key, StringComparer.Ordinal))
        {
            var read = ReadKind(name, text, shared, sharedJson, rules, problems);
            if (read is { } kind)
            {
                kinds[name] = kind;
            }
        }

        CheckAcrossKinds(kinds, problems);
        if (problems.Count > 0 || kinds.Count != kindFiles.Count)
        {
            return new KindCatalogResult(null, Sorted(problems));
        }

        var catalog = new KindCatalog(
            ImmutableSortedDictionary.CreateRange(StringComparer.Ordinal, kinds.Select(kind => KeyValuePair.Create(kind.Key, kind.Value.Kind))),
            definitions);
        return new KindCatalogResult(catalog, []);
    }

    private static (JsonElement Definitions, IReadOnlyDictionary<string, JsonElement> ByName) ReadDefinitions(string? json, List<KindProblem> problems)
    {
        var empty = JsonDocument.Parse("{}").RootElement.Clone();
        if (json is null)
        {
            return (empty, new Dictionary<string, JsonElement>());
        }

        var root = Parse(json, DefinitionsName, problems);
        if (root is not { } file)
        {
            return (empty, new Dictionary<string, JsonElement>());
        }

        if (file.ValueKind != JsonValueKind.Object
            || file.EnumerateObject().Any(property => property.Name != DefinitionsName)
            || !file.TryGetProperty(DefinitionsName, out var definitions)
            || definitions.ValueKind != JsonValueKind.Object)
        {
            problems.Add(new KindProblem(DefinitionsName, string.Empty, "The definitions file must be an object holding only definitions, an object."));
            return (empty, new Dictionary<string, JsonElement>());
        }

        return (definitions, ReadDefinitionNames(DefinitionsName, definitions, DefinitionsName, problems));
    }

    private static Dictionary<string, JsonElement> ReadDefinitionNames(string kind, JsonElement definitions, string path, List<KindProblem> problems)
    {
        var byName = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var property in definitions.EnumerateObject())
        {
            if (!FieldReader.IsFieldName(property.Name))
            {
                problems.Add(new KindProblem(kind, ContentPath.Field(path, property.Name), "A definition's name must be a lowercase letter, then letters and digits."));
                continue;
            }

            byName.TryAdd(property.Name, property.Value);
        }

        return byName;
    }

    private static (ContentKind, List<(string, Field)>)? ReadKind(
        string name,
        string text,
        FieldReader shared,
        IReadOnlyDictionary<string, JsonElement> sharedJson,
        RuleLibrary rules,
        List<KindProblem> problems)
    {
        if (!ContentId.IsWellFormed(name))
        {
            problems.Add(new KindProblem(name, string.Empty, "A kind's file name must be a content id."));
            return null;
        }

        var before = problems.Count;
        if (Parse(text ?? string.Empty, name, problems) is not { } json)
        {
            return null;
        }

        if (json.ValueKind != JsonValueKind.Object)
        {
            problems.Add(new KindProblem(name, string.Empty, "A kind must be an object."));
            return null;
        }

        foreach (var property in json.EnumerateObject())
        {
            if (!KindProperties.Contains(property.Name))
            {
                problems.Add(new KindProblem(name, ContentPath.Field(string.Empty, property.Name), "A kind has no property of that name."));
            }
        }

        if (!json.TryGetProperty("kind", out var kindName) || kindName.ValueKind != JsonValueKind.String || kindName.GetString() != name)
        {
            problems.Add(new KindProblem(name, string.Empty, "The kind's name must be its file's name."));
        }

        var title = Text(json, "title", name, problems);
        var description = Text(json, "description", name, problems);
        var activity = false;
        if (json.TryGetProperty("activity", out var activityJson))
        {
            if (activityJson.ValueKind is JsonValueKind.True or JsonValueKind.False)
            {
                activity = activityJson.ValueKind == JsonValueKind.True;
            }
            else
            {
                problems.Add(new KindProblem(name, "activity", "Activity must be true or false."));
            }
        }

        string? singleton = null;
        if (json.TryGetProperty("singleton", out var singletonJson))
        {
            singleton = singletonJson.ValueKind == JsonValueKind.String ? singletonJson.GetString() : null;
            if (!ContentId.IsWellFormed(singleton))
            {
                problems.Add(new KindProblem(name, "singleton", "The singleton must be a content id."));
            }
        }

        IReadOnlyDictionary<string, JsonElement> ownJson = new Dictionary<string, JsonElement>();
        if (json.TryGetProperty("definitions", out var ownDefinitions))
        {
            if (ownDefinitions.ValueKind == JsonValueKind.Object)
            {
                ownJson = ReadDefinitionNames(name, ownDefinitions, "definitions", problems);
            }
            else
            {
                problems.Add(new KindProblem(name, "definitions", "Definitions must be an object."));
            }
        }

        var reader = new FieldReader(name, problems, ownJson, shared);
        foreach (var definition in ownJson.Keys)
        {
            reader.Definition(definition, ContentPath.Field("definitions", definition));
        }

        ObjectField? body = null;
        if (json.TryGetProperty("fields", out var fieldsJson))
        {
            body = reader.ReadFields(fieldsJson, "fields", allowEmpty: true);
        }
        else
        {
            problems.Add(new KindProblem(name, "fields", "A kind needs fields."));
        }

        var uses = ReadRuleUses(json, name, rules, problems);
        if (body is null || problems.Count > before)
        {
            return null;
        }

        var used = SharedUses(json.GetProperty("fields"), ownJson, sharedJson, name, problems);
        var kind = new ContentKind(name, title, description, activity, singleton, body, uses, Source(json, ownJson, sharedJson, used));
        var fields = Walk(body, "fields", name, problems);
        foreach (var (path, field) in fields)
        {
            if (field is not RefField reference)
            {
                continue;
            }

            if (reference.Document is null)
            {
                foreach (var (at, message) in CheckTarget(reference, body, path))
                {
                    problems.Add(new KindProblem(name, at, message));
                }
            }

            if ((reference.Document is null || reference.Document == singleton)
                && path.EndsWith(".keys", StringComparison.Ordinal)
                && BodyPath(path[..^".keys".Length]) == reference.Path)
            {
                problems.Add(new KindProblem(name, path, "A map's keys may not refer to that same map: every key would refer to itself."));
            }
        }

        for (var index = 0; index < uses.Count; index++)
        {
            var rule = rules.Find(uses[index].Rule)!;
            foreach (var message in rule.ValidateOptions(kind, uses[index].Options))
            {
                problems.Add(new KindProblem(name, ContentPath.Item("rules", index), message));
            }
        }

        return problems.Count > before ? null : (kind, fields);
    }

    private static List<RuleUse> ReadRuleUses(JsonElement json, string name, RuleLibrary rules, List<KindProblem> problems)
    {
        var uses = new List<RuleUse>();
        if (!json.TryGetProperty("rules", out var rulesJson))
        {
            return uses;
        }

        if (rulesJson.ValueKind != JsonValueKind.Array)
        {
            problems.Add(new KindProblem(name, "rules", "Rules must be a list."));
            return uses;
        }

        var index = 0;
        foreach (var use in rulesJson.EnumerateArray())
        {
            var path = ContentPath.Item("rules", index++);
            if (use.ValueKind != JsonValueKind.Object)
            {
                problems.Add(new KindProblem(name, path, "A rule must be an object."));
                continue;
            }

            if (!use.TryGetProperty("rule", out var ruleName) || ruleName.ValueKind != JsonValueKind.String)
            {
                problems.Add(new KindProblem(name, ContentPath.Field(path, "rule"), "A rule needs rule: its name."));
                continue;
            }

            if (rules.Find(ruleName.GetString()!) is null)
            {
                problems.Add(new KindProblem(name, ContentPath.Field(path, "rule"), "There is no rule of that name."));
                continue;
            }

            var options = new JsonObject();
            foreach (var property in use.EnumerateObject().Where(property => property.Name != "rule"))
            {
                options[property.Name] = JsonNode.Parse(property.Value.GetRawText());
            }

            uses.Add(new RuleUse(ruleName.GetString()!, JsonSerializer.SerializeToElement(options)));
        }

        return uses;
    }

    private static void CheckAcrossKinds(
        SortedDictionary<string, (ContentKind Kind, List<(string Path, Field Field)> Fields)> kinds,
        List<KindProblem> problems)
    {
        var singletons = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (name, (kind, _)) in kinds)
        {
            if (kind.Singleton is { } singleton && !singletons.TryAdd(singleton, name))
            {
                problems.Add(new KindProblem(name, "singleton", "Another kind has the same singleton."));
            }
        }

        foreach (var (name, (_, fields)) in kinds)
        {
            foreach (var (path, field) in fields)
            {
                switch (field)
                {
                    case RefField { Document: { } document } reference when singletons.TryGetValue(document, out var target):
                        foreach (var (at, message) in CheckTarget(reference, kinds[target].Kind.Body, path))
                        {
                            problems.Add(new KindProblem(name, at, message));
                        }

                        break;
                    case DocumentField document:
                        for (var index = 0; index < document.Kinds.Count; index++)
                        {
                            if (!kinds.TryGetValue(document.Kinds[index], out var named))
                            {
                                problems.Add(new KindProblem(name, ContentPath.Item(ContentPath.Field(path, "kinds"), index), "There is no kind of that name."));
                            }
                            else if (document.Activity && !named.Kind.IsActivity)
                            {
                                problems.Add(new KindProblem(name, ContentPath.Item(ContentPath.Field(path, "kinds"), index), "This kind is no activity, so no document of it could be one."));
                            }
                        }

                        break;
                }
            }
        }
    }

    /// <summary>Whether a ref's path ends where an entry can be found, and its by, keyAs and pick fit that entry.</summary>
    internal static IEnumerable<(string Path, string Message)> CheckTarget(RefField reference, ObjectField targetBody, string path)
    {
        Field entry;
        switch (ContentKind.FieldAt(targetBody, reference.Path))
        {
            case MapField map:
                if (reference.By is not null)
                {
                    yield return (ContentPath.Field(path, "by"), "By is only for a ref to a list, not to a map.");
                }

                entry = map.Of;
                break;
            case ListField { Of: ObjectField item }:
                if (reference.By is null)
                {
                    yield return (ContentPath.Field(path, "by"), "A ref to a list needs by: the item field that is its key.");
                }
                else if (!item.Fields.TryGetValue(reference.By, out var by))
                {
                    yield return (ContentPath.Field(path, "by"), "By must name a field of each item.");
                }
                else if (!by.Required || by is not (KeyField or IdField or TextField or IntegerField or ChoiceField or DocumentField))
                {
                    yield return (ContentPath.Field(path, "by"), "By must name a required key, id, text, integer, choice or document field of each item: one that can be a key.");
                }

                entry = item;
                break;
            default:
                yield return (ContentPath.Field(path, "to"), "To must end at a map or a list of objects in that kind.");
                yield break;
        }

        if (reference.KeyAs is null && reference.Pick.Count == 0)
        {
            yield break;
        }

        if (entry is not ObjectField entryObject)
        {
            yield return (ContentPath.Field(path, reference.KeyAs is null ? "pick" : "keyAs"), "KeyAs and pick need entries that are objects.");
            yield break;
        }

        if (reference.KeyAs is { } keyAs && entryObject.Fields.ContainsKey(keyAs))
        {
            yield return (ContentPath.Field(path, "keyAs"), "KeyAs names a field the entry already has.");
        }

        for (var index = 0; index < reference.Pick.Count; index++)
        {
            if (!entryObject.Fields.ContainsKey(reference.Pick[index]))
            {
                yield return (ContentPath.Item(ContentPath.Field(path, "pick"), index), "Each name in pick must be a field of the entry.");
            }
        }
    }

    /// <summary>Every field under a body with where it is in kind-file terms, within a fixed budget.</summary>
    private static List<(string Path, Field Field)> Walk(ObjectField body, string path, string kind, List<KindProblem> problems)
    {
        var fields = new List<(string, Field)>();
        var pending = new Stack<(string Path, Field Field)>();
        foreach (var (name, field) in body.Fields.Reverse())
        {
            pending.Push((ContentPath.Field(path, name), field));
        }

        while (pending.TryPop(out var next))
        {
            if (fields.Count >= MaxFieldsWalked)
            {
                problems.Add(new KindProblem(kind, string.Empty, "The kind has too many fields."));
                break;
            }

            fields.Add(next);
            switch (next.Field)
            {
                case ObjectField nested:
                    foreach (var (name, field) in nested.Fields.Reverse())
                    {
                        pending.Push((ContentPath.Field(ContentPath.Field(next.Path, "fields"), name), field));
                    }

                    break;
                case ListField list:
                    pending.Push((ContentPath.Field(next.Path, "of"), list.Of));
                    break;
                case MapField map:
                    pending.Push((ContentPath.Field(next.Path, "of"), map.Of));
                    pending.Push((ContentPath.Field(next.Path, "keys"), map.Keys));
                    break;
            }
        }

        return fields;
    }

    /// <summary>
    /// Every shared definition a kind uses, directly or through another. A shared definition reads
    /// the shared definitions it uses, so when one of those has the name of one of the kind's own,
    /// the two cannot both be shown under that name: the kind is refused rather than shown wrong.
    /// </summary>
    private static SortedSet<string> SharedUses(
        JsonElement fields,
        IReadOnlyDictionary<string, JsonElement> own,
        IReadOnlyDictionary<string, JsonElement> shared,
        string kind,
        List<KindProblem> problems)
    {
        var used = new SortedSet<string>(StringComparer.Ordinal);
        var pending = new Queue<string>(Uses(fields).Concat(own.Values.SelectMany(Uses)).Where(name => !own.ContainsKey(name)));
        while (pending.TryDequeue(out var name))
        {
            if (shared.TryGetValue(name, out var definition) && used.Add(name))
            {
                foreach (var inner in Uses(definition))
                {
                    if (own.ContainsKey(inner))
                    {
                        problems.Add(new KindProblem(
                            kind,
                            ContentPath.Field("definitions", inner),
                            "A shared definition this kind uses has a definition of this name of its own: give this one another name."));
                    }
                    else
                    {
                        pending.Enqueue(inner);
                    }
                }
            }
        }

        return used;
    }

    /// <summary>The kind file with every shared definition it uses, directly or through another, merged into its definitions.</summary>
    private static JsonElement Source(
        JsonElement json,
        IReadOnlyDictionary<string, JsonElement> own,
        IReadOnlyDictionary<string, JsonElement> shared,
        SortedSet<string> used)
    {
        var source = JsonNode.Parse(json.GetRawText())!.AsObject();
        var definitions = new JsonObject();
        foreach (var (name, definition) in own)
        {
            definitions[name] = JsonNode.Parse(definition.GetRawText());
        }

        foreach (var name in used.Where(name => !own.ContainsKey(name)))
        {
            definitions[name] = JsonNode.Parse(shared[name].GetRawText());
        }

        source["definitions"] = definitions;
        return JsonSerializer.SerializeToElement(source);
    }

    /// <summary>A body path (<c>a.b</c>) from a kind-file path made only of objects' fields (<c>fields.a.fields.b</c>), or null.</summary>
    private static string? BodyPath(string kindPath)
    {
        var segments = kindPath.Split('.');
        if (segments.Length % 2 != 0)
        {
            return null;
        }

        var names = new List<string>();
        for (var index = 0; index < segments.Length; index += 2)
        {
            if (segments[index] != "fields")
            {
                return null;
            }

            names.Add(segments[index + 1]);
        }

        return string.Join('.', names);
    }

    private static IEnumerable<string> Uses(JsonElement json)
    {
        var pending = new Stack<JsonElement>([json]);
        while (pending.TryPop(out var next))
        {
            if (next.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in next.EnumerateObject())
                {
                    if (property.Name == "use" && property.Value.ValueKind == JsonValueKind.String)
                    {
                        yield return property.Value.GetString()!;
                    }

                    pending.Push(property.Value);
                }
            }
            else if (next.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in next.EnumerateArray())
                {
                    pending.Push(item);
                }
            }
        }
    }

    private static string? Text(JsonElement json, string name, string kind, List<KindProblem> problems)
    {
        if (!json.TryGetProperty(name, out var value))
        {
            return null;
        }

        if (value.ValueKind != JsonValueKind.String)
        {
            problems.Add(new KindProblem(kind, name, $"{char.ToUpperInvariant(name[0])}{name[1..]} must be text."));
            return null;
        }

        return value.GetString();
    }

    /// <summary>The file's JSON, or null with a problem when it is not JSON or names a property twice.</summary>
    private static JsonElement? Parse(string text, string kind, List<KindProblem> problems)
    {
        JsonElement root;
        try
        {
            using var document = JsonDocument.Parse(text, ParseOptions);
            root = document.RootElement.Clone();
        }
        catch (JsonException)
        {
            problems.Add(new KindProblem(kind, string.Empty, "The file is not JSON, or is nested too deeply."));
            return null;
        }

        var before = problems.Count;
        var pending = new Stack<(string Path, JsonElement Value)>([(string.Empty, root)]);
        while (pending.TryPop(out var next))
        {
            if (next.Value.ValueKind == JsonValueKind.Object)
            {
                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (var property in next.Value.EnumerateObject())
                {
                    var path = ContentPath.Field(next.Path, property.Name);
                    if (!names.Add(property.Name))
                    {
                        problems.Add(new KindProblem(kind, path, "A property is given twice."));
                    }

                    pending.Push((path, property.Value));
                }
            }
            else if (next.Value.ValueKind == JsonValueKind.Array)
            {
                var index = 0;
                foreach (var item in next.Value.EnumerateArray())
                {
                    pending.Push((ContentPath.Item(next.Path, index++), item));
                }
            }
        }

        return problems.Count > before ? null : root;
    }

    private static List<KindProblem> Sorted(IEnumerable<KindProblem> problems) =>
        problems
            .Distinct()
            .OrderBy(problem => problem.Kind, StringComparer.Ordinal)
            .ThenBy(problem => problem.Path, ContentPath.Comparer)
            .ThenBy(problem => problem.Message, StringComparer.Ordinal)
            .ToList();
}
