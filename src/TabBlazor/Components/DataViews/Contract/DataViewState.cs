#nullable enable
namespace TabBlazor;

/// <summary>
/// The serializable state of a <c>DataView</c>: paging, sort, search and filters. Columns are referred to by
/// their <see cref="DataColumnInfo.Id"/>, with the same operators as <see cref="DataRequest"/>.
/// Two states are equal when all their values are equal.
/// </summary>
public sealed record DataViewState
{
    /// <summary>The 1-based page number.</summary>
    public int Page { get; init; } = 1;

    /// <summary>The page size.</summary>
    public int PageSize { get; init; }

    /// <summary>The sorts, in priority order (one in version 1).</summary>
    public IReadOnlyList<SortSpec> Sorts { get; init; } = [];

    /// <summary>The global search text, or null.</summary>
    public string? Search { get; init; }

    /// <summary>The column filters.</summary>
    public IReadOnlyList<FilterSpec> Filters { get; init; } = [];

    /// <summary>
    /// With cursor paging: the cursor that loads <see cref="Page"/> (its <see cref="PageRequest.After"/>). A cursor
    /// source restores a page after the first only with this or <see cref="Before"/>; without them it starts on page 1.
    /// </summary>
    public string? After { get; init; }

    /// <summary>With cursor paging: the cursor that loads <see cref="Page"/> paging back (its <see cref="PageRequest.Before"/>).</summary>
    public string? Before { get; init; }

    public bool Equals(DataViewState? other) =>
        other is not null &&
        Page == other.Page &&
        PageSize == other.PageSize &&
        After == other.After &&
        Before == other.Before &&
        string.Equals(Search ?? string.Empty, other.Search ?? string.Empty, StringComparison.Ordinal) &&
        Sorts.SequenceEqual(other.Sorts) &&
        Filters.SequenceEqual(other.Filters, FilterSpecComparer.Instance);

    /// <summary>
    /// True when sort, search and filters match, ignoring paging: filters in any order, a blank search the same as none.
    /// An empty sort list does not match a non-empty one, so a cleared default sort counts as a change.
    /// Compare states read back from the view (<c>StateChanged</c>, <c>CurrentState</c>): it holds filter values
    /// converted to the column types, so a filter built with text for an enum or number column does not match.
    /// </summary>
    public bool MatchesView(DataViewState other) =>
        string.Equals(DataViewUrlState.NormalizeSearch(Search), DataViewUrlState.NormalizeSearch(other.Search), StringComparison.Ordinal) &&
        Sorts.SequenceEqual(other.Sorts) &&
        FiltersMatch(Filters, other.Filters);

    internal static bool FiltersMatch(IReadOnlyList<FilterSpec> a, IReadOnlyList<FilterSpec> b)
    {
        if (a.Count != b.Count)
        {
            return false;
        }

        var unmatched = b.ToList();
        foreach (var filter in a)
        {
            var index = unmatched.FindIndex(other => FilterSpecComparer.Instance.Equals(filter, other));
            if (index < 0)
            {
                return false;
            }

            unmatched.RemoveAt(index);
        }

        return true;
    }

    public override int GetHashCode() => HashCode.Combine(Page, PageSize, Search ?? string.Empty, Sorts.Count, Filters.Count);

    internal sealed class FilterSpecComparer : IEqualityComparer<FilterSpec>
    {
        public static FilterSpecComparer Instance { get; } = new();

        public bool Equals(FilterSpec? x, FilterSpec? y) =>
            x is not null && y is not null &&
            x.Column == y.Column && x.Operator == y.Operator &&
            ValueEquals(x.Value, y.Value) && ValueEquals(x.Value2, y.Value2);

        public int GetHashCode(FilterSpec obj) => HashCode.Combine(obj.Column, obj.Operator);

        private static bool ValueEquals(object? a, object? b)
        {
            if (Equals(a, b))
            {
                return true;
            }

            if (a is System.Collections.IEnumerable ea and not string && b is System.Collections.IEnumerable eb and not string)
            {
                return ea.Cast<object?>().SequenceEqual(eb.Cast<object?>());
            }

            return false;
        }
    }
}
