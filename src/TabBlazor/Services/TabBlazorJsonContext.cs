using System.Text.Json;
using System.Text.Json.Serialization;

namespace TabBlazor;

internal sealed record MarkdownClientOptions(int DebounceMs, string MaxHeight, bool Locked, string LinkText, string ImageText, string ColumnText, bool Hybrid);

internal sealed record MarkdownTableWrite(bool Found, int Start, int End, string Text, string Indent, string[][] Rows);

internal sealed record PopperJsOptions(string Placement, string Strategy, int Offset);

internal sealed record AnchoredJsOptions(string Placement, int Offset);

internal sealed record ConfettiJsOptions(int Count, int Duration, double Speed, IReadOnlyList<string> Colors);

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(MarkdownEditor.TablePaste))]
[JsonSerializable(typeof(MarkdownClientOptions))]
[JsonSerializable(typeof(MarkdownTableWrite))]
[JsonSerializable(typeof(PopperJsOptions))]
[JsonSerializable(typeof(AnchoredJsOptions))]
[JsonSerializable(typeof(ConfettiJsOptions))]
[JsonSerializable(typeof(ScrollIntoViewOptions))]
internal partial class TabBlazorJsonContext : JsonSerializerContext;
