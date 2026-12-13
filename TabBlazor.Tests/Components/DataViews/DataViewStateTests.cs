#nullable enable
namespace TabBlazor.Tests.Components.DataViews
{
    public class DataViewStateTests
    {
        private static readonly DataViewState View = new()
        {
            Sorts = [new SortSpec("orderDate", true)],
            Search = "odin",
            Filters =
            [
                new FilterSpec("status", FilterOperator.In, new[] { "Open", "Pending" }),
                new FilterSpec("total", FilterOperator.Between, 100m, 200m)
            ]
        };

        [Fact]
        public void MatchesView_ignores_paging()
        {
            Assert.True((View with { Page = 3, PageSize = 50 }).MatchesView(View));
        }

        [Fact]
        public void MatchesView_ignores_filter_order()
        {
            Assert.True((View with { Filters = [View.Filters[1], View.Filters[0]] }).MatchesView(View));
        }

        [Fact]
        public void MatchesView_treats_blank_and_null_search_as_equal()
        {
            Assert.True((View with { Search = "   " }).MatchesView(View with { Search = null }));
            Assert.True((View with { Search = "" }).MatchesView(View with { Search = null }));
        }

        [Fact]
        public void MatchesView_does_not_match_when_search_differs()
        {
            Assert.False((View with { Search = "thor" }).MatchesView(View));
        }

        [Fact]
        public void MatchesView_does_not_match_an_empty_sort_with_a_set_one()
        {
            Assert.False((View with { Sorts = [] }).MatchesView(View));
        }

        [Fact]
        public void MatchesView_does_not_match_when_sort_direction_differs()
        {
            Assert.False((View with { Sorts = [new SortSpec("orderDate")] }).MatchesView(View));
        }

        [Fact]
        public void MatchesView_does_not_match_when_a_filter_differs_or_is_missing()
        {
            Assert.False((View with { Filters = [View.Filters[0]] }).MatchesView(View));
            Assert.False((View with { Filters = [View.Filters[0], new FilterSpec("total", FilterOperator.Between, 100m, 300m)] }).MatchesView(View));
            Assert.False((View with { Filters = [View.Filters[0], View.Filters[0]] }).MatchesView(View));
        }

        [Fact]
        public void MatchesView_does_not_match_lists_with_different_duplicates()
        {
            var a = new FilterSpec("name", FilterOperator.Contains, "a");
            var b = new FilterSpec("name", FilterOperator.Contains, "b");

            Assert.False(new DataViewState { Filters = [a, a, b] }.MatchesView(new DataViewState { Filters = [a, b, b] }));
        }

        [Fact]
        public void Equals_still_includes_paging()
        {
            Assert.NotEqual(View with { Page = 2 }, View);
        }
    }
}
