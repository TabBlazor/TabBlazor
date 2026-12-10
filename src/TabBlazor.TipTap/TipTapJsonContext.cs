using System.Text.Json;
using System.Text.Json.Serialization;

namespace TabBlazor;

internal sealed record RichTextClientOptions(
    string ScriptUrl,
    IList<string> ExtensionModules,
    string SetupKey,
    string MarkdownScriptUrl,
    string Format,
    int DebounceMs,
    bool Locked,
    string? Placeholder,
    string? LabelId,
    bool Invalid,
    int? MaxLength,
    bool Uploads,
    RichTextClientExtensions Extensions,
    IReadOnlyList<string> CustomExtensions,
    JsonElement? ExtensionOptions,
    RichTextClientMention Mention,
    RichTextClientTexts Texts);

internal sealed record RichTextClientExtensions(bool Basic, bool Underline, bool Image, bool Table, bool TaskList, bool TextAlign, bool Highlight, bool Typography, bool Mention);

internal sealed record RichTextClientMention(string Trigger, int MinChars, int DebounceMs);

internal sealed record RichTextClientTexts(string NoMentionMatches, string CharacterCount, string TableSize);

internal sealed record RichTextUploadPlaceholder(string Token, string Label);

internal sealed record RichTextUploadContent(string Url, string Text, bool Embed);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(RichTextClientOptions))]
[JsonSerializable(typeof(List<RichTextUploadPlaceholder>))]
[JsonSerializable(typeof(RichTextUploadContent))]
[JsonSerializable(typeof(IReadOnlyList<RichTextMention>))]
internal partial class TipTapJsonContext : JsonSerializerContext;
