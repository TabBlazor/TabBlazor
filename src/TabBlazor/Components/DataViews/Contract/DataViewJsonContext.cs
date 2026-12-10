using System.Text.Json;
using System.Text.Json.Serialization;

namespace TabBlazor;

/// <summary>
/// Source-generated JSON metadata for <see cref="DataRequest"/> and <see cref="DataViewState"/>. Use it in Blazor
/// WebAssembly apps that trim: trimming removes the constructor parameter names that reflection-based JSON needs for
/// these records. Combine it with reflection for your own types, for example
/// <c>JsonTypeInfoResolver.Combine(DataViewJsonContext.Default, new DefaultJsonTypeInfoResolver())</c>. For a
/// <see cref="DataPage{TItem}"/>, add <c>[JsonSerializable(typeof(DataPage&lt;YourItem&gt;))]</c> to a context in your app.
/// </summary>
[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(DataRequest))]
[JsonSerializable(typeof(DataViewState))]
[JsonSerializable(typeof(string))]
[JsonSerializable(typeof(int))]
[JsonSerializable(typeof(long))]
[JsonSerializable(typeof(double))]
[JsonSerializable(typeof(decimal))]
[JsonSerializable(typeof(bool))]
[JsonSerializable(typeof(DateTime))]
[JsonSerializable(typeof(DateTimeOffset))]
[JsonSerializable(typeof(DateOnly))]
[JsonSerializable(typeof(TimeOnly))]
[JsonSerializable(typeof(Guid))]
[JsonSerializable(typeof(object[]))]
[JsonSerializable(typeof(List<object>))]
public partial class DataViewJsonContext : JsonSerializerContext;
