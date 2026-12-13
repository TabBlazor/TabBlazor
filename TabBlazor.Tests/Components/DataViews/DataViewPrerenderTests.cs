#nullable enable
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.JSInterop;

namespace TabBlazor.Tests.Components.DataViews
{
    public class DataViewPrerenderTests
    {
        [Fact]
        public async Task Prerender_shows_the_rows_of_an_async_remote_source_when_PrerenderLoad_is_set()
        {
            var calls = 0;
            var html = await PrerenderAsync(new Dictionary<string, object?>
            {
                [nameof(DataView<Row>.PrerenderLoad)] = true,
                [nameof(DataView<Row>.ItemsProvider)] = (Func<DataRequest, CancellationToken, Task<DataPage<Row>>>)(async (request, token) =>
                {
                    calls++;
                    await Task.Yield();
                    return new DataPage<Row>(Row.Many(2), 2);
                })
            });

            Assert.Contains("Row 01", html);
            Assert.Contains("Row 02", html);
            Assert.Equal(1, calls);
        }

        [Fact]
        public async Task Prerender_shows_the_first_page_of_a_virtualized_remote_source_as_plain_rows()
        {
            var html = await PrerenderAsync(new Dictionary<string, object?>
            {
                [nameof(DataView<Row>.Source)] = FakeSource<Row>.Answering(Row.Many(30)),
                [nameof(DataView<Row>.PrerenderLoad)] = true,
                [nameof(DataView<Row>.Virtualize)] = true,
                [nameof(DataView<Row>.Height)] = "400px",
                [nameof(DataView<Row>.PageSize)] = 25
            });

            var staticRows = html[html.IndexOf("dv-static-rows", StringComparison.Ordinal)..];
            Assert.Contains("Row 01", staticRows);
            Assert.Contains("Row 25", staticRows);
            Assert.DoesNotContain("Row 26", html);
            Assert.DoesNotContain("data-blazor-virtualize", html);
            Assert.DoesNotContain("<tr aria-hidden", html);
        }

        [Fact]
        public async Task Prerender_applies_the_url_state_before_the_first_load()
        {
            var source = FakeSource<Row>.Answering(Row.Many(3));
            await PrerenderAsync(new Dictionary<string, object?>
            {
                [nameof(DataView<Row>.Source)] = source,
                [nameof(DataView<Row>.PrerenderLoad)] = true,
                [nameof(DataView<Row>.UrlState)] = true
            }, "http://localhost/orders?sort=-name");

            Assert.Equal([new SortSpec("name", true)], Assert.Single(source.Calls).Request.Sorts);
        }

        [Fact]
        public async Task Disposing_the_request_scope_after_prerender_does_not_throw_when_UrlState_is_set()
        {
            var services = PrerenderServices("http://localhost/orders?sort=-name");
            services.AddScoped(sp => new HtmlRenderer(sp, NullLoggerFactory.Instance));
            await using var provider = services.BuildServiceProvider();
            var scope = provider.CreateAsyncScope();

            var html = await RenderAsync(scope.ServiceProvider.GetRequiredService<HtmlRenderer>(), new Dictionary<string, object?>
            {
                [nameof(DataView<Row>.Items)] = Row.Many(2),
                [nameof(DataView<Row>.UrlState)] = true
            });

            Assert.Contains("Row 02", html);
            await scope.DisposeAsync();
        }

        [Fact]
        public async Task Prerender_does_not_query_a_remote_source_by_default()
        {
            var source = FakeSource<Row>.Answering(Row.Many(3));
            var html = await PrerenderAsync(new Dictionary<string, object?> { [nameof(DataView<Row>.Source)] = source });

            Assert.Empty(source.Calls);
            Assert.DoesNotContain("Row 01", html);
        }

        [Fact]
        public async Task Prerender_shows_local_items_by_default()
        {
            var html = await PrerenderAsync(new Dictionary<string, object?> { [nameof(DataView<Row>.Items)] = Row.Many(2) });

            Assert.Contains("Row 02", html);
        }

        [Fact]
        public async Task Prerender_goes_back_to_the_last_page_without_writing_the_url()
        {
            var source = new InMemorySource<Row>(Row.Many(3));
            var calls = 0;
            var html = await PrerenderAsync(new Dictionary<string, object?>
            {
                [nameof(DataView<Row>.ItemsProvider)] = (Func<DataRequest, CancellationToken, Task<DataPage<Row>>>)(async (request, token) =>
                {
                    calls++;
                    await Task.Yield();
                    return source.GetPage(request);
                }),
                [nameof(DataView<Row>.PrerenderLoad)] = true,
                [nameof(DataView<Row>.UrlState)] = true
            }, "http://localhost/orders?page=9");

            Assert.Equal(2, calls);
            Assert.Contains("Row 03", html);
        }

        [Fact]
        public async Task Prerender_keeps_the_rows_when_OnPageLoaded_fails()
        {
            var html = await PrerenderAsync(new Dictionary<string, object?>
            {
                [nameof(DataView<Row>.Source)] = FakeSource<Row>.Answering(Row.Many(2)),
                [nameof(DataView<Row>.PrerenderLoad)] = true,
                [nameof(DataView<Row>.OnPageLoaded)] = EventCallback.Factory.Create<DataPage<Row>>(new object(),
                    (Action<DataPage<Row>>)(_ => throw new InvalidOperationException("JavaScript interop calls cannot be issued during prerendering.")))
            });

            Assert.Contains("Row 02", html);
        }

        private static async Task<string> PrerenderAsync(Dictionary<string, object?> parameters, string uri = "http://localhost/")
        {
            await using var provider = PrerenderServices(uri).BuildServiceProvider();
            await using var renderer = new HtmlRenderer(provider, NullLoggerFactory.Instance);
            return await RenderAsync(renderer, parameters);
        }

        private static ServiceCollection PrerenderServices(string uri)
        {
            var services = new ServiceCollection();
            services.AddTabBlazor();
            services.AddSingleton<IJSRuntime, PrerenderJSRuntime>();
            services.AddSingleton<NavigationManager>(new PrerenderNavigationManager(uri));
            services.AddSingleton<ILoggerFactory>(NullLoggerFactory.Instance);
            return services;
        }

        private static Task<string> RenderAsync(HtmlRenderer renderer, Dictionary<string, object?> parameters)
        {
            parameters[nameof(DataView<Row>.ChildContent)] = (RenderFragment)(builder =>
            {
                builder.OpenComponent<DataColumn<Row, string>>(0);
                builder.AddComponentParameter(1, nameof(DataColumn<Row, string>.Value), (System.Linq.Expressions.Expression<Func<Row, string>>)(r => r.Name));
                builder.AddComponentParameter(2, nameof(DataColumn<Row, string>.Sortable), true);
                builder.CloseComponent();
            });

            return renderer.Dispatcher.InvokeAsync(async () =>
                (await renderer.RenderComponentAsync<DataView<Row>>(ParameterView.FromDictionary(parameters))).ToHtmlString());
        }

        private sealed class PrerenderNavigationManager : NavigationManager
        {
            public PrerenderNavigationManager(string uri) => Initialize("http://localhost/", uri);
        }

        private sealed class PrerenderJSRuntime : IJSRuntime
        {
            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
                throw new InvalidOperationException("JavaScript interop calls cannot be issued during prerendering.");

            public ValueTask<TValue> InvokeAsync<TValue>(string identifier, CancellationToken cancellationToken, object?[]? args) =>
                throw new InvalidOperationException("JavaScript interop calls cannot be issued during prerendering.");
        }
    }
}
