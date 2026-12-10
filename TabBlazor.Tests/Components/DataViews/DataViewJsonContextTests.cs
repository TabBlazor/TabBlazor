#nullable enable
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace TabBlazor.Tests.Components.DataViews
{
    public class DataViewJsonContextTests
    {
        private enum Status { Open, Shipped }

        private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = JsonTypeInfoResolver.Combine(DataViewJsonContext.Default, new DefaultJsonTypeInfoResolver())
        };

        [Fact]
        public void Serializes_a_request_with_filter_values_of_app_types()
        {
            var column = new DataColumnInfo("status", typeof(Status), ["Status"], ["Status"], FilterPathMode.Exact, null);
            var request = new DataRequest(PageRequest.Offset(20, 10), [new SortSpec("status", Descending: true)],
                SearchSpec.Parse("ada", SearchMode.Words, ["status"]), [new FilterSpec("status", FilterOperator.Equals, Status.Shipped)], [column]);

            using var json = JsonDocument.Parse(JsonSerializer.Serialize(request, Options));

            Assert.Equal(20, json.RootElement.GetProperty("page").GetProperty("skip").GetInt32());
            Assert.True(json.RootElement.GetProperty("sorts")[0].GetProperty("descending").GetBoolean());
            Assert.Equal(1, json.RootElement.GetProperty("filters")[0].GetProperty("value").GetInt32());
            Assert.Equal("status", json.RootElement.GetProperty("columns")[0].GetProperty("id").GetString());
        }

        [Fact]
        public void Round_trips_a_view_state()
        {
            var state = new DataViewState { Page = 2, PageSize = 25, Search = "ada", Sorts = [new SortSpec("orderDate", true)] };

            var copy = JsonSerializer.Deserialize(JsonSerializer.Serialize(state, DataViewJsonContext.Default.DataViewState), DataViewJsonContext.Default.DataViewState);

            Assert.Equal(state, copy);
        }
    }
}
