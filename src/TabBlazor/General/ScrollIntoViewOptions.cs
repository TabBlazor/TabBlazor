using System.Text.Json;
using System.Text.Json.Serialization;

namespace TabBlazor;

public class ScrollIntoViewOptions
{
    [JsonPropertyName("behavior")]
    public ScrollBehavior? Behavior { get; set; }

    [JsonPropertyName("block")]
    public ScrollLogicalPosition? Block { get; set; }

    [JsonPropertyName("inline")]
    public ScrollLogicalPosition? Inline { get; set; }

    [JsonPropertyName("container")]
    public ScrollContainer? Container { get; set; }
}

[JsonConverter(typeof(LowerCaseEnumConverter<ScrollContainer>))]
public enum ScrollContainer
{
    Parent,
    Viewport,
    Nearest
}

[JsonConverter(typeof(LowerCaseEnumConverter<ScrollBehavior>))]
public enum ScrollBehavior
{
    Auto,
    Instant,
    Smooth
}

[JsonConverter(typeof(LowerCaseEnumConverter<ScrollLogicalPosition>))]
public enum ScrollLogicalPosition
{
    Start,
    Center,
    End,
    Nearest
}

internal class LowerCaseEnumConverter<TEnum>() : JsonStringEnumConverter<TEnum>(JsonNamingPolicy.CamelCase) where TEnum : struct, Enum;
