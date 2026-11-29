namespace Pibbo.Domain.Documents;

/// <summary>The stable codes a content problem carries, so a screen or a test can branch on why.</summary>
public static class ContentCodes
{
    public const string KindUnknown = "kind-unknown";
    public const string IdMalformed = "id-malformed";
    public const string Singleton = "singleton";
    public const string FieldUnknown = "field-unknown";
    public const string FieldMissing = "field-missing";
    public const string Type = "type";
    public const string TextLength = "text-length";
    public const string TextCharacters = "text-characters";
    public const string TextPattern = "text-pattern";
    public const string TemplateSlot = "template-slot";
    public const string KeyMalformed = "key-malformed";
    public const string NumberRange = "number-range";
    public const string Choice = "choice";
    public const string ListSize = "list-size";
    public const string ListUnique = "list-unique";
    public const string MapSize = "map-size";
    public const string MapKey = "map-key";
    public const string MapIncomplete = "map-incomplete";
    public const string ExactlyOne = "exactly-one";
    public const string AssetPath = "asset-path";
    public const string AssetMissing = "asset-missing";
    public const string ReferenceMissing = "reference-missing";
    public const string ReferenceCycle = "reference-cycle";
    public const string DocumentMissing = "document-missing";
    public const string DocumentKind = "document-kind";
    public const string RuleOrdered = "rule-ordered";
    public const string RuleNumbersRecorded = "rule-numbers-recorded";
    public const string RuleCovers = "rule-covers";
    public const string RuleWordSpelling = "rule-word-spelling";
    public const string RuleWordsHaveSounds = "rule-words-have-sounds";
    public const string RuleSpellableWords = "rule-spellable-words";
    public const string RuleStoryHoldsWords = "rule-story-holds-words";
    public const string RuleRhymeEndings = "rule-rhyme-endings";
    public const string RuleSentenceTiles = "rule-sentence-tiles";
}
