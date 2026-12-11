# TabBlazor.Linq2GraphQL

A [Linq2GraphQL](https://linq2graphql.com) source for TabBlazor's `DataView`: paging, sorting, word-based
search and column filters go to a HotChocolate server (`[UsePaging]`/`[UseOffsetPaging]`, `[UseFiltering]`,
`[UseSorting]`) through your generated Linq2GraphQL client. Linq2GraphQL itself needs no changes.

```csharp
var orders = Linq2GraphQLSource.Cursor<Order, OrderFilterInput, OrderSortInput>(
    (first, after, where, order) => client.Query
        .Orders(first: first, after: after!, where: where, order: order!)
        .Include(c => c.Nodes.Select(o => o.Customer)));
```

The `!` keep a nullable-enabled app free of warnings: the page function passes `string?` and `List<TSort>?`
(null on the first page and when nothing is sorted), but a client generated without the generator's nullable
option (`-nu`) declares `string after = null` and `List<TSort> order = null`, which gives CS8604. Null is what those
parameters default to, so the `!` only silence the warning. With a client generated with `-nu` they are not needed;
add `!` to any other argument the compiler warns about in the same way.

```razor
<DataView TItem="Order" Source="orders" KeySelector="o => o.OrderId">
    <DataColumn Value="o => o.OrderNo" Sortable Searchable />
    <DataColumn Value="o => o.Customer.Name" Sortable Searchable Filterable />
    <DataColumn Value="o => o.Status" Filterable />
</DataView>
```

- **Rows** are the generated types. The adapter includes the nodes (their scalar fields), the total count and the
  page info; include nested objects your columns show yourself, as above. To fetch less, see
  [Fetching only the columns' fields](#fetching-only-the-columns-fields).
- **Paths:** each column's member paths (`o => o.Customer.Name` → `customer.name`) are turned into GraphQL paths
  through the generated `[GraphQLMember]` names and checked against the generated filter and sort inputs on first
  use. A sortable, filterable or searchable column whose path does not exist is a clear error before any query.
- **Calculated columns** need nothing extra when they read members (`$"{o.FirstName} {o.LastName}"` sorts and
  searches by its parts). Arithmetic values need `SortBy`/`FilterBy`, or a server field:
  `orders.MapColumn("total", sortPath: "total", filterPath: "total")`.
- **Offset paging:** `Linq2GraphQLSource.Offset<...>((skip, take, where, order) => ...)` for `[UseOffsetPaging]`.
- **Server rules** live in one class, `HotChocolateConvention`. Override operator names
  (`orders.Convention(new HotChocolateConvention { Contains = "icontains" })`) or derive from it and override
  `AddSearch`, `AddFilter` or `BuildSort`.
- HotChocolate's `contains` follows the database collation, so search can be case-sensitive.
- **Enum names:** generated enums show their member names (`SapS4`) and cannot carry `[Display]`. Name them once
  with `EnumDisplay.Formatter = e => e is SystemKind.SapS4 ? "SAP S/4HANA" : null;` (cells, filter options, chips
  and editors), or per column with `Formatter`/`OptionText`, which enum filter options and chips also use.
  Members marked `[Browsable(false)]` or starting with `__` (the generator's `AddUnknownOption` adds `__Unknown` with
  both) are not offered as filter options.

## Standalone clients

The adapter does not reference `Linq2GraphQL.Client`. It finds Linq2GraphQL's runtime types by name
(`GraphInputBase`, `[GraphQLMember]`, `GraphQuery<T>`/`GraphCursorQuery<T>`, the query exceptions), so it works
with a client that uses the `Linq2GraphQL.Client` package and with one generated with `--standalone`
(`"standalone": true`), whose runtime copy lives in `<namespace>.Runtime`. Only types in `Linq2GraphQL.Client` or a
`….Runtime` namespace count. Nothing changes in the page function, and an app can use several standalone clients
generated with different Linq2GraphQL versions.
A client that uses the package references it itself; the adapter no longer brings it in.

`TFilter` and `TSort` must be the query's generated filter and sort inputs: anything not deriving from a
`GraphInputBase` is an `ArgumentException` when the source is created.

## Fetching only the columns' fields

By default every row comes with all its scalar fields, whether a column shows them or not. `FetchColumnFieldsOnly()`
asks for just the fields the columns read: the members of each column's value (`o => o.Customer.Name`,
`$"{o.FirstName} {o.LastName}"`), its `SortBy` and `FilterBy` members, and the `KeySelector` when it is a member
path. Nested fields come along (`customer { name }`), so the page function no longer needs to include them.

```csharp
var orders = Linq2GraphQLSource.Cursor<Order, OrderFilterInput, OrderSortInput>(
        (first, after, where, order) => client.Query
            .Orders(first: first, after: after!, where: where, order: order!)
            .Include(c => c.Nodes.Select(o => o.Email))) // read by a cell template
    .FetchColumnFieldsOnly();
```

It is off by default because a DataView can read fields that no column names, and those come back empty:

- cell `Template`s, `ListItemTemplate`, `DetailsTemplate`, row actions, `CellColor`/`CellClass`/`CellStyle`;
- edit forms, which would also save the missing fields back as empty values;
- a `KeySelector` that is not a member path (`o => new { o.A, o.B }`), which would give every row the same key.

Include such fields in the page function as above. A column that uses the whole row in a way that cannot be traced
to fields (`o => Describe(o)`) makes the adapter fetch every scalar field, as without the option.

## Send the page in a batch with your queries

A page often shows other numbers that follow the DataView's filters. `WithBatch` sends the page query and your
queries in one request. The function gets the page's `DataRequest` (the same `Filters`, `Search` and `Sorts` the
page uses) and returns a new batch from the client's `CreateBatch()` on each call (a batch executes only once);
the source adds the page query and executes it.
Return null to send the page alone, for example for the later pages of a virtualized view.

```csharp
var tickets = Linq2GraphQLSource.Cursor<Ticket, TicketFilterInput, TicketSortInput>(
        (first, after, where, order) => client.Query.Tickets(first: first, after: after!, where: where, order: order!))
    .WithBatch(request => request.Page is { Skip: 0, After: null }
        ? client.CreateBatch().Query(c => c.Query.QueueOverview(QueuesIn(request.Filters)).Select()
            .OnResult(r => { overview = r; InvokeAsync(StateHasChanged); }))
        : null);
```

- The `OnResult` callbacks run before the page returns. The DataView renders itself, not your page, so call
  `StateHasChanged` for numbers outside it.
- An error in any query of the batch fails the page load. A `GraphQLCostLimitException` means the page query was
  over the limit; your query over the limit gives Linq2GraphQL's own error. When a filter can match no rows, the page is not asked
  for and your queries are sent alone.
- Needs a Linq2GraphQL client with batches (`CreateBatch()`), from the package or standalone.

## HotChocolate's cost limit

Linq2GraphQL sends `where` and `order` as variables, and HotChocolate costs a variable filter input as the worst
case (every field and operator used), not by the filter actually sent. A filtered page of a wide type easily costs
a few thousand against the default `MaxFieldCost` of 1,000, and the server rejects every query with `HC0047`
("The maximum allowed field cost was exceeded"); the same filter written inline would cost a few dozen.

Turn the limit off, or raise it, on the server:

```csharp
builder.Services
    .AddGraphQLServer()
    .ModifyCostOptions(o => o.EnforceCostLimits = false) // or: o.MaxFieldCost = 10_000
    .AddFiltering()
    .AddSorting();
```

The adapter recognises the error and throws a `GraphQLCostLimitException` (with the reported `FieldCost` and
`MaxFieldCost`) whose message names these settings, so the DataView's error state says what to change.
