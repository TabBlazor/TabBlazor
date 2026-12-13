#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace TabBlazor.Tests.Components.DataViews
{
    [JsonSerializable(typeof(Row))]
    internal partial class PersistenceTestJsonContext : JsonSerializerContext;

    public class DataViewPersistenceTests : TabBlazorTestContext
    {
        private readonly Dictionary<string, byte[]> savedState = [];

        private Task<string> PrerenderWithPersistenceAsync(int pageSize = 25) =>
            PrerenderAsync(PersistenceTestJsonContext.Default.Row, pageSize);

        private async Task<string> PrerenderAsync(JsonTypeInfo<Row> persistWith, int pageSize = 25)
        {
            var persistence = new ComponentStatePersistenceManager(NullLogger<ComponentStatePersistenceManager>.Instance);
            await using var prerender = new BunitContext();
            prerender.Services.AddTabBlazor();
            prerender.Services.AddSingleton(persistence.State);
            prerender.JSInterop.Mode = JSRuntimeMode.Loose;
            prerender.SetRendererInfo(new RendererInfo("Static", false));
            var cut = prerender.Render<DataView<Row>>(p => p
                .Add(x => x.Source, FakeSource<Row>.Answering(Row.Many(30)))
                .Add(x => x.PageSize, pageSize)
                .Add(x => x.PersistWith, persistWith)
                .AddChildContent<DataColumn<Row, string>>(c => c.Add(x => x.Value, r => r.Name).Add(x => x.Sortable, true)));
            await prerender.Renderer.Dispatcher.InvokeAsync(() => persistence.PersistStateAsync(new DictionaryStateStore(savedState), prerender.Renderer));
            return cut.Markup;
        }

        private async Task UseSavedStateAsync()
        {
            var persistence = new ComponentStatePersistenceManager(NullLogger<ComponentStatePersistenceManager>.Instance);
            await persistence.RestoreStateAsync(new DictionaryStateStore(savedState));
            Services.AddSingleton(persistence.State);
        }

        private IRenderedComponent<DataView<Row>> RenderInteractive(FakeSource<Row> source, int pageSize = 25) =>
            Render<DataView<Row>>(p => p
                .Add(x => x.Source, source)
                .Add(x => x.PageSize, pageSize)
                .Add(x => x.PersistWith, PersistenceTestJsonContext.Default.Row)
                .AddChildContent<DataColumn<Row, string>>(c => c.Add(x => x.Value, r => r.Name).Add(x => x.Sortable, true)));

        [Fact]
        public async Task Interactive_view_shows_the_saved_page_without_a_query()
        {
            var html = await PrerenderWithPersistenceAsync();
            await UseSavedStateAsync();
            var source = FakeSource<Row>.Answering(Row.Many(30));

            var cut = RenderInteractive(source);

            Assert.Contains("Row 01", html);
            Assert.Empty(source.Calls);
            Assert.Equal(25, cut.FindAll("tbody tr").Count);
            Assert.Equal(30, cut.Instance.TotalCount);
        }

        [Fact]
        public async Task Interactive_view_queries_when_the_state_differs_from_the_saved_page()
        {
            await PrerenderWithPersistenceAsync(pageSize: 25);
            await UseSavedStateAsync();
            var source = FakeSource<Row>.Answering(Row.Many(30));

            var cut = RenderInteractive(source, pageSize: 10);

            Assert.Single(source.Calls);
            Assert.Equal(10, cut.FindAll("tbody tr").Count);
        }

        [Fact]
        public async Task Interactive_view_queries_when_nothing_was_saved()
        {
            await UseSavedStateAsync();
            var source = FakeSource<Row>.Answering(Row.Many(3));

            RenderInteractive(source);

            Assert.Single(source.Calls);
        }

        [Fact]
        public async Task Prerender_keeps_the_rows_and_saves_nothing_when_a_row_cannot_be_serialized()
        {
            var options = new JsonSerializerOptions { Converters = { new FailingRowConverter() }, TypeInfoResolver = new DefaultJsonTypeInfoResolver() };

            var html = await PrerenderAsync((JsonTypeInfo<Row>)options.GetTypeInfo(typeof(Row)));

            Assert.Contains("Row 02", html);
            Assert.Empty(savedState);
        }

        private sealed class DictionaryStateStore(Dictionary<string, byte[]> state) : IPersistentComponentStateStore
        {
            public Task<IDictionary<string, byte[]>> GetPersistedStateAsync() => Task.FromResult<IDictionary<string, byte[]>>(state);

            public Task PersistStateAsync(IReadOnlyDictionary<string, byte[]> values)
            {
                foreach (var (key, value) in values)
                {
                    state[key] = value;
                }

                return Task.CompletedTask;
            }

            public bool SupportsRenderMode(IComponentRenderMode renderMode) => true;
        }

        private sealed class FailingRowConverter : JsonConverter<Row>
        {
            public override Row Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => throw new NotSupportedException();

            public override void Write(Utf8JsonWriter writer, Row value, JsonSerializerOptions options) => throw new NotSupportedException("Not serializable.");
        }
    }
}
