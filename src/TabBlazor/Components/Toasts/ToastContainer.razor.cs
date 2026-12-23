using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using TabBlazor.Services;

namespace TabBlazor
{
    public partial class ToastContainer : ComponentBase, IDisposable
    {
        [Inject] public ToastService ToastService { get; set; }
        [Inject] private OverlayLayerService OverlayLayers { get; set; }

        /// <summary>
        /// Set by the top native dialog, which renders the toasts while it is open: everything outside it is inert.
        /// </summary>
        [Parameter] public bool InNativeDialog { get; set; }

        private bool hadNative;
        private string TopClass => InNativeDialog ? "top-0" : null;

        protected override void OnInitialized()
        {
            ToastService.OnChanged += OnToastChanged;
            hadNative = OverlayLayers.HasNative;
            OverlayLayers.OnChanged += OnOverlayLayersChanged;
        }

        private void OnOverlayLayersChanged()
        {
            if (hadNative != OverlayLayers.HasNative)
            {
                hadNative = OverlayLayers.HasNative;
                _ = InvokeAsync(StateHasChanged);
            }
        }

        public async Task OnToastChanged()
        {
            await InvokeAsync(() => { StateHasChanged(); });
        }

        public void Dispose()
        {
           ToastService.OnChanged -= OnToastChanged;
           OverlayLayers.OnChanged -= OnOverlayLayersChanged;
        }
    }
}