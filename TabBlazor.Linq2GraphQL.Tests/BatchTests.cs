using StandaloneTestClient;
using StandaloneTestClient.Runtime;
using GraphBatchItem = StandaloneTestClient.Runtime.GraphBatchItem;
using TabBlazor.Tests.Components.DataViews;

namespace TabBlazor.Linq2GraphQL.Tests;

/// <summary>WithBatch sends the page query in the app's batch. Batches exist in the standalone client's runtime only.</summary>
public class BatchTests(GraphQLServerFixture server) : IClassFixture<GraphQLServerFixture>
{
    private readonly SourceTestColumns<TestItem> columns = new();
    private readonly RequestCounter counter = new();

    private Linq2GraphQLSource<TestItem, TestItemFilterInput, TestItemSortInput> CreateSource(StandaloneItemsClient client) =>
        Linq2GraphQLSource.Cursor<TestItem, TestItemFilterInput, TestItemSortInput>(
            (first, after, where, order) => client.Query.Items(first: first, after: after, where: where, order: order));

    [Fact]
    public async Task The_page_and_the_apps_query_go_in_one_request()
    {
        var client = server.CreateStandaloneClient(counter);
        DataRequest? batchedRequest = null;
        int? lastId = null;
        var source = CreateSource(client).WithBatch(request =>
        {
            batchedRequest = request;
            return client.CreateBatch().Query(c => c.Query
                .ItemsOffset(skip: 0, take: 1, order: [new TestItemSortInput { Id = SortEnumType.Desc }])
                .Include(s => s!.Items)
                .Select().OnResult(r => lastId = r!.Items!.Single().Id));
        });
        var request = new DataRequest(PageRequest.Cursor(null, 2), [new SortSpec(columns.Id.Id)], null,
            [new FilterSpec(columns.Quantity.Id, FilterOperator.GreaterThan, 0)], columns.All);

        var page = await source.GetPageAsync(request, CancellationToken.None);

        Assert.Equal(1, counter.Count);
        Assert.Same(request, batchedRequest);
        Assert.Equal(SourceTestItem.Seed().Max(i => i.Id), lastId);
        Assert.Equal(2, page.Items.Count);
        Assert.NotNull(page.NextCursor);
    }

    [Fact]
    public async Task No_batch_sends_the_page_alone()
    {
        var source = CreateSource(server.CreateStandaloneClient(counter)).WithBatch(_ => null);

        var page = await source.GetPageAsync(new DataRequest(PageRequest.Cursor(null, 2), [], null, [], columns.All), CancellationToken.None);

        Assert.Equal(1, counter.Count);
        Assert.Equal(2, page.Items.Count);
    }

    [Fact]
    public async Task The_apps_queries_run_when_the_page_matches_nothing()
    {
        var client = server.CreateStandaloneClient(counter);
        var answered = false;
        var source = CreateSource(client).WithBatch(_ => client.CreateBatch()
            .Query(c => c.Query.ItemsOffset(take: 1).Include(s => s!.TotalCount).Select().OnResult(_ => answered = true)));
        var search = SearchSpec.Parse("notanumber", SearchMode.Words, [columns.Quantity.Id]);

        var page = await source.GetPageAsync(new DataRequest(PageRequest.Cursor(null, 10), [], search, [], columns.All), CancellationToken.None);

        Assert.Empty(page.Items);
        Assert.True(answered);
        Assert.Equal(1, counter.Count);
    }

    [Fact]
    public async Task Something_other_than_a_batch_is_a_clear_error()
    {
        var source = CreateSource(server.StandaloneClient).WithBatch(_ => new object());

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            source.GetPageAsync(new DataRequest(PageRequest.Cursor(null, 2), [], null, [], columns.All), CancellationToken.None));

        Assert.Contains("CreateBatch()", error.Message);
    }

    private sealed class RequestCounter : DelegatingHandler
    {
        public int Count;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Count);
            return base.SendAsync(request, cancellationToken);
        }
    }
}

/// <summary>Cost errors in a batch: a GraphQLCostLimitException only when the page query was over the limit.</summary>
public class BatchCostLimitTests(CostLimitedGraphQLServerFixture server) : IClassFixture<CostLimitedGraphQLServerFixture>
{
    private readonly SourceTestColumns<TestItem> columns = new();

    private Linq2GraphQLSource<TestItem, TestItemFilterInput, TestItemSortInput> CreateSource() =>
        Linq2GraphQLSource.Cursor<TestItem, TestItemFilterInput, TestItemSortInput>(
            (first, after, where, order) => server.StandaloneClient.Query.Items(first: first, after: after, where: where, order: order));

    private GraphBatchItem CheapQuery() =>
        server.StandaloneClient.Query.ItemsOffset(take: 1).Include(s => s!.TotalCount).Select().OnResult(_ => { });

    private GraphBatchItem CostlyQuery() =>
        server.StandaloneClient.Query.ItemsOffset(take: 1, where: new TestItemFilterInput { FirstName = new StringOperationFilterInput { Contains = "a" } })
            .Select().OnResult(_ => { });

    private DataRequest FilteredPage() => new(PageRequest.Cursor(null, 10), [], null,
        [new FilterSpec(columns.FirstName.Id, FilterOperator.Contains, "a")], columns.All);

    // Under the limit: no total count, one field, no filter.
    private Linq2GraphQLSource<TestItem, TestItemFilterInput, TestItemSortInput> CreateCheapSource() =>
        Linq2GraphQLSource.Cursor<TestItem, TestItemFilterInput, TestItemSortInput>(
                (first, after, where, order) => server.StandaloneClient.Query.ItemsNoTotalCount(first: first, after: after, where: where, order: order))
            .FetchColumnFieldsOnly();

    private DataRequest CheapPage() => new(PageRequest.Cursor(null, 1), [], null, [], [columns.Id]);

    [Fact]
    public async Task A_page_over_the_limit_is_a_cost_error()
    {
        var source = CreateSource().WithBatch(_ => server.StandaloneClient.CreateBatch().Query(_ => CheapQuery()));

        await Assert.ThrowsAsync<GraphQLCostLimitException>(() => source.GetPageAsync(FilteredPage(), CancellationToken.None));
    }

    [Fact]
    public async Task A_page_and_an_app_query_over_the_limit_is_a_cost_error()
    {
        var source = CreateSource().WithBatch(_ => server.StandaloneClient.CreateBatch().Query(_ => CostlyQuery()));

        await Assert.ThrowsAsync<GraphQLCostLimitException>(() => source.GetPageAsync(FilteredPage(), CancellationToken.None));
    }

    [Fact]
    public async Task An_app_query_over_the_limit_fails_the_page_with_its_own_error()
    {
        var source = CreateCheapSource().WithBatch(_ => server.StandaloneClient.CreateBatch().Query(_ => CostlyQuery()));
        var pageAlone = await CreateCheapSource().GetPageAsync(CheapPage(), CancellationToken.None);

        var error = await Record.ExceptionAsync(() => source.GetPageAsync(CheapPage(), CancellationToken.None));

        Assert.Single(pageAlone.Items);
        Assert.NotNull(error);
        Assert.IsNotType<GraphQLCostLimitException>(error);
    }
}
