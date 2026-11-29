using System.Collections.Frozen;
using System.Collections.ObjectModel;
using System.Text.Json;
using System.Text.RegularExpressions;
using Pibbo.Domain.Content;
using Pibbo.Domain.Documents;

namespace Pibbo.Domain.Kinds;

/// <summary>
/// Reads fields from a kind file, or from the shared definitions, and records every way they are
/// not well formed. Definitions are read once each; a definition that uses itself is refused.
/// </summary>
internal sealed partial class FieldReader(
    string problemKind,
    List<KindProblem> problems,
    IReadOnlyDictionary<string, JsonElement> definitions,
    FieldReader? shared)
{
    public const int MaxListSize = 1000;
    private const int DefaultListMax = 200;

    private static readonly FrozenSet<string> Common = FrozenSet.Create(StringComparer.Ordinal, "type", "required", "title", "help");

    private static readonly FrozenDictionary<string, FrozenSet<string>> OptionsByType = new Dictionary<string, string[]>
    {
        ["text"] = ["min", "max", "pattern"],
        ["template"] = ["slots", "max"],
        ["key"] = [],
        ["id"] = [],
        ["integer"] = ["min", "max"],
        ["boolean"] = [],
        ["choice"] = ["of"],
        ["recording"] = [],
        ["picture"] = [],
        ["list"] = ["of", "min", "max", "unique"],
        ["object"] = ["fields", "exactlyOne"],
        ["map"] = ["keys", "of", "min", "max", "complete"],
        ["ref"] = ["to", "by", "embed", "keyAs", "pick"],
        ["document"] = ["activity", "kinds"],
    }.ToFrozenDictionary(type => type.Key, type => type.Value.ToFrozenSet(StringComparer.Ordinal), StringComparer.Ordinal);

    private readonly Dictionary<string, Field?> _read = new(StringComparer.Ordinal);
    private readonly HashSet<string> _reading = new(StringComparer.Ordinal);

    public static bool IsFieldName(string? name) => name is not null && FieldName().IsMatch(name);

    public bool Defines(string name) => definitions.ContainsKey(name);

    /// <summary>The definition of that name, read once; null when it is not well formed.</summary>
    public Field? Definition(string name, string usedAt)
    {
        if (_read.TryGetValue(name, out var done))
        {
            return done;
        }

        var path = ContentPath.Field("definitions", name);
        if (!_reading.Add(name))
        {
            Problem(usedAt, "The definitions use each other in a circle.");
            return null;
        }

        var field = Read(definitions[name], path);
        _reading.Remove(name);
        _read[name] = field;
        return field;
    }

    public Field? Read(JsonElement json, string path)
    {
        if (json.ValueKind != JsonValueKind.Object)
        {
            Problem(path, "A field must be an object.");
            return null;
        }

        if (json.TryGetProperty("use", out var use))
        {
            return ReadUse(json, use, path);
        }

        if (!json.TryGetProperty("type", out var typeJson))
        {
            Problem(path, "A field needs a type or a use.");
            return null;
        }

        if (typeJson.ValueKind != JsonValueKind.String || !OptionsByType.TryGetValue(typeJson.GetString()!, out var options))
        {
            Problem(ContentPath.Field(path, "type"), "There is no field type of that name.");
            return null;
        }

        var type = typeJson.GetString()!;
        var wellFormed = true;
        foreach (var property in json.EnumerateObject())
        {
            if (!Common.Contains(property.Name) && !options.Contains(property.Name))
            {
                Problem(ContentPath.Field(path, property.Name), $"A {type} field has no option of that name.");
                wellFormed = false;
            }
        }

        wellFormed &= TryBoolean(json, "required", path, true, out var required);
        wellFormed &= TryText(json, "title", path, out var title);
        wellFormed &= TryText(json, "help", path, out var help);
        Field? field = type switch
        {
            "text" => ReadText(json, path),
            "template" => ReadTemplate(json, path),
            "key" => new KeyField(),
            "id" => new IdField(),
            "integer" => ReadInteger(json, path),
            "boolean" => new BooleanField(),
            "choice" => ReadChoice(json, path),
            "recording" => new RecordingField(),
            "picture" => new PictureField(),
            "list" => ReadList(json, path),
            "object" => ReadObject(json, path),
            "map" => ReadMap(json, path),
            "ref" => ReadRef(json, path),
            _ => ReadDocument(json, path),
        };

        return field is null || !wellFormed ? null : field with { Required = required, Title = title, Help = help };
    }

    /// <summary>A body's or an object's fields, in the order they are written.</summary>
    public ObjectField? ReadFields(JsonElement json, string path, bool allowEmpty)
    {
        if (json.ValueKind != JsonValueKind.Object)
        {
            Problem(path, "Fields must be an object.");
            return null;
        }

        if (!allowEmpty && !json.EnumerateObject().Any())
        {
            Problem(path, "An object needs at least one field.");
            return null;
        }

        var fields = new OrderedDictionary<string, Field>(StringComparer.Ordinal);
        var wellFormed = true;
        foreach (var property in json.EnumerateObject())
        {
            var fieldPath = ContentPath.Field(path, property.Name);
            if (!IsFieldName(property.Name))
            {
                Problem(fieldPath, "A field's name must be a lowercase letter, then letters and digits.");
                wellFormed = false;
                continue;
            }

            var field = Read(property.Value, fieldPath);
            if (field is null)
            {
                wellFormed = false;
                continue;
            }

            fields.TryAdd(property.Name, field);
        }

        return wellFormed ? new ObjectField(new ReadOnlyDictionary<string, Field>(fields), []) : null;
    }

    private Field? ReadUse(JsonElement json, JsonElement use, string path)
    {
        var wellFormed = true;
        foreach (var property in json.EnumerateObject())
        {
            if (property.Name is not ("use" or "required" or "title" or "help"))
            {
                Problem(ContentPath.Field(path, property.Name), "Only required, title and help may be set beside use.");
                wellFormed = false;
            }
        }

        var usePath = ContentPath.Field(path, "use");
        if (use.ValueKind != JsonValueKind.String)
        {
            Problem(usePath, "Use must name a definition.");
            return null;
        }

        var name = use.GetString()!;
        Field? field;
        if (Defines(name))
        {
            field = Definition(name, usePath);
        }
        else if (shared is not null && shared.Defines(name))
        {
            field = shared.Definition(name, usePath);
        }
        else
        {
            Problem(usePath, "There is no definition of that name.");
            return null;
        }

        var hasRequired = json.TryGetProperty("required", out _);
        wellFormed &= TryBoolean(json, "required", path, true, out var required);
        wellFormed &= TryText(json, "title", path, out var title);
        wellFormed &= TryText(json, "help", path, out var help);
        if (field is null || !wellFormed)
        {
            return null;
        }

        return field with
        {
            Required = hasRequired ? required : field.Required,
            Title = title ?? field.Title,
            Help = help ?? field.Help,
        };
    }

    private TextField? ReadText(JsonElement json, string path)
    {
        var wellFormed = TryWhole(json, "min", path, 1, out var min);
        wellFormed &= TryWhole(json, "max", path, ContentText.MaxLength, out var max);
        wellFormed &= TryText(json, "pattern", path, out var source);
        if (wellFormed && min is < 1 or > ContentText.MaxLength)
        {
            Problem(ContentPath.Field(path, "min"), "A text's min must be 1 to 80.");
            wellFormed = false;
        }

        if (wellFormed && max is < 1 or > ContentText.MaxLength)
        {
            Problem(ContentPath.Field(path, "max"), "A text's max must be 1 to 80, never more.");
            wellFormed = false;
        }

        wellFormed &= MinNotOverMax(min, max, path, wellFormed);
        TextPattern? pattern = null;
        if (source is not null)
        {
            pattern = TextPattern.TryCreate(source);
            if (pattern is null)
            {
                Problem(
                    ContentPath.Field(path, "pattern"),
                    "The pattern is not a regular expression the service can match safely: at most 200 characters, with no backreference or lookaround.");
                wellFormed = false;
            }
        }

        return wellFormed ? new TextField((int)min, (int)max, pattern) : null;
    }

    private TemplateField? ReadTemplate(JsonElement json, string path)
    {
        var wellFormed = TryWhole(json, "max", path, ContentText.MaxLength, out var max);
        if (wellFormed && max is < 1 or > ContentText.MaxLength)
        {
            Problem(ContentPath.Field(path, "max"), "A template's max must be 1 to 80, never more.");
            wellFormed = false;
        }

        var slots = new List<string>();
        if (json.TryGetProperty("slots", out var slotsJson))
        {
            var slotsPath = ContentPath.Field(path, "slots");
            if (slotsJson.ValueKind != JsonValueKind.Array)
            {
                Problem(slotsPath, "Slots must be a list of names.");
                return null;
            }

            var index = 0;
            foreach (var slot in slotsJson.EnumerateArray())
            {
                var slotPath = ContentPath.Item(slotsPath, index++);
                if (slot.ValueKind != JsonValueKind.String || !ContentTemplate.IsSlotName(slot.GetString()))
                {
                    Problem(slotPath, "A slot's name must be a lowercase letter, then letters and digits, 32 at most.");
                    wellFormed = false;
                }
                else if (slots.Contains(slot.GetString()!, StringComparer.Ordinal))
                {
                    Problem(slotPath, "A slot is named twice.");
                    wellFormed = false;
                }
                else
                {
                    slots.Add(slot.GetString()!);
                }
            }
        }

        return wellFormed ? new TemplateField(slots.AsReadOnly(), (int)max) : null;
    }

    private IntegerField? ReadInteger(JsonElement json, string path)
    {
        var wellFormed = TryWhole(json, "min", path, 0, out var min);
        wellFormed &= TryWhole(json, "max", path, 1000, out var max);
        wellFormed &= MinNotOverMax(min, max, path, wellFormed);
        return wellFormed ? new IntegerField(min, max) : null;
    }

    private ChoiceField? ReadChoice(JsonElement json, string path)
    {
        var ofPath = ContentPath.Field(path, "of");
        if (!json.TryGetProperty("of", out var of))
        {
            Problem(ofPath, "A choice needs of: its values.");
            return null;
        }

        if (of.ValueKind != JsonValueKind.Array)
        {
            Problem(ofPath, "Of must be a list of values.");
            return null;
        }

        if (of.GetArrayLength() == 0)
        {
            Problem(ofPath, "A choice needs at least one value.");
            return null;
        }

        var values = new List<string>();
        var wellFormed = true;
        var index = 0;
        foreach (var value in of.EnumerateArray())
        {
            var valuePath = ContentPath.Item(ofPath, index++);
            var text = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
            if (!ContentText.HasAllowedLength(text) || !ContentText.HasOnlyAllowedCharacters(text) || !ContentText.HasNoOuterSpace(text))
            {
                Problem(valuePath, "A choice's value must be text from the allow-list.");
                wellFormed = false;
            }
            else if (values.Contains(text!, StringComparer.Ordinal))
            {
                Problem(valuePath, "A value is named twice.");
                wellFormed = false;
            }
            else
            {
                values.Add(text!);
            }
        }

        return wellFormed ? new ChoiceField(values.AsReadOnly()) : null;
    }

    private ListField? ReadList(JsonElement json, string path)
    {
        var ofPath = ContentPath.Field(path, "of");
        Field? of = null;
        var wellFormed = true;
        if (json.TryGetProperty("of", out var ofJson))
        {
            of = Read(ofJson, ofPath);
            wellFormed &= of is not null;
        }
        else
        {
            Problem(ofPath, "A list needs of: the field of each item.");
            wellFormed = false;
        }

        wellFormed &= TrySize(json, path, "list", out var min, out var max);
        var unique = false;
        string? uniqueBy = null;
        if (json.TryGetProperty("unique", out var uniqueJson))
        {
            var uniquePath = ContentPath.Field(path, "unique");
            switch (uniqueJson.ValueKind)
            {
                case JsonValueKind.True:
                    unique = true;
                    break;
                case JsonValueKind.False:
                    break;
                case JsonValueKind.String:
                    uniqueBy = uniqueJson.GetString();
                    if (of is not null && (of is not ObjectField item || !item.Fields.ContainsKey(uniqueBy!)))
                    {
                        Problem(uniquePath, "Unique must name a field of each item.");
                        wellFormed = false;
                    }

                    break;
                default:
                    Problem(uniquePath, "Unique must be true, false or the name of a field of each item.");
                    wellFormed = false;
                    break;
            }
        }

        return wellFormed ? new ListField(of!, min, max, unique, uniqueBy) : null;
    }

    private ObjectField? ReadObject(JsonElement json, string path)
    {
        var fieldsPath = ContentPath.Field(path, "fields");
        if (!json.TryGetProperty("fields", out var fieldsJson))
        {
            Problem(fieldsPath, "An object needs fields.");
            return null;
        }

        var body = ReadFields(fieldsJson, fieldsPath, allowEmpty: false);
        if (!json.TryGetProperty("exactlyOne", out var exactlyOneJson))
        {
            return body;
        }

        var exactlyOnePath = ContentPath.Field(path, "exactlyOne");
        if (exactlyOneJson.ValueKind != JsonValueKind.Array)
        {
            Problem(exactlyOnePath, "ExactlyOne must be a list of field names.");
            return null;
        }

        if (exactlyOneJson.GetArrayLength() < 2)
        {
            Problem(exactlyOnePath, "ExactlyOne needs at least two names.");
            return null;
        }

        var names = new List<string>();
        var wellFormed = true;
        var index = 0;
        foreach (var name in exactlyOneJson.EnumerateArray())
        {
            var namePath = ContentPath.Item(exactlyOnePath, index++);
            var text = name.ValueKind == JsonValueKind.String ? name.GetString()! : null;
            if (text is null || (body is not null && !body.Fields.ContainsKey(text)))
            {
                Problem(namePath, "Each name in exactlyOne must be a field of the object.");
                wellFormed = false;
            }
            else if (names.Contains(text, StringComparer.Ordinal))
            {
                Problem(namePath, "A field is named twice.");
                wellFormed = false;
            }
            else if (body is not null && body.Fields[text].Required)
            {
                Problem(namePath, "A field in exactlyOne must not be required.");
                wellFormed = false;
            }
            else
            {
                names.Add(text);
            }
        }

        return body is not null && wellFormed ? body with { ExactlyOne = names.AsReadOnly() } : null;
    }

    private MapField? ReadMap(JsonElement json, string path)
    {
        var wellFormed = true;
        var keysPath = ContentPath.Field(path, "keys");
        Field? keys = null;
        if (json.TryGetProperty("keys", out var keysJson))
        {
            keys = Read(keysJson, keysPath);
            wellFormed &= keys is not null;
            if (keys is not null and not (TextField or KeyField or IdField or ChoiceField or IntegerField or RefField))
            {
                Problem(keysPath, "A map's keys must be a text, key, id, choice, integer or ref field.");
                wellFormed = false;
            }

            if (keys is RefField { Embed: true })
            {
                Problem(ContentPath.Field(keysPath, "embed"), "A key cannot embed what it refers to.");
                wellFormed = false;
            }
        }
        else
        {
            Problem(keysPath, "A map needs keys: the field each key must pass.");
            wellFormed = false;
        }

        var ofPath = ContentPath.Field(path, "of");
        Field? of = null;
        if (json.TryGetProperty("of", out var ofJson))
        {
            of = Read(ofJson, ofPath);
            wellFormed &= of is not null;
        }
        else
        {
            Problem(ofPath, "A map needs of: the field of each value.");
            wellFormed = false;
        }

        wellFormed &= TrySize(json, path, "map", out var min, out var max);
        wellFormed &= TryBoolean(json, "complete", path, false, out var complete);
        if (complete && keys is not null and not RefField)
        {
            Problem(ContentPath.Field(path, "complete"), "Complete needs keys that are a ref.");
            wellFormed = false;
        }

        return wellFormed ? new MapField(keys!, of!, min, max, complete) : null;
    }

    private RefField? ReadRef(JsonElement json, string path)
    {
        var toPath = ContentPath.Field(path, "to");
        if (!json.TryGetProperty("to", out var toJson))
        {
            Problem(toPath, "A ref needs to: the document and path it refers to.");
            return null;
        }

        var wellFormed = true;
        var to = toJson.ValueKind == JsonValueKind.String ? RefTarget().Match(toJson.GetString()!) : Match.Empty;
        if (!to.Success)
        {
            Problem(toPath, "To must be a document id and a path of field names joined by dots, joined by #.");
            wellFormed = false;
        }

        wellFormed &= TryText(json, "by", path, out var by);
        if (by is not null && !IsFieldName(by))
        {
            Problem(ContentPath.Field(path, "by"), "By must name a field of each item.");
            wellFormed = false;
        }

        wellFormed &= TryBoolean(json, "embed", path, false, out var embed);
        wellFormed &= TryText(json, "keyAs", path, out var keyAs);
        var keyAsPath = ContentPath.Field(path, "keyAs");
        if (keyAs is not null && !embed)
        {
            Problem(keyAsPath, "KeyAs needs embed.");
            wellFormed = false;
        }
        else if (keyAs is not null && !IsFieldName(keyAs))
        {
            Problem(keyAsPath, "KeyAs must be a field name.");
            wellFormed = false;
        }

        var pick = new List<string>();
        if (json.TryGetProperty("pick", out var pickJson))
        {
            var pickPath = ContentPath.Field(path, "pick");
            if (!embed)
            {
                Problem(pickPath, "Pick needs embed.");
                wellFormed = false;
            }
            else if (pickJson.ValueKind != JsonValueKind.Array)
            {
                Problem(pickPath, "Pick must be a list of field names.");
                wellFormed = false;
            }
            else if (pickJson.GetArrayLength() == 0)
            {
                Problem(pickPath, "Pick needs at least one field.");
                wellFormed = false;
            }
            else
            {
                var index = 0;
                foreach (var name in pickJson.EnumerateArray())
                {
                    var namePath = ContentPath.Item(pickPath, index++);
                    var text = name.ValueKind == JsonValueKind.String ? name.GetString() : null;
                    if (!IsFieldName(text))
                    {
                        Problem(namePath, "Each name in pick must be a field name.");
                        wellFormed = false;
                    }
                    else if (pick.Contains(text!, StringComparer.Ordinal))
                    {
                        Problem(namePath, "A field is named twice.");
                        wellFormed = false;
                    }
                    else
                    {
                        pick.Add(text!);
                    }
                }
            }
        }

        if (!wellFormed)
        {
            return null;
        }

        var document = to.Groups["document"].Value;
        return new RefField(document.Length == 0 ? null : document, to.Groups["path"].Value, by, embed, keyAs, pick.AsReadOnly());
    }

    private DocumentField? ReadDocument(JsonElement json, string path)
    {
        var wellFormed = TryBoolean(json, "activity", path, false, out var activity);
        var kinds = new List<string>();
        if (json.TryGetProperty("kinds", out var kindsJson))
        {
            var kindsPath = ContentPath.Field(path, "kinds");
            if (kindsJson.ValueKind != JsonValueKind.Array || kindsJson.GetArrayLength() == 0)
            {
                Problem(kindsPath, "Kinds must be a list of at least one kind.");
                return null;
            }

            var index = 0;
            foreach (var kind in kindsJson.EnumerateArray())
            {
                var kindPath = ContentPath.Item(kindsPath, index++);
                var name = kind.ValueKind == JsonValueKind.String ? kind.GetString() : null;
                if (!ContentId.IsWellFormed(name))
                {
                    Problem(kindPath, "There is no kind of that name.");
                    wellFormed = false;
                }
                else if (kinds.Contains(name!, StringComparer.Ordinal))
                {
                    Problem(kindPath, "A kind is named twice.");
                    wellFormed = false;
                }
                else
                {
                    kinds.Add(name!);
                }
            }
        }

        return wellFormed ? new DocumentField(activity, kinds.AsReadOnly()) : null;
    }

    private bool TrySize(JsonElement json, string path, string type, out int min, out int max)
    {
        var wellFormed = TryWhole(json, "min", path, 0, out var least);
        wellFormed &= TryWhole(json, "max", path, DefaultListMax, out var most);
        min = 0;
        max = 0;
        if (wellFormed && least is < 0 or > MaxListSize)
        {
            Problem(ContentPath.Field(path, "min"), $"A {type}'s min must be 0 or more, and at most 1000.");
            wellFormed = false;
        }

        if (wellFormed && most is < 1 or > MaxListSize)
        {
            Problem(ContentPath.Field(path, "max"), $"A {type}'s max must be 1 to 1000.");
            wellFormed = false;
        }

        wellFormed &= MinNotOverMax(least, most, path, wellFormed);
        if (wellFormed)
        {
            (min, max) = ((int)least, (int)most);
        }

        return wellFormed;
    }

    private bool MinNotOverMax(long min, long max, string path, bool wellFormed)
    {
        if (wellFormed && min > max)
        {
            Problem(ContentPath.Field(path, "min"), "The min must not be more than the max.");
            return false;
        }

        return true;
    }

    private bool TryBoolean(JsonElement json, string name, string path, bool fallback, out bool value)
    {
        value = fallback;
        if (!json.TryGetProperty(name, out var option))
        {
            return true;
        }

        if (option.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            Problem(ContentPath.Field(path, name), $"{Capital(name)} must be true or false.");
            return false;
        }

        value = option.ValueKind == JsonValueKind.True;
        return true;
    }

    private bool TryText(JsonElement json, string name, string path, out string? value)
    {
        value = null;
        if (!json.TryGetProperty(name, out var option))
        {
            return true;
        }

        if (option.ValueKind != JsonValueKind.String)
        {
            Problem(ContentPath.Field(path, name), $"{Capital(name)} must be text.");
            return false;
        }

        value = option.GetString();
        return true;
    }

    private bool TryWhole(JsonElement json, string name, string path, long fallback, out long value)
    {
        value = fallback;
        if (!json.TryGetProperty(name, out var option))
        {
            return true;
        }

        if (!JsonWhole.TryRead(option, out value))
        {
            Problem(ContentPath.Field(path, name), $"{Capital(name)} must be a whole number.");
            return false;
        }

        return true;
    }

    private void Problem(string path, string message) => problems.Add(new KindProblem(problemKind, path, message));

    private static string Capital(string name) => char.ToUpperInvariant(name[0]) + name[1..];

    [GeneratedRegex(@"\A[a-z][A-Za-z0-9]{0,63}\z", RegexOptions.CultureInvariant)]
    private static partial Regex FieldName();

    [GeneratedRegex(
        @"\A(?<document>[a-z0-9-]{1,64})?#(?<path>[a-z][A-Za-z0-9]{0,63}(\.[a-z][A-Za-z0-9]{0,63})*)\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex RefTarget();
}
