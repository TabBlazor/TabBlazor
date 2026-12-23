using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace TabBlazor
{
    public partial class ResizeObserver : TablerBaseComponent, IDisposable
    {
        [Inject] private IJSRuntime jSRuntime { get; set; }
        [Parameter] public string Tag { get; set; } = "div";
         [Parameter] public EventCallback<ResizeObserverEntry> OnResized { get; set; }
        [Parameter] public EventCallback<ResizeObserverEntry> OnWidthResized { get; set; }
        [Parameter] public EventCallback<ResizeObserverEntry> OnHeightResized { get; set; }


        private ElementReference elementRef;
        private ResizeObserverEntry currentEntry;
        private DotNetObjectReference<ResizeObserver> selfReference;

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (firstRender)
            {
                selfReference = DotNetObjectReference.Create(this);
                await jSRuntime.InvokeVoidAsync("tabBlazor.addResizeObserver", elementRef, selfReference);
            }
        }

        protected override string ClassNames => ClassBuilder
            .Add(BackgroundColor.GetColorClass("bg"))
            .Add(TextColor.GetColorClass("text"))
            .ToString();

        [JSInvokable]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicProperties, typeof(ResizeObserverEntry))]
        [DynamicDependency(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor | DynamicallyAccessedMemberTypes.PublicProperties, typeof(ContentRect))]
        public async Task ElementResized(ResizeObserverEntry resizeObserverEntry)
        {
            await OnResized.InvokeAsync(resizeObserverEntry);
            if (currentEntry?.ContentRect?.Width != resizeObserverEntry?.ContentRect?.Width)
            {
                await OnWidthResized.InvokeAsync(resizeObserverEntry);
            }
           
            if (currentEntry?.ContentRect?.Height != resizeObserverEntry?.ContentRect?.Height)
            {
                await OnHeightResized.InvokeAsync(resizeObserverEntry);
            }

            currentEntry = resizeObserverEntry;
        }

        public void Dispose() => selfReference?.Dispose();
    }
}