using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace TabBlazor.Tests.Components
{
    public class ClickOutsideTests : TabBlazorTestContext
    {
        private IRenderedComponent<Dropdown> RenderDropdown() => Render<Dropdown>(p => p
            .AddChildContent("Trigger")
            .Add(d => d.DropdownTemplate, (RenderFragment)(b => b.AddContent(0, "Menu"))));

        private DotNetObjectReference<ClickOutside> LastReference() =>
            (DotNetObjectReference<ClickOutside>)JSInterop.Invocations["tabBlazor.clickOutsideHandler.addEvent"].Last().Arguments[2];

        [Fact]
        public async Task Click_outside_closes_the_dropdown_each_time_it_opens()
        {
            var cut = RenderDropdown();

            for (var i = 0; i < 2; i++)
            {
                cut.Find("div.dropdown").Click();
                Assert.True(cut.Instance.IsExpanded);

                await cut.InvokeAsync(LastReference().Value.InvokeClickOutside);
                Assert.False(cut.Instance.IsExpanded);
            }

            Assert.Equal(2, JSInterop.Invocations["tabBlazor.clickOutsideHandler.addEvent"].Count);
            Assert.NotEmpty(JSInterop.Invocations["tabBlazor.clickOutsideHandler.removeEvent"]);
        }

        [Theory]
        [InlineData(ClickOutside.RegisterStrategy.OnRender, 1)]
        [InlineData(ClickOutside.RegisterStrategy.OnClick, 0)]
        public void Registers_by_strategy(ClickOutside.RegisterStrategy strategy, int registrationsBeforeClick)
        {
            var cut = Render<ClickOutside>(p => p.Add(c => c.Strategy, strategy).AddChildContent("Content"));
            Assert.Equal(registrationsBeforeClick, JSInterop.Invocations["tabBlazor.clickOutsideHandler.addEvent"].Count);

            cut.Find("span").Click();

            Assert.Single(JSInterop.Invocations["tabBlazor.clickOutsideHandler.addEvent"]);
        }

        [Fact]
        public async Task Disposal_removes_the_handler_and_frees_the_component()
        {
            var cut = RenderDropdown();
            cut.Find("div.dropdown").Click();
            var reference = LastReference();

            await DisposeComponentsAsync();

            Assert.Single(JSInterop.Invocations["tabBlazor.clickOutsideHandler.removeEvent"]);
            Assert.Throws<ObjectDisposedException>(() => reference.Value);
        }

        [Fact]
        public async Task Makes_no_js_call_when_never_opened()
        {
            RenderDropdown();

            await DisposeComponentsAsync();

            Assert.DoesNotContain(JSInterop.Invocations, i => i.Identifier.StartsWith("tabBlazor.clickOutsideHandler"));
        }

        [Fact]
        public async Task ResizeObserver_disposal_frees_the_component()
        {
            Render<ResizeObserver>(p => p.AddChildContent("Content"));
            var reference = (DotNetObjectReference<ResizeObserver>)JSInterop.Invocations["tabBlazor.addResizeObserver"].Single().Arguments[1];
            Assert.NotNull(reference.Value);

            await DisposeComponentsAsync();

            Assert.Throws<ObjectDisposedException>(() => reference.Value);
        }
    }
}
