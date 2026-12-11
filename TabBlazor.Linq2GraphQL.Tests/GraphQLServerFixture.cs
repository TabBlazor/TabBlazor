using Linq2GraphQL.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TestItemsClient = GraphQLTestClient.TestItemsClient;
using StandaloneItemsClient = StandaloneTestClient.StandaloneItemsClient;
using TabBlazor.Linq2GraphQL.Tests.Server;
using TabBlazor.Tests.Components.DataViews;

namespace TabBlazor.Linq2GraphQL.Tests;

/// <summary>Runs the HotChocolate test server in-process, seeded with the shared source tests' rows.</summary>
public class GraphQLServerFixture : IAsyncLifetime
{
    private WebApplication? app;
    private ServiceProvider? services;
    private readonly List<HttpClient> createdClients = [];

    /// <summary>HotChocolate's field cost limit, or null to turn cost limits off.</summary>
    protected virtual double? MaxFieldCost => null;

    public TestItemsClient Client { get; private set; } = default!;

    /// <summary>A client generated with <c>--standalone</c>: its own copy of the runtime, not the Linq2GraphQL.Client package.</summary>
    public StandaloneItemsClient StandaloneClient { get; private set; } = default!;

    public async Task InitializeAsync()
    {
        TestData.Items = SourceTestItem.Seed().Select(i => new Server.TestItem
        {
            Id = i.Id,
            FirstName = i.FirstName,
            LastName = i.LastName,
            Customer = i.Customer == null ? null : new Server.TestCustomer { Name = i.Customer.Name, Preferred = IsPreferred(i.Customer.Name) },
            Quantity = i.Quantity,
            Price = i.Price,
            Date = i.Date,
            Active = i.Active,
            Status = (Server.TestStatus)(int)i.Status,
            Code = i.Code,
            Note = i.Note
        }).ToList();

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddTestGraphQLServer(MaxFieldCost);
        app = builder.Build();
        app.MapTestGraphQLServer();
        await app.StartAsync();

        var http = app.GetTestClient();
        http.BaseAddress = new Uri("http://localhost/graphql/");
        services = new ServiceCollection().AddMemoryCache().BuildServiceProvider();
        Client = new TestItemsClient(http, Options.Create(new GraphClientOptions()), services);
        StandaloneClient = new StandaloneItemsClient(http, Options.Create(new StandaloneTestClient.Runtime.GraphClientOptions()), services);
    }

    /// <summary>A standalone client whose HTTP requests go through <paramref name="handler"/>, to count them.</summary>
    public StandaloneItemsClient CreateStandaloneClient(DelegatingHandler handler)
    {
        handler.InnerHandler = app!.GetTestServer().CreateHandler();
        var http = new HttpClient(handler) { BaseAddress = new Uri("http://localhost/graphql/") };
        createdClients.Add(http);
        return new StandaloneItemsClient(http, Options.Create(new StandaloneTestClient.Runtime.GraphClientOptions()), services!);
    }

    /// <summary>The seed's customers whose name contains "odin" (rows 1 and 3) are preferred.</summary>
    public static bool IsPreferred(string customerName) => customerName.Contains("odin", StringComparison.OrdinalIgnoreCase);

    public async Task DisposeAsync()
    {
        createdClients.ForEach(c => c.Dispose());
        services?.Dispose();
        if (app != null)
        {
            await app.DisposeAsync();
        }
    }
}

/// <summary>The test server with HotChocolate's cost limit on and set low, so filtered queries exceed it (HC0047).</summary>
public sealed class CostLimitedGraphQLServerFixture : GraphQLServerFixture
{
    protected override double? MaxFieldCost => 20;
}
