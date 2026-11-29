namespace Pibbo.Domain.Kinds;

/// <summary>
/// One field of a kind: what a value must be. Every field may be optional and carry a title and
/// help for an editor's form; each type adds its own options.
/// </summary>
public abstract record Field
{
    public bool Required { get; init; } = true;

    public string? Title { get; init; }

    public string? Help { get; init; }

    /// <summary>The type's name, as a kind file writes it.</summary>
    public abstract string Type { get; }
}

/// <summary>Text a child is shown: from the allow-list, within its length, and matching its pattern when it has one.</summary>
public sealed record TextField(int Min, int Max, TextPattern? Pattern) : Field
{
    public override string Type => "text";
}

/// <summary>Text with named slots, <c>Yes! {answer} toys.</c>, that may name only the slots it declares.</summary>
public sealed record TemplateField(IReadOnlyList<string> Slots, int Max) : Field
{
    public override string Type => "template";
}

/// <summary>A short name, such as the key of a sound.</summary>
public sealed record KeyField : Field
{
    public override string Type => "key";
}

/// <summary>A content id.</summary>
public sealed record IdField : Field
{
    public override string Type => "id";
}

/// <summary>A whole number within a range.</summary>
public sealed record IntegerField(long Min, long Max) : Field
{
    public override string Type => "integer";
}

/// <summary>True or false.</summary>
public sealed record BooleanField : Field
{
    public override string Type => "boolean";
}

/// <summary>One of a closed set of words.</summary>
public sealed record ChoiceField(IReadOnlyList<string> Of) : Field
{
    public override string Type => "choice";
}

/// <summary>The path of a recording in the asset library.</summary>
public sealed record RecordingField : Field
{
    public override string Type => "recording";
}

/// <summary>The path of a picture in the asset library.</summary>
public sealed record PictureField : Field
{
    public override string Type => "picture";
}

/// <summary>An ordered list, within its size, its items unique as a whole or by one of their fields when asked.</summary>
public sealed record ListField(Field Of, int Min, int Max, bool Unique, string? UniqueBy) : Field
{
    public override string Type => "list";
}

/// <summary>Named fields, in the order the kind declares them; of those in <see cref="ExactlyOne"/>, exactly one is given.</summary>
public sealed record ObjectField(IReadOnlyDictionary<string, Field> Fields, IReadOnlyList<string> ExactlyOne) : Field
{
    public override string Type => "object";
}

/// <summary>Entries by key: each key passes <see cref="Keys"/> and each value <see cref="Of"/>.</summary>
public sealed record MapField(Field Keys, Field Of, int Min, int Max, bool Complete) : Field
{
    public override string Type => "map";
}

/// <summary>
/// The key of an entry in a document: of the map at <see cref="Path"/>, or of the list there by
/// its item field <see cref="By"/>. <see cref="Document"/> is null for the same document.
/// </summary>
public sealed record RefField(string? Document, string Path, string? By, bool Embed, string? KeyAs, IReadOnlyList<string> Pick) : Field
{
    public override string Type => "ref";
}

/// <summary>The id of a document, of an activity kind or of the named kinds when asked.</summary>
public sealed record DocumentField(bool Activity, IReadOnlyList<string> Kinds) : Field
{
    public override string Type => "document";
}
