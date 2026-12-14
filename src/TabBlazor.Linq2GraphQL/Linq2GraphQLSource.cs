using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace TabBlazor.Linq2GraphQL;

/// <summary>
/// Creates DataView sources over generated Linq2GraphQL clients for HotChocolate servers with
/// <c>[UsePaging]</c>/<c>[UseOffsetPaging]</c>, <c>[UseFiltering]</c> and <c>[UseSorting]</c>.
/// </summary>
/// <example>
/// <code>
/// var orders = Linq2GraphQLSource.Cursor&lt;Order, OrderFilterInput, OrderSortInput&gt;(
///     (first, after, where, order) => client.Query
///         .Orders(first: first, after: after!, where: where, order: order!)
///         .Include(c => c.Nodes.Select(o => o.Customer)));
/// </code>
/// </example>
public static class Linq2GraphQLSource
{
    /// <summary>A cursor-paged source. The function gets <c>first</c>, <c>after</c>, the filter and the sort, and returns the query.</summary>
    public static Linq2GraphQLSource<TNode, TFilter, TSort> Cursor<TNode,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TFilter,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TSort>(
        Func<int?, string?, TFilter?, List<TSort>?, object> query)
        where TFilter : class, new()
        where TSort : class, new() =>
        new(PagingMode.Cursor, (page, where, order) => query(page.First, page.After, where, order));

    /// <summary>An offset-paged source. The function gets <c>skip</c>, <c>take</c>, the filter and the sort, and returns the query.</summary>
    public static Linq2GraphQLSource<TNode, TFilter, TSort> Offset<TNode,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TFilter,
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicProperties | DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] TSort>(
        Func<int?, int?, TFilter?, List<TSort>?, object> query)
        where TFilter : class, new()
        where TSort : class, new() =>
        new(PagingMode.Offset, (page, where, order) => query(page.Skip, page.Take, where, order));
}

/// <summary>
/// A DataView source over a generated Linq2GraphQL client. Column member paths are turned into GraphQL paths through
/// the generated types' <c>[GraphQLMember]</c> names; filters, search and sorts are built as the generated input types
/// by an <see cref="IGraphQLConvention"/> (HotChocolate's by default). Paths are checked on first use, so a wrong
/// path is a clear error before any query is sent. Works with clients that use the <c>Linq2GraphQL.Client</c> package
/// and with clients generated with <c>--standalone</c>, which carry their own copy of the runtime.
/// </summary>
public sealed class Linq2GraphQLSource<TNode, TFilter, TSort> : IDataViewSource<TNode>
    where TFilter : class, new()
    where TSort : class, new()
{
    private readonly Func<PageRequest, TFilter?, List<TSort>?, object> query;
    private readonly Dictionary<string, (string? SortPath, string? FilterPath)> mappedColumns = [];
    private IGraphQLConvention convention = HotChocolateConvention.Default;
    private IReadOnlyList<DataColumnInfo>? checkedColumns;
    private FieldPaths? fieldPaths;
    private bool fetchColumnFieldsOnly;
    private IReadOnlyList<DataColumnInfo>? fieldsColumns;
    private IReadOnlyList<PropertyInfo[]>? nodeFields;
    private Func<DataRequest, object?>? createBatch;

    internal Linq2GraphQLSource(PagingMode pagingMode, Func<PageRequest, TFilter?, List<TSort>?, object> query)
    {
        // Generic constraints cannot name GraphInputBase: a standalone client has its own copy of it.
        foreach (var input in new[] { typeof(TFilter), typeof(TSort) })
        {
            if (!ClientRuntime.IsInput(input))
            {
                throw new ArgumentException(
                    $"{input.Name} is not a generated Linq2GraphQL input type (one deriving from GraphInputBase); " +
                    "pass the generated filter and sort inputs of the query.");
            }
        }

        PagingMode = pagingMode;
        this.query = query;
    }

    public PagingMode PagingMode { get; }

    /// <summary>Uses another server convention, for example <c>new HotChocolateConvention { Contains = "icontains" }</c>.</summary>
    public Linq2GraphQLSource<TNode, TFilter, TSort> Convention(IGraphQLConvention value)
    {
        convention = value ?? throw new ArgumentNullException(nameof(value));
        checkedColumns = null;
        return this;
    }

    /// <summary>
    /// Fetches only the row fields the columns read (their values, <c>SortBy</c> and <c>FilterBy</c> members, and the
    /// key when it is a member path) instead of every scalar field. Smaller responses, and a lower query cost.
    /// </summary>
    /// <remarks>
    /// Off by default, because a DataView can read fields no column names: cell and list templates, details,
    /// edit forms (which would save the missing fields as empty), <c>CellColor</c> and a <c>KeySelector</c> that is
    /// not a member path. Include those fields in the page function
    /// (<c>.Include(c =&gt; c.Nodes.Select(o =&gt; o.Email))</c>). When a column uses the row in a way that cannot be
    /// traced to fields (the row passed to a method), every scalar field is fetched as without this option.
    /// </remarks>
    public Linq2GraphQLSource<TNode, TFilter, TSort> FetchColumnFieldsOnly(bool value = true)
    {
        fetchColumnFieldsOnly = value;
        return this;
    }

    /// <summary>
    /// Maps a column to GraphQL paths of its own, for columns the server computes (for example a <c>fullName</c>
    /// field). Paths are GraphQL names, such as <c>customer.fullName</c>.
    /// </summary>
    public Linq2GraphQLSource<TNode, TFilter, TSort> MapColumn(string columnId, string? sortPath = null, string? filterPath = null)
    {
        mappedColumns[columnId] = (sortPath, filterPath);
        checkedColumns = null;
        return this;
    }

    /// <summary>
    /// Sends the page query in one batch with the app's own queries, as one request. The function gets the page's
    /// request (its filters, search and sorts) and returns a batch from the generated client's <c>CreateBatch()</c>
    /// with the app's queries added, or null to send the page alone. Create a new batch on each call: a batch
    /// executes only once. The source adds the page query and executes
    /// the batch: the app's <c>OnResult</c> callbacks run before the page returns, and an error in any query of the
    /// batch fails the page.
    /// </summary>
    /// <example>
    /// <code>
    /// tickets.WithBatch(request =&gt; request.Page is { Skip: 0, After: null }
    ///     ? client.CreateBatch().Query(c =&gt; c.Query.Overview(...).Select().OnResult(r =&gt; overview = r))
    ///     : null);
    /// </code>
    /// </example>
    public Linq2GraphQLSource<TNode, TFilter, TSort> WithBatch(Func<DataRequest, object?> value)
    {
        createBatch = value ?? throw new ArgumentNullException(nameof(value));
        return this;
    }

    public async Task<DataPage<TNode>> GetPageAsync(DataRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var paths = ResolvePaths(request);

        var filter = convention.BuildFilter(typeof(TFilter), request.Filters, request.Search, paths);
        if (ReferenceEquals(filter, HotChocolateConvention.MatchesNothing))
        {
            if (createBatch?.Invoke(request) is { } appBatch)
            {
                await GraphQueryRunner.ExecuteBatchAsync(appBatch, cancellationToken).ConfigureAwait(false);
            }

            return new DataPage<TNode>([], 0);
        }

        var sort = (List<TSort>?)convention.BuildSort(typeof(TSort), request.Sorts, paths);
        var graphQuery = query(request.Page, (TFilter?)filter, sort)
                         ?? throw new InvalidOperationException("The page function returned no query.");
        var canPageBack = PagingMode == PagingMode.Cursor && GraphQueryRunner.CanPageBack(graphQuery);
        if (request.Page.Before != null)
        {
            if (!canPageBack)
            {
                throw new InvalidOperationException("The page function's query has no 'last' and 'before' arguments, so it cannot page back.");
            }

            GraphQueryRunner.PageBack(graphQuery, request.Page.Take, request.Page.Before);
        }

        var batch = createBatch?.Invoke(request);
        var result = await GraphQueryRunner.ExecuteAsync<TNode>(graphQuery, NodeFieldsFor(request), batch, cancellationToken).ConfigureAwait(false);

        // Paging back, the rows after 'before' exist whatever the server reports as hasNextPage.
        var hasNextPage = result.HasNextPage || request.Page.Before != null;
        var nextCursor = PagingMode == PagingMode.Cursor && hasNextPage ? result.EndCursor : null;
        return new DataPage<TNode>(result.Items, result.TotalCount, nextCursor, canPageBack ? result.StartCursor : null);
    }

    private IReadOnlyList<PropertyInfo[]>? NodeFieldsFor(DataRequest request)
    {
        if (!fetchColumnFieldsOnly)
        {
            return null;
        }

        if (!ReferenceEquals(request.Columns, fieldsColumns))
        {
            nodeFields = NodeFields.Collect(typeof(TNode), request.Columns);
            fieldsColumns = request.Columns;
        }

        return nodeFields;
    }

    // Column paths become GraphQL paths, checked against the generated inputs once per set of columns.
    private FieldPaths ResolvePaths(DataRequest request)
    {
        if (ReferenceEquals(request.Columns, checkedColumns) && fieldPaths != null)
        {
            // Columns used by this request were checked with the same column list.
            CheckUsed(request, fieldPaths);
            return fieldPaths;
        }

        var problems = new List<string>();
        var columns = new Dictionary<string, GraphQLColumn>(StringComparer.Ordinal);
        foreach (var info in request.Columns)
        {
            mappedColumns.TryGetValue(info.Id, out var mapped);
            var sortPaths = mapped.SortPath != null ? [mapped.SortPath] : MapPaths(info.SortPaths);
            var filterPaths = mapped.FilterPath != null ? [mapped.FilterPath] : MapPaths(info.FilterPaths);
            var filterMode = mapped.FilterPath != null ? FilterPathMode.Exact : info.FilterMode;
            columns[info.Id] = new GraphQLColumn(info.Id, sortPaths ?? [], filterPaths ?? [], filterMode, info.Kind);

            if (info.Sortable)
            {
                CheckSort(info, sortPaths, problems);
            }

            if (info.Filterable || info.Searchable)
            {
                CheckFilter(info, filterPaths, problems);
            }
        }

        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                $"TabBlazor.Linq2GraphQL cannot use these {typeof(TNode).Name} columns: " + string.Join(" ", problems));
        }

        fieldPaths = new FieldPaths(columns);
        checkedColumns = request.Columns;
        CheckUsed(request, fieldPaths);
        return fieldPaths;
    }

    // Columns that are only used by this request (the key sort, a sort on a column not marked sortable).
    private void CheckUsed(DataRequest request, FieldPaths paths)
    {
        var problems = new List<string>();
        foreach (var sort in request.Sorts)
        {
            var info = request.GetColumn(sort.Column);
            if (!info.Sortable)
            {
                CheckSort(info, paths.Get(info.Id).SortPaths, problems);
            }
        }

        foreach (var filter in request.Filters)
        {
            var info = request.GetColumn(filter.Column);
            if (!info.Filterable && !info.Searchable)
            {
                CheckFilter(info, paths.Get(info.Id).FilterPaths, problems);
            }
        }

        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                $"TabBlazor.Linq2GraphQL cannot use these {typeof(TNode).Name} columns: " + string.Join(" ", problems));
        }
    }

    private void CheckSort(DataColumnInfo info, IReadOnlyList<string>? paths, List<string> problems)
    {
        if (paths == null || paths.Count == 0)
        {
            problems.Add($"'{info.Id}' cannot be sorted: it has no member path; set SortBy or call MapColumn.");
            return;
        }

        foreach (var path in paths.Where(p => !convention.Describe(typeof(TFilter), typeof(TSort), p).Sortable))
        {
            problems.Add($"'{info.Id}' cannot be sorted: '{path}' is not sortable on {typeof(TSort).Name}.");
        }
    }

    private void CheckFilter(DataColumnInfo info, IReadOnlyList<string>? paths, List<string> problems)
    {
        if (paths == null || paths.Count == 0)
        {
            problems.Add($"'{info.Id}' cannot be filtered or searched: it has no member path; set FilterBy or call MapColumn.");
            return;
        }

        foreach (var path in paths.Where(p => convention.Describe(typeof(TFilter), typeof(TSort), p).FilterOperators.Count == 0))
        {
            problems.Add($"'{info.Id}' cannot be filtered or searched: '{path}' is not filterable on {typeof(TFilter).Name}.");
        }
    }

    // Null when a member path does not exist on the row type.
    private static IReadOnlyList<string>? MapPaths(IReadOnlyList<string> memberPaths)
    {
        var result = new List<string>(memberPaths.Count);
        foreach (var memberPath in memberPaths)
        {
            var graphQLPath = GraphQLMembers.ToGraphQLPath(typeof(TNode), memberPath);
            if (graphQLPath == null)
            {
                return null;
            }

            result.Add(graphQLPath);
        }

        return result;
    }
}
