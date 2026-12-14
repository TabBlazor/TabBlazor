#nullable enable
using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace TabBlazor;

public partial class DataView<TItem>
{
    private PersistingComponentStateSubscription? persistingSubscription;

    /// <summary>
    /// Saves the first page in the prerendered page, so the interactive view shows it without a second query. Give
    /// the source-generated JSON metadata of the row type, for example <c>AppJsonContext.Default.Order</c>; the JSON
    /// source generator then checks at build time that the row type can be serialized. Setting it also loads during
    /// prerendering (see <see cref="PrerenderLoad"/>). The saved page is used only when the interactive view starts with
    /// the same paging, sort, search and filters. When the page cannot be saved or read, the view loads it as usual.
    /// Give views of the same row type on one page their own <see cref="Id"/>.
    /// </summary>
    [Parameter] public JsonTypeInfo<TItem>? PersistWith { get; set; }

    private bool LoadsDuringPrerender => PrerenderLoad || PersistWith != null;

    private string PersistKey => $"TabBlazor.DataView.{Id ?? typeof(TItem).FullName}";

    private PersistentComponentState? PersistentState => Services.GetService<PersistentComponentState>();

    private void OnInitializedPersistence()
    {
        if (PersistWith != null && !RendererInfo.IsInteractive && PersistentState is { } state)
        {
            persistingSubscription = state.RegisterOnPersisting(PersistFirstPage);
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The persisted value is a string, which JSON serializes without reflection. The rows are serialized with the JsonTypeInfo that the app gives.")]
    private Task PersistFirstPage()
    {
        if (PersistWith is not { } typeInfo || !engine.HasLoaded || engine.Error != null || PersistentState is not { } state)
        {
            return Task.CompletedTask;
        }

        try
        {
            var buffer = new ArrayBufferWriter<byte>();
            using (var writer = new Utf8JsonWriter(buffer))
            {
                writer.WriteStartObject();
                writer.WriteString("state", StateFingerprint());
                if (engine.TotalCount is { } total)
                {
                    writer.WriteNumber("total", total);
                }

                writer.WriteString("cursor", engine.NextCursor);
                writer.WriteString("start", engine.StartCursor);
                writer.WriteStartArray("items");
                foreach (var item in engine.Items)
                {
                    JsonSerializer.Serialize(writer, item, typeInfo);
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            state.PersistAsJson(PersistKey, System.Text.Encoding.UTF8.GetString(buffer.WrittenSpan));
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "DataView could not save the prerendered page. The interactive view loads it again.");
        }

        return Task.CompletedTask;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "The persisted value is a string, which JSON serializes without reflection. The rows are serialized with the JsonTypeInfo that the app gives.")]
    private DataPage<TItem>? TakePersistedFirstPage()
    {
        if (PersistWith is not { } typeInfo || !RendererInfo.IsInteractive || PersistentState is not { } state ||
            !state.TryTakeFromJson<string>(PersistKey, out var saved) || saved == null)
        {
            return null;
        }

        try
        {
            using var json = JsonDocument.Parse(saved);
            var root = json.RootElement;
            if (root.GetProperty("state").GetString() != StateFingerprint())
            {
                return null;
            }

            var items = root.GetProperty("items").EnumerateArray().Select(e => e.Deserialize(typeInfo)!).ToList();
            int? total = root.TryGetProperty("total", out var totalElement) ? totalElement.GetInt32() : null;
            var start = root.TryGetProperty("start", out var startElement) ? startElement.GetString() : null;
            return new DataPage<TItem>(items, total, root.GetProperty("cursor").GetString(), start);
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "DataView could not read the prerendered page. It loads the page again.");
            return null;
        }
    }

    private string StateFingerprint() => JsonSerializer.Serialize(engine.GetState(), DataViewJsonContext.Default.DataViewState);
}
