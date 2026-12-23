using Microsoft.Extensions.DependencyInjection;
using TabBlazor.Components.Offcanvas;

namespace TabBlazor;

public partial class OffcanvasContainer : IDisposable
{
    // The open panels and those that play their closing animation, the lowest one first.
    private readonly List<OffcanvasModel> panels = [];
    private readonly HashSet<OffcanvasModel> hidingPanels = [];
    private readonly CancellationTokenSource disposal = new();

    [Inject] private IOffcanvasService offcanvasService { get; set; }
    [Inject] private IServiceProvider Services { get; set; }

    private bool IsOpen(OffcanvasModel panel) => offcanvasService.Models.Contains(panel);

    protected override void OnInitialized()
    {
        panels.AddRange(offcanvasService.Models.Reverse());
        offcanvasService.OnChanged += OnPanelsChanged;

        base.OnInitialized();
    }

    private void OnPanelsChanged()
    {
        var closing = panels.Where(panel => !IsOpen(panel)).Except(hidingPanels).ToList();
        panels.AddRange(offcanvasService.Models.Except(panels).Reverse());
        StateHasChanged();
        foreach (var panel in closing)
        {
            hidingPanels.Add(panel);
            _ = RemoveAfterAnimationAsync(panel);
        }
    }

    private async Task RemoveAfterAnimationAsync(OffcanvasModel panel)
    {
        var timeProvider = Services.GetService<TimeProvider>() ?? TimeProvider.System;
        try
        {
            await Task.Delay(Offcanvas.HideDuration, timeProvider, disposal.Token);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        await InvokeAsync(() =>
        {
            panels.Remove(panel);
            hidingPanels.Remove(panel);
            StateHasChanged();
        });
    }

    private void Close(OffcanvasModel panel)
    {
        if (IsOpen(panel))
        {
            offcanvasService.Close();
        }
    }

    public void Dispose()
    {
        offcanvasService.OnChanged -= OnPanelsChanged;
        disposal.Cancel();
    }
}
