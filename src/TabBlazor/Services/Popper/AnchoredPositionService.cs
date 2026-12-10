using System.Text.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace TabBlazor.Services;

/// <summary>
/// Fixed positioning for a <see cref="Dropdown"/> with <see cref="Positioning.Fixed"/> when Popper is not enabled.
/// Places the menu below or above its trigger, inside the viewport, and follows the trigger on scroll.
/// </summary>
internal sealed class AnchoredPositionService(IJSRuntime js) : IPopperService
{
    public async Task<IPopperInstance> CreateAsync(ElementReference reference, ElementReference popper, PopperOptions options)
    {
        await using var module = await js.InvokeAsync<IJSObjectReference>("import", "./_content/TabBlazor/js/popper-interop.js");
        var instance = await module.InvokeAsync<IJSObjectReference>("createAnchored", reference, popper,
            JsonSerializer.SerializeToElement(new AnchoredJsOptions(options.Placement.ToPopperString(), options.Offset), TabBlazorJsonContext.Default.AnchoredJsOptions));
        return new PopperInstance(instance);
    }
}
