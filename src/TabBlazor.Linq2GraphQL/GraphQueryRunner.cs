using System.Collections;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace TabBlazor.Linq2GraphQL;

/// <summary>One page read from a generated connection (cursor) or collection segment (offset) type.</summary>
internal sealed record GraphQLPageResult<TNode>(IReadOnlyList<TNode> Items, int? TotalCount, bool HasNextPage, string? EndCursor,
    string? StartCursor = null);

/// <summary>
/// Runs the query a page function returns (<c>GraphCursorQuery&lt;TConnection&gt;</c> or <c>GraphQuery&lt;TSegment&gt;</c>)
/// and reads nodes, total count and page info through their <c>[GraphQLMember]</c> names, so users need no selectors.
/// </summary>
internal static class GraphQueryRunner
{
    private static readonly ConcurrentDictionary<Type, QueryShape> Shapes = new();

    /// <param name="query">The query the page function returned.</param>
    /// <param name="nodeFields">The row fields to fetch, or null for all of the rows' scalar fields.</param>
    /// <param name="batch">A batch to send the query in, with the app's queries, or null to send it alone.</param>
    /// <param name="cancellationToken">Cancels the request.</param>
    public static async Task<GraphQLPageResult<TNode>> ExecuteAsync<TNode>(object query, IReadOnlyList<PropertyInfo[]>? nodeFields,
        object? batch, CancellationToken cancellationToken)
    {
        var shape = Shapes.GetOrAdd(query.GetType(), QueryShape.For);
        shape.IncludeResultFields(query, nodeFields);

        var execute = shape.Select.Invoke(query, null)!;
        object? result;
        if (batch == null)
        {
            var task = (Task)shape.ExecuteAsync(execute.GetType()).Invoke(execute, [cancellationToken])!;
            await RunAsync(task).ConfigureAwait(false);
            result = task.GetType().GetProperty(nameof(Task<object>.Result))!.GetValue(task);
        }
        else
        {
            var received = new StrongBox<object?>();
            var pageItem = OnResult(execute, received);
            AddToBatch(batch, pageItem);
            await ExecuteBatchAsync(batch, pageItem, cancellationToken).ConfigureAwait(false);
            result = received.Value;
        }

        if (result == null)
        {
            return new GraphQLPageResult<TNode>([], 0, false, null);
        }

        var items = shape.Items.GetValue(result) is IEnumerable list ? list.Cast<TNode>().ToList() : [];
        int? total = shape.TotalCount?.GetValue(result) is int count ? count : null;
        var pageInfo = shape.PageInfo?.GetValue(result);
        var hasNext = pageInfo?.GetType().GetProperty("HasNextPage")?.GetValue(pageInfo) is true;
        var endCursor = pageInfo?.GetType().GetProperty("EndCursor")?.GetValue(pageInfo) as string;
        var startCursor = pageInfo?.GetType().GetProperty("StartCursor")?.GetValue(pageInfo) as string;
        return new GraphQLPageResult<TNode>(items, total, hasNext, endCursor, startCursor);
    }

    /// <summary>True when a cursor query has the <c>last</c> and <c>before</c> arguments, so it can page back.</summary>
    public static bool CanPageBack(object query) => Argument(query, "last") != null && Argument(query, "before") != null;

    /// <summary>Asks a cursor query for the <paramref name="last"/> rows before a cursor, as Linq2GraphQL's own pager does.</summary>
    public static void PageBack(object query, int last, string before)
    {
        SetArgument(query, "first", null);
        SetArgument(query, "after", null);
        SetArgument(query, "last", last);
        SetArgument(query, "before", before);
    }

    private static object? Argument(object query, string graphName)
    {
        var node = query.GetType().GetProperty("QueryNode")?.GetValue(query);
        if (node?.GetType().GetProperty("Arguments")?.GetValue(node) is not IEnumerable arguments)
        {
            return null;
        }

        return arguments.Cast<object?>().FirstOrDefault(a => a?.GetType().GetProperty("GraphName")?.GetValue(a) as string == graphName);
    }

    private static void SetArgument(object query, string graphName, object? value)
    {
        if (Argument(query, graphName) is { } argument)
        {
            argument.GetType().GetProperty("Value")!.SetValue(argument, value);
        }
    }

    /// <summary>Executes a batch from a generated client's <c>CreateBatch()</c>.</summary>
    public static Task ExecuteBatchAsync(object batch, CancellationToken cancellationToken) =>
        ExecuteBatchAsync(batch, null, cancellationToken);

    private static async Task ExecuteBatchAsync(object batch, object? pageItem, CancellationToken cancellationToken)
    {
        var task = (Task)BatchMethod(batch, "ExecuteAsync", typeof(CancellationToken)).Invoke(batch, [cancellationToken])!;
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (Exception ex) when (pageItem != null && PageCostError(ex, pageItem) is { } costError)
        {
            throw costError;
        }
    }

    // The cost message blames the page's filter variables, so an app query over the limit keeps its own error.
    private static GraphQLCostLimitException? PageCostError(Exception exception, object pageItem)
    {
        var alias = pageItem.GetType().GetProperty("Alias", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(pageItem) as string;
        var failures = exception is AggregateException aggregate ? aggregate.InnerExceptions : [exception];
        return failures.Where(f => alias == null || RequestCarries(f, alias))
            .Select(GraphQLCostLimitException.From)
            .FirstOrDefault(e => e != null);
    }

    private static bool RequestCarries(Exception failure, string alias) =>
        failure.GetType().GetProperty("GraphQLQuery")?.GetValue(failure) is string query &&
        Regex.IsMatch(query, $@"(?<![\w$]){Regex.Escape(alias)}:");

    private static async Task RunAsync(Task task)
    {
        try
        {
            await task.ConfigureAwait(false);
        }
        catch (Exception ex) when (GraphQLCostLimitException.From(ex) is { } costError)
        {
            throw costError;
        }
    }

    private static object OnResult(object execute, StrongBox<object?> received)
    {
        var onResult = execute.GetType().GetMethods().SingleOrDefault(m => m.Name == "OnResult" &&
                           m.GetParameters() is [{ ParameterType: { IsGenericType: true } type }] &&
                           type.GetGenericTypeDefinition() == typeof(Action<>))
                       ?? throw new InvalidOperationException(
                           "This Linq2GraphQL client cannot batch queries (it has no OnResult); WithBatch needs a newer Linq2GraphQL.");
        var resultType = onResult.GetParameters()[0].ParameterType.GetGenericArguments()[0];
        var store = typeof(GraphQueryRunner).GetMethod(nameof(Store), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(resultType).Invoke(null, [received]);
        return onResult.Invoke(execute, [store])!;
    }

    private static Action<T> Store<T>(StrongBox<object?> received) => value => received.Value = value;

    private static void AddToBatch(object batch, object item)
    {
        var query = BatchMethod(batch, "Query", null);
        var factoryArgs = query.GetParameters()[0].ParameterType.GetGenericArguments();
        var factory = typeof(GraphQueryRunner).GetMethod(nameof(Returning), BindingFlags.NonPublic | BindingFlags.Static)!
            .MakeGenericMethod(factoryArgs).Invoke(null, [item]);
        query.Invoke(batch, [factory]);
    }

    private static Func<TClient, TItem> Returning<TClient, TItem>(TItem item) => _ => item;

    private static MethodInfo BatchMethod(object batch, string name, Type? parameter)
    {
        var method = ClientRuntime.IsRuntimeType(batch.GetType())
            ? batch.GetType().GetMethods().SingleOrDefault(m => m.Name == name && m.GetParameters() is [var p] &&
                                                                 (parameter == null ? p.ParameterType.IsGenericType : p.ParameterType == parameter))
            : null;
        return method ?? throw new InvalidOperationException(
            $"WithBatch must return a batch from the generated client's CreateBatch(), not {batch.GetType().Name}.");
    }

    private sealed class QueryShape
    {
        public required MethodInfo Select { get; init; }
        public required PropertyInfo Items { get; init; }
        public PropertyInfo? TotalCount { get; init; }
        public PropertyInfo? PageInfo { get; init; }
        public required Type ResultType { get; init; }
        public required MethodInfo Include { get; init; }

        private readonly ConcurrentDictionary<Type, MethodInfo> executeMethods = new();

        public static QueryShape For(Type queryType)
        {
            var resultType = ClientRuntime.QueryResultType(queryType)
                             ?? throw new InvalidOperationException(
                                 $"The page function must return a Linq2GraphQL query (GraphCursorQuery<T> or GraphQuery<T>), not {queryType.Name}.");
            var members = GraphQLMembers.Of(resultType);
            var items = members.GetValueOrDefault("nodes") ?? members.GetValueOrDefault("items")
                        ?? throw new InvalidOperationException(
                            $"{resultType.Name} has neither 'nodes' nor 'items'; the query must return a paged connection or collection segment.");

            return new QueryShape
            {
                ResultType = resultType,
                Select = queryType.GetMethod("Select", Type.EmptyTypes)
                         ?? throw new InvalidOperationException($"{queryType.Name} has no Select() method."),
                Include = queryType.GetMethods().Single(m => m.Name == "Include" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1),
                Items = items,
                TotalCount = members.GetValueOrDefault("totalCount"),
                PageInfo = members.GetValueOrDefault("pageInfo")
            };
        }

        public MethodInfo ExecuteAsync(Type executeType) => executeMethods.GetOrAdd(executeType, static t =>
            t.GetMethod("ExecuteAsync", [typeof(CancellationToken)])
            ?? throw new InvalidOperationException($"{t.Name} has no ExecuteAsync(CancellationToken)."));

        // The page needs its rows (their scalar fields, or the given fields), the total and the page info, whatever
        // the page function included. Including the rows as such makes Linq2GraphQL add all their scalar fields;
        // including paths below them adds just those.
        public void IncludeResultFields(object query, IReadOnlyList<PropertyInfo[]>? nodeFields)
        {
            if (nodeFields is { Count: > 0 })
            {
                foreach (var fields in nodeFields)
                {
                    IncludeNodeField(query, fields);
                }
            }
            else
            {
                IncludeMember(query, Items);
            }

            if (TotalCount != null)
            {
                IncludeMember(query, TotalCount);
            }

            if (PageInfo != null)
            {
                IncludeMember(query, PageInfo);
            }
        }

        // c => c.Nodes.Select(n => n.Customer.Name)
        private void IncludeNodeField(object query, PropertyInfo[] fields)
        {
            var nodeType = GraphQLMembers.ElementType(Items.PropertyType);
            var node = Expression.Parameter(nodeType, "n");
            Expression body = node;
            foreach (var field in fields)
            {
                body = Expression.Property(body, field);
            }

            var connection = Expression.Parameter(ResultType, "c");
            var select = Expression.Call(typeof(Enumerable), nameof(Enumerable.Select), [nodeType, body.Type],
                Expression.Property(connection, Items), Expression.Lambda(body, node));
            Include.MakeGenericMethod(select.Type).Invoke(query, [Expression.Lambda(select, connection)]);
        }

        private void IncludeMember(object query, PropertyInfo member)
        {
            var parameter = Expression.Parameter(ResultType, "c");
            var lambda = Expression.Lambda(Expression.Property(parameter, member), parameter);
            Include.MakeGenericMethod(member.PropertyType).Invoke(query, [lambda]);
        }
    }
}
