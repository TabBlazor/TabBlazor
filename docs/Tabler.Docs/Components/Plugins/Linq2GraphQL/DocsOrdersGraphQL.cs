#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using HotChocolate;
using HotChocolate.Data;
using HotChocolate.Execution;
using HotChocolate.Execution.Configuration;
using HotChocolate.Types;
using Microsoft.Extensions.DependencyInjection;
using Tabler.Docs.Components.DataViews;
using Tabler.Docs.GraphQL.Runtime;

namespace Tabler.Docs.Components.Plugins.Linq2GraphQL.Server;

/// <summary>The demo's GraphQL schema: HotChocolate over the DataView demo orders.</summary>
public sealed class DocsOrdersQuery
{
    [UsePaging(IncludeTotalCount = true, MaxPageSize = 100)]
    [UseFiltering]
    [UseSorting]
    public IQueryable<DemoOrder> GetOrders() => DataViewDemoData.Orders.AsQueryable();

    /// <summary>Orders per status, of the customers whose name contains <paramref name="customer"/> (as HotChocolate's <c>contains</c>).</summary>
    public IReadOnlyList<DemoStatusCount> GetStatusCounts(string? customer) =>
        DataViewDemoData.Orders
            .Where(o => customer == null || o.Customer.Name.Contains(customer, StringComparison.Ordinal))
            .GroupBy(o => o.Status)
            .OrderBy(g => g.Key)
            .Select(g => new DemoStatusCount(g.Key, g.Count(), g.Sum(o => o.Total)))
            .ToList();
}

public sealed record DemoStatusCount(DemoOrderStatus Status, int Count, decimal Total);

/// <summary>
/// Sends the client's GraphQL requests to the HotChocolate executor in this app, so the demo works without a server,
/// on GitHub Pages too. A real app uses an HttpClient to its GraphQL server instead.
/// </summary>
public sealed class InProcessGraphQLHandler(IRequestExecutorProvider executors) : HttpMessageHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        using var body = await JsonDocument.ParseAsync(await request.Content!.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
        var root = body.RootElement;
        var operation = OperationRequestBuilder.New().SetDocument(root.GetProperty("query").GetString()!);
        if (root.TryGetProperty("variables", out var variables) && variables.ValueKind == JsonValueKind.Object)
        {
            operation.SetVariableValues(variables.EnumerateObject().Select(v => KeyValuePair.Create(v.Name, v.Value)));
        }

        var executor = await executors.GetExecutorAsync(cancellationToken: cancellationToken);
        await using var result = await executor.ExecuteAsync(operation.Build(), cancellationToken);
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(result.ToJson(withIndentations: false), Encoding.UTF8, "application/json")
        };
    }
}

public static class DocsOrdersGraphQLExtensions
{
    /// <summary>The demo's GraphQL server, in this app, and a generated client whose requests go to it.</summary>
    public static IServiceCollection AddDocsOrders(this IServiceCollection services)
    {
        services.AddDocsOrdersGraphQL();
        Tabler.Docs.GraphQL.DocsOrdersClientExtensions.AddDocsOrdersClient(services)
            .WithHttpClient(client => client.BaseAddress = new Uri("http://docs.local/graphql/"))
            .ConfigurePrimaryHttpMessageHandler(sp => new InProcessGraphQLHandler(sp.GetRequiredService<IRequestExecutorProvider>()));
        return services;
    }

    public static IRequestExecutorBuilder AddDocsOrdersGraphQL(this IServiceCollection services) =>
        services.AddGraphQL()
            .AddQueryType<DocsOrdersQuery>()
            .AddFiltering()
            .AddSorting();
}
