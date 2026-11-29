using System.Text.Json;
using Pibbo.Domain.Assets;
using Pibbo.Domain.Content;
using Pibbo.Domain.Documents;
using Pibbo.Domain.Kinds;
using ContentSet = Pibbo.Domain.Documents.ContentSet;

namespace Pibbo.Domain.Checking;

/// <summary>
/// The one check content passes before it is saved or published: each document against its kind,
/// the files and entries it names, and then the kind's rules. It reads nothing but the set it is
/// given, does a bounded amount of work on any body, and never throws for content.
/// </summary>
public sealed class ContentChecker(KindCatalog kinds, RuleLibrary rules)
{
    /// <summary>How deeply a body's objects and lists may nest, the body itself counted.</summary>
    public const int MaxDepth = 16;

    /// <summary>How many values a body may hold.</summary>
    public const int MaxNodes = 5000;

    /// <summary>
    /// How many values a document may hold once its embedded entries are filled in: the most the
    /// resolver builds, so checked content is always served whole.
    /// </summary>
    public const int MaxServedValues = 100_000;

    /// <summary>Every problem of every document in the set, by document id and then path.</summary>
    public IReadOnlyList<ContentProblem> Check(ContentSet set)
    {
        ArgumentNullException.ThrowIfNull(set);
        var context = new CheckContext(kinds, set);
        var problems = new List<ContentProblem>();
        foreach (var document in set.Documents.Values)
        {
            problems.AddRange(CheckDocument(context, document));
        }

        return Sorted(problems);
    }

    /// <summary>The problems of one document of the set.</summary>
    public IReadOnlyList<ContentProblem> Check(ContentSet set, string documentId)
    {
        ArgumentNullException.ThrowIfNull(set);
        if (set.Find(documentId) is not { } document)
        {
            return [new ContentProblem(documentId, string.Empty, ContentCodes.DocumentMissing, "There is no document with this id.")];
        }

        return Sorted(CheckDocument(new CheckContext(kinds, set), document));
    }

    internal static bool IsWithinBounds(JsonElement body)
    {
        var nodes = 0;
        var pending = new Stack<(JsonElement Value, int Depth)>([(body, 1)]);
        while (pending.TryPop(out var next))
        {
            if (++nodes > MaxNodes)
            {
                return false;
            }

            if (next.Value.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
            {
                continue;
            }

            if (next.Depth > MaxDepth)
            {
                return false;
            }

            if (next.Value.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in next.Value.EnumerateObject())
                {
                    pending.Push((property.Value, next.Depth + 1));
                }
            }
            else
            {
                foreach (var item in next.Value.EnumerateArray())
                {
                    pending.Push((item, next.Depth + 1));
                }
            }
        }

        return true;
    }

    /// <summary>Whether a body can be read at all: within the bounds, and every name and text valid Unicode.</summary>
    internal static bool IsReadable(JsonElement body) => IsWithinBounds(body) && FirstInvalidText(body) is null;

    /// <summary>
    /// The path of the first name or text that is not valid Unicode (a lone surrogate), or null.
    /// A bad name is reported at the object that holds it. Asked only of a body within the bounds.
    /// </summary>
    internal static string? FirstInvalidText(JsonElement body)
    {
        var pending = new Stack<(JsonElement Value, string Path)>([(body, string.Empty)]);
        while (pending.TryPop(out var next))
        {
            try
            {
                switch (next.Value.ValueKind)
                {
                    case JsonValueKind.String:
                        _ = next.Value.GetString();
                        break;
                    case JsonValueKind.Object:
                        foreach (var property in next.Value.EnumerateObject())
                        {
                            pending.Push((property.Value, ContentPath.Field(next.Path, property.Name)));
                        }

                        break;
                    case JsonValueKind.Array:
                        var index = 0;
                        foreach (var item in next.Value.EnumerateArray())
                        {
                            pending.Push((item, ContentPath.Item(next.Path, index++)));
                        }

                        break;
                }
            }
            catch (InvalidOperationException)
            {
                return next.Path;
            }
        }

        return null;
    }

    private List<ContentProblem> CheckDocument(CheckContext context, ContentDocument document)
    {
        var problems = new List<ContentProblem>();
        void Problem(string path, string code, string message) => problems.Add(new ContentProblem(document.Id, path, code, message));

        if (!ContentId.IsWellFormed(document.Id))
        {
            Problem(string.Empty, ContentCodes.IdMalformed, "A document's id must be lowercase letters, digits and hyphens, 1 to 64 of them.");
        }

        if (kinds.Find(document.Kind) is not { } kind)
        {
            Problem(string.Empty, ContentCodes.KindUnknown, "There is no kind of that name.");
            return problems;
        }

        if (kind.Singleton is { } singleton && !string.Equals(document.Id, singleton, StringComparison.Ordinal))
        {
            Problem(string.Empty, ContentCodes.Singleton, "A document of this kind may have only the id its kind names.");
        }
        else if (kinds.SingletonOf(document.Id) is { } owner && owner != kind)
        {
            Problem(string.Empty, ContentCodes.Singleton, "This id belongs to the document of another kind.");
        }

        if (!IsWithinBounds(document.Body))
        {
            Problem(string.Empty, ContentCodes.Type, $"A body may nest at most {MaxDepth} deep and hold at most {MaxNodes} values.");
            return problems;
        }

        if (FirstInvalidText(document.Body) is { } invalid)
        {
            Problem(invalid, ContentCodes.Type, "Text must be valid Unicode.");
            return problems;
        }

        new FieldWalk(context, document, problems).Object(kind.Body, document.Body, string.Empty);
        if (problems.Count > 0)
        {
            return problems;
        }

        if (context.Sizes.Of(kind.Body, document.Body, document.Id) > MaxServedValues)
        {
            Problem(string.Empty, ContentCodes.Type, $"Filled in, this document would hold more than {MaxServedValues} values: it must embed fewer entries.");
            return problems;
        }

        foreach (var use in kind.Rules)
        {
            if (rules.Find(use.Rule) is { } rule)
            {
                problems.AddRange(rule.Check(new RuleContext(context.Set, document, kind, use.Options)));
            }
        }

        return problems;
    }

    private static List<ContentProblem> Sorted(IEnumerable<ContentProblem> problems) =>
        problems
            .Distinct()
            .OrderBy(problem => problem.Document, StringComparer.Ordinal)
            .ThenBy(problem => problem.Path, ContentPath.Comparer)
            .ThenBy(problem => problem.Code, StringComparer.Ordinal)
            .ThenBy(problem => problem.Message, StringComparer.Ordinal)
            .ToList();

    private sealed class CheckContext
    {
        private readonly Dictionary<(RefField Reference, string Kind), string?> _fits = [];

        /// <summary>The set, less any document that cannot be read: nothing refers into one, and no rule reads it.</summary>
        public CheckContext(KindCatalog kinds, ContentSet set)
        {
            var unreadable = set.Documents.Values.Where(document => !IsReadable(document.Body)).Select(document => document.Id).ToList();
            Set = unreadable.Count == 0 ? set : set.With([], unreadable);
            Kinds = kinds;
            Entries = new Entries(kinds, Set);
            Cycles = new EmbedCycles(Entries);
            Sizes = new ServedSize(Entries);
        }

        public ContentSet Set { get; }

        public KindCatalog Kinds { get; }

        public Entries Entries { get; }

        public EmbedCycles Cycles { get; }

        public ServedSize Sizes { get; }

        /// <summary>
        /// Why a reference does not fit the kind of the document it points into (its by, keyAs or
        /// pick), or null when it does. A ref into a document no singleton names can only be
        /// checked here, once its document is known; the answer is kept per reference and kind.
        /// </summary>
        public string? Misfit(RefField reference, EntryContainer target)
        {
            if (_fits.TryGetValue((reference, target.Document.Kind), out var known))
            {
                return known;
            }

            var misfit = Kinds.Find(target.Document.Kind) is { } kind
                ? KindCatalog.CheckTarget(reference, kind.Body, string.Empty).Select(problem => problem.Message).FirstOrDefault()
                : null;
            _fits[(reference, target.Document.Kind)] = misfit;
            return misfit;
        }
    }

    /// <summary>Walks one body with its kind's fields, recording each problem where it is.</summary>
    private sealed class FieldWalk(CheckContext context, ContentDocument document, List<ContentProblem> problems)
    {
        private void Problem(string path, string code, string message) => problems.Add(new ContentProblem(document.Id, path, code, message));

        public void Value(Field field, JsonElement value, string path)
        {
            switch (field)
            {
                case TextField text:
                    Text(text, value, path);
                    break;
                case TemplateField template:
                    Template(template, value, path);
                    break;
                case KeyField:
                    if (String(value, path, "This must be a key.") is { } key && !ContentKey.IsWellFormed(key))
                    {
                        Problem(path, ContentCodes.KeyMalformed, "A key must be a lowercase letter or digit, then lowercase letters, digits, _ and -, 64 at most.");
                    }

                    break;
                case IdField:
                    if (String(value, path, "This must be an id.") is { } id && !ContentId.IsWellFormed(id))
                    {
                        Problem(path, ContentCodes.IdMalformed, "An id must be lowercase letters, digits and hyphens, 1 to 64 of them.");
                    }

                    break;
                case IntegerField integer:
                    Integer(integer, value, path);
                    break;
                case BooleanField:
                    if (value.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                    {
                        Problem(path, ContentCodes.Type, "This must be true or false.");
                    }

                    break;
                case ChoiceField choice:
                    if (String(value, path, "This must be one of the kind's values.") is { } chosen && !choice.Of.Contains(chosen, StringComparer.Ordinal))
                    {
                        Problem(path, ContentCodes.Choice, "This must be one of the values the kind names.");
                    }

                    break;
                case RecordingField:
                    Asset(value, path, AssetPath.Recordings, "recording");
                    break;
                case PictureField:
                    Asset(value, path, AssetPath.Pictures, "picture");
                    break;
                case ListField list:
                    List(list, value, path);
                    break;
                case ObjectField obj:
                    Object(obj, value, path);
                    break;
                case MapField map:
                    Map(map, value, path);
                    break;
                case RefField reference:
                    Reference(reference, value, path);
                    break;
                case DocumentField documentField:
                    Document(documentField, value, path);
                    break;
                default:
                    throw new InvalidOperationException($"The checker has no case for {field.Type} fields.");
            }
        }

        public void Object(ObjectField field, JsonElement value, string path)
        {
            if (value.ValueKind != JsonValueKind.Object)
            {
                Problem(path, ContentCodes.Type, "This must be an object.");
                return;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in value.EnumerateObject())
            {
                var childPath = ContentPath.Field(path, property.Name);
                if (!seen.Add(property.Name))
                {
                    Problem(childPath, ContentCodes.Type, "This field is given twice.");
                    continue;
                }

                if (!field.Fields.TryGetValue(property.Name, out var child))
                {
                    Problem(childPath, ContentCodes.FieldUnknown, "The kind names no field of this name.");
                    continue;
                }

                Value(child, property.Value, childPath);
            }

            foreach (var (name, child) in field.Fields)
            {
                if (child.Required && !seen.Contains(name))
                {
                    Problem(ContentPath.Field(path, name), ContentCodes.FieldMissing, "This field is needed.");
                }
            }

            if (field.ExactlyOne.Count > 0 && field.ExactlyOne.Count(seen.Contains) != 1)
            {
                Problem(path, ContentCodes.ExactlyOne, $"Exactly one of {string.Join(" and ", field.ExactlyOne)} is needed.");
            }
        }

        private void Text(TextField field, JsonElement value, string path)
        {
            if (String(value, path, "This must be text.") is not { } text)
            {
                return;
            }

            var length = ContentText.LengthOf(text);
            if (length < field.Min || length > field.Max)
            {
                Problem(path, ContentCodes.TextLength, $"Text here must be {field.Min} to {field.Max} characters.");
            }

            if (!ContentText.HasOnlyAllowedCharacters(text))
            {
                Problem(path, ContentCodes.TextCharacters, $"Text may hold only {ContentText.Allowed}.");
            }
            else if (!ContentText.HasNoOuterSpace(text))
            {
                Problem(path, ContentCodes.TextCharacters, "Text may not begin or end with a space.");
            }
            else if (field.Pattern is { } pattern && length <= field.Max && !pattern.IsMatch(text))
            {
                Problem(path, ContentCodes.TextPattern, "Text here must match the kind's pattern.");
            }
        }

        private void Template(TemplateField field, JsonElement value, string path)
        {
            if (String(value, path, "This must be text.") is not { } text)
            {
                return;
            }

            var length = ContentText.LengthOf(text);
            if (length < 1 || length > field.Max)
            {
                Problem(path, ContentCodes.TextLength, $"Text here must be 1 to {field.Max} characters.");
            }

            var reading = ContentTemplate.Read(text);
            if (!ContentText.HasOnlyAllowedCharacters(reading.Literal))
            {
                Problem(path, ContentCodes.TextCharacters, $"Text may hold only {ContentText.Allowed}, and slots in braces.");
            }
            else if (!ContentText.HasNoOuterSpace(text))
            {
                Problem(path, ContentCodes.TextCharacters, "Text may not begin or end with a space.");
            }

            if (!reading.SlotsWellFormed || reading.Slots.Any(slot => !field.Slots.Contains(slot, StringComparer.Ordinal)))
            {
                var allowed = field.Slots.Count == 0 ? "none" : string.Join(", ", field.Slots);
                Problem(path, ContentCodes.TemplateSlot, $"A slot here must be one the kind declares: {allowed}.");
            }
        }

        private void Integer(IntegerField field, JsonElement value, string path)
        {
            if (!JsonWhole.TryRead(value, out var number))
            {
                Problem(path, ContentCodes.Type, "This must be a whole number.");
            }
            else if (number < field.Min || number > field.Max)
            {
                Problem(path, ContentCodes.NumberRange, $"This must be from {field.Min} to {field.Max}.");
            }
            else if (JsonWhole.IsMinusZero(value))
            {
                Problem(path, ContentCodes.Type, "Zero must be written 0.");
            }
        }

        private void Asset(JsonElement value, string path, string folder, string name)
        {
            if (String(value, path, $"This must be the path of a {name}.") is not { } asset)
            {
                return;
            }

            var wellFormed = AssetPath.IsWellFormed(asset)
                && asset.StartsWith($"/{folder}/", StringComparison.Ordinal)
                && MediaType.ForExtension(AssetPath.ExtensionOf(asset)) is { } type
                && type.Folder == folder;
            if (!wellFormed)
            {
                Problem(path, ContentCodes.AssetPath, $"This must be the path of a {name}: /{folder}/, then lowercase names, ending in a {name}'s extension.");
            }
            else if (!context.Set.Assets.Contains(asset))
            {
                Problem(path, ContentCodes.AssetMissing, $"No {name} is in the library at this path.");
            }
        }

        private void List(ListField field, JsonElement value, string path)
        {
            if (value.ValueKind != JsonValueKind.Array)
            {
                Problem(path, ContentCodes.Type, "This must be a list.");
                return;
            }

            var count = value.GetArrayLength();
            if (count < field.Min || count > field.Max)
            {
                Problem(path, ContentCodes.ListSize, $"This list must hold {field.Min} to {field.Max} items.");
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            var index = 0;
            foreach (var item in value.EnumerateArray())
            {
                var itemPath = ContentPath.Item(path, index++);
                Value(field.Of, item, itemPath);
                if (field.Unique && !seen.Add(CanonicalJson.Write(item)))
                {
                    Problem(itemPath, ContentCodes.ListUnique, "This item is in the list already.");
                }
                else if (field.UniqueBy is { } by
                    && item.ValueKind == JsonValueKind.Object
                    && item.TryGetProperty(by, out var key)
                    && !seen.Add(CanonicalJson.Write(key)))
                {
                    Problem(ContentPath.Field(itemPath, by), ContentCodes.ListUnique, $"Another item in the list has the same {by}.");
                }
            }
        }

        private void Map(MapField field, JsonElement value, string path)
        {
            if (value.ValueKind != JsonValueKind.Object)
            {
                Problem(path, ContentCodes.Type, "This must be an object of entries by key.");
                return;
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in value.EnumerateObject())
            {
                var entryPath = ContentPath.Field(path, property.Name);
                if (!seen.Add(property.Name))
                {
                    Problem(entryPath, ContentCodes.Type, "This key is given twice.");
                    continue;
                }

                Key(field.Keys, property.Name, entryPath);
                Value(field.Of, property.Value, entryPath);
            }

            if (seen.Count < field.Min || seen.Count > field.Max)
            {
                Problem(path, ContentCodes.MapSize, $"This must hold {field.Min} to {field.Max} entries.");
            }

            if (field is { Complete: true, Keys: RefField keys })
            {
                if (context.Entries.Find(keys, document.Id, out var documentMissing) is not { } target)
                {
                    Problem(path, ContentCodes.ReferenceMissing, Missing(documentMissing, nothingToReferTo: true));
                    return;
                }

                foreach (var key in target.Keys.Where(key => !seen.Contains(key)))
                {
                    Problem(ContentPath.Field(path, key), ContentCodes.MapIncomplete, "Every entry this map's keys refer to needs an entry here.");
                }
            }
        }

        private void Key(Field field, string key, string path)
        {
            switch (field)
            {
                case TextField text:
                    if (!ContentText.HasAllowedLength(key)
                        || ContentText.LengthOf(key) < text.Min
                        || ContentText.LengthOf(key) > text.Max
                        || !ContentText.HasOnlyAllowedCharacters(key)
                        || !ContentText.HasNoOuterSpace(key)
                        || (text.Pattern is { } pattern && !pattern.IsMatch(key)))
                    {
                        Problem(path, ContentCodes.MapKey, $"A key here must be text of {text.Min} to {text.Max} allowed characters that matches the kind.");
                    }

                    break;
                case KeyField when !ContentKey.IsWellFormed(key):
                    Problem(path, ContentCodes.MapKey, "A key here must be a lowercase letter or digit, then lowercase letters, digits, _ and -, 64 at most.");
                    break;
                case IdField when !ContentId.IsWellFormed(key):
                    Problem(path, ContentCodes.MapKey, "A key here must be an id: lowercase letters, digits and hyphens, 1 to 64 of them.");
                    break;
                case ChoiceField choice when !choice.Of.Contains(key, StringComparer.Ordinal):
                    Problem(path, ContentCodes.MapKey, "A key here must be one of the values the kind names.");
                    break;
                case IntegerField integer when !IsDecimal(key, integer):
                    Problem(path, ContentCodes.MapKey, $"A key here must be a whole number from {integer.Min} to {integer.Max}, in decimal digits.");
                    break;
                case RefField reference:
                    var target = context.Entries.Find(reference, document.Id, out var documentMissing);
                    if (target is null || !target.TryGet(key, out _))
                    {
                        Problem(path, ContentCodes.ReferenceMissing, Missing(documentMissing, target is null));
                    }
                    else
                    {
                        Fits(reference, target, key, path);
                    }

                    break;
            }
        }

        private void Reference(RefField field, JsonElement value, string path)
        {
            if (Entries.KeyOf(value) is not { } key)
            {
                Problem(path, ContentCodes.Type, "This must be the key of an entry.");
                return;
            }

            var target = context.Entries.Find(field, document.Id, out var documentMissing);
            if (target is null || !target.TryGet(key, out var entry))
            {
                Problem(path, ContentCodes.ReferenceMissing, Missing(documentMissing, target is null));
                return;
            }

            if (value.ValueKind == JsonValueKind.Number && target.KeyField is not IntegerField)
            {
                Problem(path, ContentCodes.Type, "This must be the key of an entry, written as text: these keys are not numbers.");
                return;
            }

            if (!Fits(field, target, key, path))
            {
                return;
            }

            if (field.Embed && context.Cycles.Cycles(target, key, entry))
            {
                Problem(path, ContentCodes.ReferenceCycle, "Filling this entry in would go round in a circle, or deeper than 16 entries.");
            }
        }

        /// <summary>Whether a reference fits the kind it points into and names one entry; a problem where not.</summary>
        private bool Fits(RefField reference, EntryContainer target, string key, string path)
        {
            if (context.Misfit(reference, target) is { } misfit)
            {
                Problem(path, ContentCodes.Type, $"The kind of the document this refers to does not fit this reference. {misfit}");
                return false;
            }

            if (target.IsRepeated(key))
            {
                Problem(path, ContentCodes.ListUnique, "More than one item of the list this refers to has this key, so it names no one entry.");
                return false;
            }

            return true;
        }

        private void Document(DocumentField field, JsonElement value, string path)
        {
            if (String(value, path, "This must be the id of a document.") is not { } id)
            {
                return;
            }

            if (!ContentId.IsWellFormed(id))
            {
                Problem(path, ContentCodes.IdMalformed, "An id must be lowercase letters, digits and hyphens, 1 to 64 of them.");
            }
            else if (context.Set.Find(id) is not { } target)
            {
                Problem(path, ContentCodes.DocumentMissing, "There is no document with this id.");
            }
            else if (field.Activity && context.Kinds.Find(target.Kind) is not { IsActivity: true })
            {
                Problem(path, ContentCodes.DocumentKind, "This must be the id of an activity.");
            }
            else if (field.Kinds.Count > 0 && !field.Kinds.Contains(target.Kind, StringComparer.Ordinal))
            {
                Problem(path, ContentCodes.DocumentKind, $"This must be the id of a document of kind {string.Join(" or ", field.Kinds)}.");
            }
        }

        private string? String(JsonElement value, string path, string message)
        {
            if (value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }

            Problem(path, ContentCodes.Type, message);
            return null;
        }

        private static string Missing(bool documentMissing, bool nothingToReferTo) =>
            documentMissing ? "The document this refers to is not there."
            : nothingToReferTo ? "The document this refers to has no entries at that path."
            : "There is no entry with this key in the document this refers to.";

        private static bool IsDecimal(string key, IntegerField field)
        {
            var digits = key.StartsWith('-') ? key[1..] : key;
            return digits.Length is > 0 and < 19
                && digits.All(char.IsAsciiDigit)
                && (digits.Length == 1 || digits[0] != '0')
                && key != "-0"
                && long.TryParse(key, System.Globalization.NumberStyles.AllowLeadingSign, System.Globalization.CultureInfo.InvariantCulture, out var number)
                && number >= field.Min
                && number <= field.Max;
        }
    }
}
