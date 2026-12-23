using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Options;
using Microsoft.JSInterop;
using System;
using System.Threading.Tasks;
using TabBlazor.Services;

namespace TabBlazor
{
    /// <summary>
    /// Renders a single open modal's chrome (header, body, sizing, dragging). Created internally by
    /// <see cref="IModalService"/>; you usually don't place this directly.
    /// </summary>
    public partial class ModalView : ComponentBase, IDisposable, IAsyncDisposable
    {

        [Inject] protected TablerService TablerService { get; set; }
        [Inject] private IModalService ModalService { get; set; }
        [Inject] private OverlayLayerService OverlayLayers { get; set; }
        [Inject] private IOptionsMonitor<TablerOptions> TablerOptions { get; set; }
        /// <summary>The modal title.</summary>
        [Parameter] public string Title { get; set; }
        /// <summary>The modal appearance/behavior options (size, draggable, close triggers, etc.).</summary>
        [Parameter] public ModalOptions Options { get; set; }
        /// <summary>The modal body content.</summary>
        [Parameter] public RenderFragment ChildContent { get; set; }
        /// <summary>Raised when the modal is closed.</summary>
        [Parameter] public EventCallback OnClosed { get; set; }

        public string HeaderCssClass { get; private set; }
        private ElementReference BlurContainer;
        protected ElementReference dragContainer { get; set; }
        protected ElementReference contentContainer { get; set; }

        private bool isDragged;
        private bool isInitialized;
        private bool isTopMost;
        private bool closedByBrowser;
        private bool dialogShown;
        private bool disposed;
        private readonly string titleId = $"modal-title-{Guid.CreateVersion7():N}";

        private double startX, startY, offsetX, offsetY;
        private ModalViewSettings modalViewSettings;

        internal bool IsNative { get; private set; }
        private ModalDefaults Defaults => TablerOptions.CurrentValue.Overlays.Modal;
        private bool ShowHeader => Options.ShowHeader ?? Defaults.ShowHeader;
        private bool ShowCloseButton => Options.ShowCloseButton ?? Defaults.ShowCloseButton;
        private bool Scrollable => Options.Scrollable ?? Defaults.Scrollable;
        private bool CloseOnClickOutside => Options.CloseOnClickOutside ?? Defaults.CloseOnClickOutside;
        private bool BlurBackground => Options.BlurBackground ?? Defaults.BlurBackground;
        private bool Backdrop => Options.Backdrop ?? Defaults.Backdrop;
        private bool CloseOnEsc => Options.CloseOnEsc ?? Defaults.CloseOnEsc;
        private bool Draggable => Options.Draggable ?? Defaults.Draggable;

        protected override void OnInitialized()
        {
            IsNative = OverlayLayers.HasNative || (Options.UseNativeDialog ?? TablerOptions.CurrentValue.Overlays.UseNativeDialog);
            modalViewSettings = ModalService.RegisterModalView(this);
            isTopMost = OverlayLayers.IsTopMost(modalViewSettings.ZIndex);
            OverlayLayers.OnChanged += OnOverlayLayersChanged;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            await base.OnAfterRenderAsync(firstRender);

            if (IsNative && (firstRender || (closedByBrowser && isTopMost)))
            {
                closedByBrowser = false;
                dialogShown = true;
                await TablerService.ShowDialogAsync(BlurContainer, titleId, modal: true);
            }

            if (!isInitialized)
            {
                if (!IsNative)
                {
                    await BlurContainer.FocusAsync();
                }

                if (Draggable)
                {
                    await TablerService.SetElementProperty(dragContainer, "draggable", true);
                    await TablerService.DisableDraggable(dragContainer, contentContainer);
                }
                isInitialized = true;
            }
        }

        public void Close()
        {
            OnClosed.InvokeAsync();
        }

        private string GetModalStyle()
        {
            return isDragged ? $"position:absolute; top: {offsetY}px; left: {offsetX}px;" : $"top: {modalViewSettings.TopOffset}px";
        }

        private void OnDragStart(DragEventArgs args)
        {
            if (!Draggable) { return; }

            if (!isDragged)
            {
                offsetX = args.ClientX - args.OffsetX;
                offsetY = args.ClientY - args.OffsetY;
            }
            startX = args.ClientX;
            startY = args.ClientY;
        }

        private void OnDragEnd(DragEventArgs args)
        {
            if (!Draggable) { return; }

            isDragged = true;
            offsetX += args.ClientX - startX;
            offsetY += args.ClientY - startY;
        }

        private void OnOverlayLayersChanged()
        {
            var isNowTopMost = OverlayLayers.IsTopMost(modalViewSettings.ZIndex);
            if (IsNative && isTopMost != isNowTopMost)
            {
                isTopMost = isNowTopMost;
                _ = InvokeAsync(StateHasChanged);
            }
        }

        private void OnCancel()
        {
            if (CloseOnEsc)
            {
                Close();
            }
        }

        // A browser can close a dialog itself, for example on a second back gesture. Its owner decides, so it opens again.
        private void OnClosedByBrowser()
        {
            closedByBrowser = true;
        }

        protected void OnKeyDown(KeyboardEventArgs e)
        {
            if (e.Key == "Escape" && CloseOnEsc && OverlayLayers.IsTopMost(modalViewSettings.ZIndex))
            {
                Close();
            }
        }

        protected void OnClickOutside(MouseEventArgs e)
        {
            if (CloseOnClickOutside && OverlayLayers.IsTopMost(modalViewSettings.ZIndex))
            {
                Close();
            }
        }

        protected string GetModalWrapperClasses() => new ClassBuilder()
            .AddIf(Options.ModalCssClass, Options.ModalCssClass != null)
            .AddIf("modal-blur", BlurBackground)
            .AddIf("modal-no-backdrop", IsNative && !Backdrop)
            .ToString();

        protected string GetModalBodyCss() => new ClassBuilder()
             .Add("modal-body")
             .AddIf(Options.ModalBodyCssClass, Options.ModalBodyCssClass != null)
            .ToString();

        protected string GetModalCss() => new ClassBuilder()
                .Add("modal-dialog")
                .AddIf("modal-sm", Options.Size == ModalSize.Small)
                .AddIf("modal-lg", Options.Size == ModalSize.Large)
                .AddIf("modal-xl", Options.Size == ModalSize.XLarge)
                .AddIf("modal-max", Options.Size == ModalSize.Maximized)
                .AddIf("modal-fullscreen", Options.Fullscreen == ModalFullscreen.Allways)
                .AddIf("modal-fullscreen-sm-down", Options.Fullscreen == ModalFullscreen.BelowSmall)
                .AddIf("modal-fullscreen-md-down", Options.Fullscreen == ModalFullscreen.BelowMedium)
                .AddIf("modal-fullscreen-lg-down", Options.Fullscreen == ModalFullscreen.BelowLarge)
                .AddIf("modal-fullscreen-xl-down", Options.Fullscreen == ModalFullscreen.BelowXLarge)
                .AddIf("modal-fullscreen-xxl-down", Options.Fullscreen == ModalFullscreen.BelowXXLarge)
                .AddIf("modal-dialog-scrollable", Scrollable)
                .AddIf("modal-dialog-centered", Options.VerticalPosition == ModalVerticalPosition.Centered)
                .ToString();

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            OverlayLayers.OnChanged -= OnOverlayLayersChanged;
            ModalService.UnRegisterModalView(this);
        }

        public async ValueTask DisposeAsync()
        {
            Dispose();
            if (!dialogShown)
            {
                return;
            }

            try
            {
                await TablerService.CloseDialogAsync(BlurContainer, titleId);
            }
            catch (JSDisconnectedException)
            {
            }
            catch (TaskCanceledException)
            {
            }
        }
    }
}
