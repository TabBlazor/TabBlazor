using Microsoft.AspNetCore.Components;
using Bunit.Rendering;
using Microsoft.Extensions.DependencyInjection;

namespace TabBlazor.Tests
{
    public abstract class TabBlazorTestContext : BunitContext
    {
        private bool rendererInfoSet;

        protected TabBlazorTestContext()
        {
            Services.AddTabBlazor();
            JSInterop.Mode = JSRuntimeMode.Loose;
        }

        public new void SetRendererInfo(RendererInfo? rendererInfo)
        {
            rendererInfoSet = true;
            base.SetRendererInfo(rendererInfo);
        }

        public override IRenderedComponent<TComponent> Render<TComponent>(RenderFragment renderFragment)
        {
            UseInteractiveRendererUnlessSet();
            return base.Render<TComponent>(renderFragment);
        }

        public override IRenderedComponent<ContainerFragment> Render(RenderFragment renderFragment)
        {
            UseInteractiveRendererUnlessSet();
            return base.Render(renderFragment);
        }

        private void UseInteractiveRendererUnlessSet()
        {
            if (!rendererInfoSet)
            {
                SetRendererInfo(new RendererInfo("Server", true));
            }
        }
    }
}
