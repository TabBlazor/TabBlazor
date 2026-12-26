#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.Extensions.DependencyInjection;

namespace TabBlazor.Tests.Components.DataViews
{
    public class DataViewVirtualizationTests : TabBlazorTestContext
    {
        private IRenderedComponent<DataView<Row>> RenderVirtual(Action<ComponentParameterCollectionBuilder<DataView<Row>>> configure, int pageSize = 25) =>
            Render<DataView<Row>>(p =>
            {
                p.Add(x => x.Virtualize, true)
                    .Add(x => x.Height, "400px")
                    .Add(x => x.PageSize, pageSize)
                    .Add(x => x.KeySelector, r => r.Id)
                    .AddChildContent<DataColumn<Row, string>>(c => c.Add(x => x.Value, r => r.Name).Add(x => x.Sortable, true));
                configure(p);
            });

        private static Task<ItemsProviderResult<Row>> Provide(IRenderedComponent<DataView<Row>> cut, int start, int count) =>
            cut.InvokeAsync(() => cut.Instance.ProvideVirtualItemsAsync(new ItemsProviderRequest(start, count, CancellationToken.None)).AsTask());

        [Fact]
        public void Renders_a_virtualized_table_with_a_row_count_instead_of_a_pager()
        {
            var cut = RenderVirtual(p => p.Add(x => x.Items, Row.Many(1000)));

            var table = cut.Find("table");
            Assert.Contains("dv-virtual", table.ClassList);
            Assert.Contains("dv-sticky-header", table.ClassList);
            Assert.Contains("--dv-row-height: 44px", table.GetAttribute("style"));
            Assert.Contains("height: 400px", cut.Find(".dv-scroll").GetAttribute("style"));
            Assert.Contains(1000.ToString("N0"), cut.Find(".dv-row-count").TextContent);
            Assert.Empty(cut.FindAll(".dv-pager"));
        }

        [Fact]
        public async Task Offset_sources_fetch_the_visible_range_and_cache_it()
        {
            var source = FakeSource<Row>.Answering(Row.Many(1000));
            var cut = RenderVirtual(p => p.Add(x => x.Source, source));

            var result = await Provide(cut, 500, 20);
            var calls = source.Calls.Count;

            Assert.Equal(1000, result.TotalItemCount);
            Assert.Equal(Enumerable.Range(501, 20), result.Items.Select(r => r.Id));
            Assert.Equal(PageRequest.Offset(500, 25), source.Last.Request.Page);

            await Provide(cut, 505, 15);
            Assert.Equal(calls, source.Calls.Count);
        }

        [Fact]
        public async Task The_first_page_renders_as_plain_rows_until_Virtualize_has_measured()
        {
            var source = FakeSource<Row>.Answering(Row.Many(1000));
            var cut = RenderVirtual(p => p.Add(x => x.Source, source));

            Assert.Equal(25, cut.FindAll("tbody.dv-static-rows > tr:not([aria-hidden])").Count);

            await Provide(cut, 0, 15);
            cut.Render();

            Assert.Empty(cut.FindAll(".dv-static-rows"));
        }

        [Fact]
        public void The_first_page_renders_as_plain_list_items_until_Virtualize_has_measured()
        {
            var cut = RenderVirtual(p => p.Add(x => x.Items, Row.Many(1000)).Add(x => x.View, DataViewKind.List));

            Assert.Equal(25, cut.FindAll(".dv-list-item.dv-static-row").Count);
        }

        [Fact]
        public void Paged_views_render_no_plain_row_stand_ins()
        {
            var cut = Render<DataView<Row>>(p => p.Add(x => x.Items, Row.Many(30))
                .AddChildContent<DataColumn<Row, string>>(c => c.Add(x => x.Value, r => r.Name)));

            Assert.Empty(cut.FindAll(".dv-static-rows, .dv-static-row"));
        }

        [Fact]
        public async Task The_first_page_is_served_from_the_initial_load()
        {
            var source = FakeSource<Row>.Answering(Row.Many(1000));
            var cut = RenderVirtual(p => p.Add(x => x.Source, source));
            var calls = source.Calls.Count;

            var result = await Provide(cut, 0, 15);

            Assert.Equal(15, result.Items.Count());
            Assert.Equal(calls, source.Calls.Count);
        }

        [Fact]
        public async Task Cursor_sources_scroll_infinitely()
        {
            var memory = new InMemorySource<Row>(Row.Many(60), new InMemorySourceOptions { PagingMode = PagingMode.Cursor, IncludeTotalCount = false });
            var source = new FakeSource<Row> { PagingMode = PagingMode.Cursor, Respond = memory.GetPage };
            var cut = RenderVirtual(p => p.Add(x => x.Source, source), pageSize: 20);

            var result = await Provide(cut, 30, 15);

            Assert.Equal(Enumerable.Range(31, 15), result.Items.Select(r => r.Id));
            Assert.Equal(60, result.TotalItemCount);
            Assert.Equal(PageRequest.Cursor("40", 20), source.Last.Request.Page);

            result = await Provide(cut, 50, 20);
            Assert.Equal(60, result.TotalItemCount);
            Assert.Equal(10, result.Items.Count());
        }

        [Fact]
        public async Task Changing_the_sort_starts_over()
        {
            var source = FakeSource<Row>.Answering(Row.Many(1000));
            var cut = RenderVirtual(p => p.Add(x => x.Source, source));
            await Provide(cut, 100, 20);

            await cut.InvokeAsync(() => cut.Instance.SetSortAsync("name", descending: true));
            var calls = source.Calls.Count;
            var result = await Provide(cut, 100, 20);

            Assert.Equal(calls + 1, source.Calls.Count);
            Assert.True(source.Last.Request.Sorts[0].Descending);
            var expected = Row.Many(1000).OrderByDescending(r => r.Name, StringComparer.CurrentCulture).ElementAt(100).Id;
            Assert.Equal(expected, result.Items.First().Id);
        }

        [Fact]
        public async Task Select_all_means_all_matching_while_virtualized()
        {
            DataSelection<Row>? selection = null;
            var cut = RenderVirtual(p => p
                .Add(x => x.Items, Row.Many(1000))
                .Add(x => x.SelectionMode, DataSelectionMode.Multiple)
                .Add(x => x.OnSelectionChanged, s => selection = s));

            await cut.InvokeAsync(() => cut.Instance.TogglePageSelectionAsync());

            Assert.True(selection!.AllMatching);
            Assert.Equal(1000, selection.Count);
        }

        [Fact]
        public void Edits_in_a_popup_and_shows_details_in_a_drawer_by_default()
        {
            var cut = RenderVirtual(p => p
                .Add(x => x.Items, Row.Many(100))
                .Add(x => x.SaveItem, ctx => Task.FromResult(EditResult.Saved(ctx.Draft)))
                .AddChildContent<DetailsTemplate<Row>>(t => t.Add(x => x.ChildContent, ctx => b => b.AddContent(0, ctx.Item.Name))));

            Assert.Equal(DataEditMode.Popup, cut.Instance.EffectiveEditMode);
            Assert.Equal(DataDetailsMode.Drawer, cut.Instance.EffectiveDetailsMode);
            Assert.Empty(cut.FindAll("button.dv-expand"));
        }

        [Fact]
        public void Renders_the_list_view_virtualized()
        {
            var cut = RenderVirtual(p => p.Add(x => x.Items, Row.Many(100)).Add(x => x.View, DataViewKind.List));

            Assert.Contains("height: 400px", cut.Find(".dv-list").GetAttribute("style"));
            Assert.NotNull(cut.FindComponent<Virtualize<Row>>());
        }

        [Fact]
        public async Task A_new_load_waits_for_a_scroll_fetch_and_drops_its_rows()
        {
            var rows = Row.Many(100);
            var source = new FakeSource<Row>();
            var cut = RenderVirtual(p => p.Add(x => x.Source, source));
            await source.WaitForCallsAsync(1);
            await cut.InvokeAsync(() => source.Calls[0].Response.SetResult(new DataPage<Row>(rows.Take(25).ToList(), null)));
            cut.WaitForAssertion(() => Assert.Equal(25, cut.Instance.VirtualRowCount));

            var provide = Provide(cut, 0, 40);
            await source.WaitForCallsAsync(2);
            var fetch = source.Calls[1];
            Assert.Equal(PageRequest.Offset(25, 25), fetch.Request.Page);
            var sort = cut.InvokeAsync(() => cut.Instance.SetSortAsync("name", descending: true));

            cut.WaitForAssertion(() => Assert.True(fetch.Token.IsCancellationRequested));
            Assert.Equal(2, source.Calls.Count);

            fetch.Response.SetResult(new DataPage<Row>(rows.Skip(25).Take(25).ToList(), null));
            await source.WaitForCallsAsync(3);
            Assert.Equal(25, cut.Instance.VirtualRowCount);

            source.Respond = r => new DataPage<Row>(rows.Skip(r.Page.Skip).Take(r.Page.Take).ToList(), null);
            source.Calls[2].Response.SetResult(new DataPage<Row>(rows.Take(25).ToList(), null));
            await sort;
            await provide;
        }

        [Fact]
        public async Task Rows_follow_the_filters_after_a_url_filter_is_cleared()
        {
            var navigation = Services.GetRequiredService<NavigationManager>();
            navigation.NavigateTo("/orders");
            var memory = new InMemorySource<Row>(Row.Many(19), new InMemorySourceOptions { PagingMode = PagingMode.Cursor, IncludeTotalCount = false });
            // A remote source returns new objects on every load.
            var source = new FakeSource<Row>
            {
                PagingMode = PagingMode.Cursor,
                Respond = r =>
                {
                    var page = memory.GetPage(r);
                    return page with { Items = page.Items.Select(i => new Row { Id = i.Id, Name = i.Name, Total = i.Total }).ToList() };
                }
            };
            var cut = Render<DataView<Row>>(p => p
                .Add(x => x.Source, source)
                .Add(x => x.Id, "orders")
                .Add(x => x.UrlState, true)
                .Add(x => x.ShowFilterChips, true)
                .Add(x => x.Virtualize, true)
                .Add(x => x.Height, "400px")
                .Add(x => x.KeySelector, r => r.Id)
                .AddChildContent<DataColumn<Row, string>>(c => c.Add(x => x.Value, r => r.Name))
                .AddChildContent<DataColumn<Row, decimal>>(c => c.Add(x => x.Value, r => r.Total).Add(x => x.Filterable, true)));
            string[] RenderedNames() => cut.FindAll("tbody tr:not(.dv-placeholder-row) td:first-child").Select(td => td.TextContent.Trim()).ToArray();
            var all = Row.Many(19).Select(r => r.Name).ToArray();
            cut.WaitForAssertion(() => Assert.Equal(all, RenderedNames()));

            await cut.InvokeAsync(() => navigation.NavigateTo("/orders?orders.f.total=between:,126"));
            cut.WaitForAssertion(() => Assert.Equal(all.Take(12), RenderedNames()));

            // More rows than before: Virtualize asks the browser whether the list follows the top, and stores the
            // rows only when the answer comes, after the DataView's last render.
            var followingTop = JSInterop.Setup<bool>("Blazor._internal.Virtualize.isFollowingTop", _ => true);
            await cut.InvokeAsync(() => cut.Instance.ClearSearchAndFiltersAsync());
            cut.WaitForAssertion(() => Assert.Single(followingTop.Invocations));
            await cut.InvokeAsync(() => followingTop.SetResult(true));

            cut.WaitForAssertion(() => Assert.Equal(19, cut.Instance.VirtualRowCount));
            cut.WaitForAssertion(() => Assert.Equal(all, RenderedNames()));
        }

        private IRenderedComponent<DataView<Row>> RenderCountingRows(List<string> drawn, Action<ComponentParameterCollectionBuilder<DataView<Row>>> configure)
        {
            var cut = Render<DataView<Row>>(p =>
            {
                configure(p);
                p
                    .Add(x => x.Virtualize, true)
                    .Add(x => x.Height, "400px")
                    .Add(x => x.KeySelector, r => r.Id)
                    .AddChildContent<DataColumn<Row, string>>(c => c
                        .Add(x => x.Value, r => r.Name).Add(x => x.Sortable, true)
                        .Add(x => x.Template, r => b => { drawn.Add(r.Name); b.AddContent(0, r.Name); }));
            });
            cut.Render();
            Assert.Empty(cut.FindAll(".dv-static-rows, .dv-static-row"));
            drawn.Clear();
            return cut;
        }

        [Theory]
        [InlineData(DataViewKind.Table)]
        [InlineData(DataViewKind.List)]
        public async Task Sorting_draws_each_row_once(DataViewKind view)
        {
            var drawn = new List<string>();
            // A remote source returns new objects on every load.
            var source = new FakeSource<Row> { Respond = r => new InMemorySource<Row>(Row.Many(20)).GetPage(r) };
            var cut = RenderCountingRows(drawn, p => p.Add(x => x.Source, source).Add(x => x.View, view));

            await cut.InvokeAsync(() => cut.Instance.SetSortAsync("name", descending: true));

            cut.WaitForAssertion(() => Assert.Equal("Row 20", cut.Find("tbody tr:not(.dv-placeholder-row) td, .dv-list-title").TextContent.Trim()));
            Assert.Equal(Row.Many(20).Select(r => r.Name), drawn.Order());
        }

        [Fact]
        public void A_new_items_list_draws_only_the_new_rows()
        {
            var drawn = new List<string>();
            var rows = Row.Many(20);
            var cut = RenderCountingRows(drawn, p => p.Add(x => x.Items, rows));

            cut.Render(p => p.Add(x => x.Items, rows.Take(5).ToList()));

            cut.WaitForAssertion(() => Assert.Equal(rows.Take(5).Select(r => r.Name), drawn));
        }

        [Fact]
        public async Task Sorting_shows_rows_that_changed_in_place()
        {
            var rows = Row.Many(20);
            var cut = RenderCountingRows([], p => p.Add(x => x.Items, rows));

            rows[3].Name = "Row 99";
            await cut.InvokeAsync(() => cut.Instance.SetSortAsync("name", descending: true));

            cut.WaitForAssertion(() => Assert.Equal("Row 99", cut.Find("tbody tr:not(.dv-placeholder-row) td").TextContent.Trim()));
        }

        [Fact]
        public void A_parent_render_shows_rows_that_changed_in_place()
        {
            var rows = Row.Many(20);
            var cut = RenderCountingRows([], p => p.Add(x => x.Items, rows));

            rows[0].Name = "Row 99";
            cut.Render(p => p.Add(x => x.Items, rows));

            cut.WaitForAssertion(() => Assert.Equal("Row 99", cut.Find("tbody tr:not(.dv-placeholder-row) td").TextContent.Trim()));
        }
    }
}
