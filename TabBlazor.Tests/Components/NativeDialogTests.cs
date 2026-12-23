using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using TabBlazor.Services;

namespace TabBlazor.Tests.Components
{
    public class NativeDialogTests : TabBlazorTestContext
    {
        private OverlayLayerService OverlayLayers => Services.GetRequiredService<OverlayLayerService>();
        private IModalService ModalService => Services.GetRequiredService<IModalService>();
        private IOffcanvasService OffcanvasService => Services.GetRequiredService<IOffcanvasService>();

        private void Configure(Action<OverlayOptions> configure) =>
            Services.Configure<TablerOptions>(options => configure(options.Overlays));

        private IRenderedComponent<ModalContainer> ShowModal(ModalOptions? options = null)
        {
            var cut = Render<ModalContainer>();
            AddModal(cut, options);
            return cut;
        }

        private void AddModal(IRenderedComponent<ModalContainer> cut, ModalOptions? options = null) =>
            cut.InvokeAsync(() => ModalService.ShowAsync("Title", new RenderComponent<Badge>(), options));

        private IRenderedComponent<OffcanvasView> RenderOffcanvas(OffcanvasOptions options, Action? onClosed = null) =>
            Render<OffcanvasView>(p => p
                .Add(o => o.Title, "Panel")
                .Add(o => o.Options, options)
                .Add(o => o.OnClosed, onClosed ?? (() => { })));

        [Fact]
        public void Modal_is_not_native_by_default()
        {
            var cut = ShowModal();

            Assert.Empty(cut.FindAll("dialog"));
            Assert.Single(cut.FindAll("div.modal"));
        }

        [Fact]
        public void Modal_and_offcanvas_are_native_when_the_app_turns_it_on()
        {
            Configure(o => o.UseNativeDialog = true);

            Assert.Single(ShowModal().FindAll("dialog.modal"));
            Assert.Single(RenderOffcanvas(new OffcanvasOptions()).FindAll("dialog.offcanvas"));
        }

        [Fact]
        public void One_modal_can_opt_in()
        {
            var cut = ShowModal(new ModalOptions { UseNativeDialog = true });

            Assert.Single(cut.FindAll("dialog.modal"));
            Assert.Empty(cut.FindAll(".modal-backdrop"));
        }

        [Fact]
        public void One_modal_can_opt_out()
        {
            Configure(o => o.UseNativeDialog = true);

            var cut = ShowModal(new ModalOptions { UseNativeDialog = false });

            Assert.Empty(cut.FindAll("dialog"));
        }

        [Fact]
        public void Overlay_above_a_native_dialog_is_always_native()
        {
            var cut = ShowModal(new ModalOptions { UseNativeDialog = true });

            AddModal(cut, new ModalOptions { UseNativeDialog = false });
            var panel = RenderOffcanvas(new OffcanvasOptions { UseNativeDialog = false });

            Assert.Equal(2, cut.FindAll("dialog.modal").Count);
            Assert.Single(panel.FindAll("dialog.offcanvas"));
        }

        [Fact]
        public void Overlays_are_not_native_again_after_the_native_dialog_closes()
        {
            var cut = ShowModal(new ModalOptions { UseNativeDialog = true });
            cut.InvokeAsync(() => ModalService.Close());

            AddModal(cut);

            Assert.Empty(cut.FindAll("dialog"));
        }

        [Fact]
        public void Declarative_offcanvas_can_opt_in()
        {
            var cut = Render<Offcanvas>(p => p.Add(o => o.Open, true).Add(o => o.UseNativeDialog, true));

            Assert.Single(cut.FindAll("dialog.offcanvas"));
        }

        [Fact]
        public void Modal_is_labelled_by_its_title()
        {
            var cut = ShowModal(new ModalOptions { UseNativeDialog = true });

            Assert.Equal(cut.Find(".modal-title").Id, cut.Find("dialog").GetAttribute("aria-labelledby"));
        }

        [Fact]
        public void Confirm_dialog_is_labelled_by_its_main_text()
        {
            Configure(o => o.UseNativeDialog = true);
            var cut = Render<ModalContainer>();

            cut.InvokeAsync(() => ModalService.ShowDialogAsync(new TabBlazor.Components.Modals.DialogOptions { MainText = "Delete?" }));

            Assert.Equal("Delete?", cut.Find("dialog").GetAttribute("aria-label"));
            Assert.Null(cut.Find("dialog").GetAttribute("aria-labelledby"));
        }

        [Fact]
        public void Modal_closes_on_cancel_when_close_on_esc()
        {
            var cut = ShowModal(new ModalOptions { UseNativeDialog = true, CloseOnEsc = true });
            Assert.Equal("closerequest", cut.Find("dialog").GetAttribute("closedby"));

            cut.Find("dialog").TriggerEvent("oncancel", EventArgs.Empty);

            Assert.Empty(ModalService.Modals);
        }

        [Fact]
        public void Modal_ignores_cancel_when_close_on_esc_disabled()
        {
            var cut = ShowModal(new ModalOptions { UseNativeDialog = true });
            Assert.Equal("none", cut.Find("dialog").GetAttribute("closedby"));

            cut.Find("dialog").TriggerEvent("oncancel", EventArgs.Empty);

            Assert.Single(ModalService.Modals);
        }

        [Fact]
        public void Modal_opens_again_when_only_the_browser_closed_it()
        {
            var cut = ShowModal(new ModalOptions { UseNativeDialog = true });

            cut.Find("dialog").TriggerEvent("onclose", EventArgs.Empty);

            Assert.Equal(2, JSInterop.Invocations["tabBlazor.showDialog"].Count);
        }

        [Fact]
        public void Modal_closed_by_the_browser_opens_again_only_when_it_is_the_top_one()
        {
            var cut = ShowModal(new ModalOptions { UseNativeDialog = true });
            AddModal(cut);
            var shown = JSInterop.Invocations["tabBlazor.showDialog"];

            cut.FindAll("dialog")[0].TriggerEvent("onclose", EventArgs.Empty);
            Assert.Equal(2, shown.Count);

            cut.InvokeAsync(() => ModalService.Close());
            cut.WaitForAssertion(() => Assert.Equal(3, shown.Count));
        }

        [Fact]
        public void Modal_closes_on_click_outside()
        {
            var cut = ShowModal(new ModalOptions { UseNativeDialog = true, CloseOnClickOutside = true });

            cut.Find("dialog").Click();

            Assert.Empty(ModalService.Modals);
        }

        [Fact]
        public void Modal_is_closed_in_the_browser_before_it_is_removed()
        {
            var cut = ShowModal(new ModalOptions { UseNativeDialog = true });
            var focusKey = JSInterop.VerifyInvoke("tabBlazor.showDialog").Arguments[1];

            cut.InvokeAsync(() => ModalService.Close());

            Assert.Equal(focusKey, JSInterop.VerifyInvoke("tabBlazor.closeDialog").Arguments[1]);
        }

        [Theory]
        [InlineData("dialog")]
        [InlineData(".btn-close")]
        [InlineData(".modal-body")]
        public void Keys_in_a_modal_do_not_reach_the_component_around_it(string selector)
        {
            var keysOutside = 0;
            var cut = Render(builder =>
            {
                builder.OpenElement(0, "div");
                builder.AddAttribute(1, "onkeydown", EventCallback.Factory.Create<KeyboardEventArgs>(this, () => keysOutside++));
                builder.OpenElement(2, "input");
                builder.CloseElement();
                builder.OpenComponent<ModalView>(3);
                builder.AddComponentParameter(4, nameof(ModalView.Options), new ModalOptions { UseNativeDialog = true });
                builder.CloseComponent();
                builder.CloseElement();
            });

            cut.Find("input").KeyDown("a");
            Assert.Equal(1, keysOutside);

            Assert.ThrowsAny<MissingEventHandlerException>(() => cut.Find(selector).KeyDown("Enter"));
            Assert.Equal(1, keysOutside);
        }

        [Fact]
        public void Offcanvas_opens_as_modal_only_with_a_backdrop()
        {
            RenderOffcanvas(new OffcanvasOptions { UseNativeDialog = true, Backdrop = true });
            RenderOffcanvas(new OffcanvasOptions { UseNativeDialog = true, Backdrop = false });

            var modal = JSInterop.Invocations["tabBlazor.showDialog"].Select(i => i.Arguments[2]);
            Assert.Equal([true, false], modal);
        }

        [Fact]
        public void Offcanvas_on_closing_can_keep_the_panel_open()
        {
            var closed = false;
            var cancel = true;
            var cut = RenderOffcanvas(new OffcanvasOptions
            {
                UseNativeDialog = true,
                CloseOnEsc = true,
                OnClosing = args =>
                {
                    args.Cancel = cancel;
                    return Task.CompletedTask;
                }
            }, () => closed = true);

            cut.Find("dialog").TriggerEvent("oncancel", EventArgs.Empty);
            Assert.False(closed);

            cancel = false;
            cut.Find("dialog").TriggerEvent("oncancel", EventArgs.Empty);
            Assert.True(closed);
        }

        [Theory]
        [InlineData(true, false)]
        [InlineData(false, true)]
        public void Offcanvas_uses_keydown_for_escape_only_when_not_modal(bool openedAsModal, bool expectClosed)
        {
            JSInterop.Setup<bool>("tabBlazor.showDialog", _ => true).SetResult(openedAsModal);
            var closed = false;
            var cut = RenderOffcanvas(new OffcanvasOptions { UseNativeDialog = true, CloseOnEsc = true }, () => closed = true);

            cut.Find("dialog").KeyDown(new KeyboardEventArgs { Key = "Escape" });

            Assert.Equal(expectClosed, closed);
        }

        [Fact]
        public void Toasts_render_inside_the_top_native_dialog_only()
        {
            var toasts = Render<ToastContainer>();
            var cut = ShowModal(new ModalOptions { UseNativeDialog = true });
            AddModal(cut);

            cut.InvokeAsync(() => Services.GetRequiredService<ToastService>()
                .AddToastAsync(new ToastModel("Saved", "", "Done", new ToastOptions { Delay = 0 })));

            Assert.Empty(toasts.FindAll(".toast"));
            Assert.Single(cut.FindAll(".toast"));
            Assert.NotNull(cut.FindAll("dialog").Last().QuerySelector(".toast"));

            cut.InvokeAsync(() => ModalService.Close());
            Assert.NotNull(cut.Find("dialog").QuerySelector(".toast"));

            cut.InvokeAsync(() => ModalService.Close());
            toasts.WaitForAssertion(() => Assert.Single(toasts.FindAll(".toast")));
        }

        [Fact]
        public void Toast_continues_its_countdown_when_a_modal_opens()
        {
            var toasts = Render<ToastContainer>();
            var toast = new ToastModel("Saved", "", "Done", new ToastOptions { Delay = 600 });
            toasts.InvokeAsync(() => Services.GetRequiredService<ToastService>().AddToastAsync(toast));
            toast.PercentComplete = 60;

            var cut = ShowModal(new ModalOptions { UseNativeDialog = true });

            Assert.Contains("width: 40%", cut.Find("dialog .progress-bar").GetAttribute("style"));
        }

        [Fact]
        public void Toast_added_again_starts_a_new_countdown()
        {
            var toast = new ToastModel("Saved", "", "Done") { PercentComplete = 100 };

            Services.GetRequiredService<ToastService>().AddToastAsync(toast);

            Assert.Equal(0, toast.PercentComplete);
        }

        [Fact]
        public void Modal_uses_the_app_defaults_for_unset_options()
        {
            Configure(o =>
            {
                o.Modal.ShowHeader = false;
                o.Modal.Backdrop = false;
                o.Modal.BlurBackground = false;
                o.Modal.Scrollable = false;
                o.Modal.CloseOnClickOutside = true;
            });

            var cut = ShowModal();

            Assert.Empty(cut.FindAll(".modal-header"));
            Assert.Empty(cut.FindAll(".modal-backdrop"));
            Assert.DoesNotContain("modal-blur", cut.Find(".modal").ClassList);
            Assert.Empty(cut.FindAll(".modal-dialog-scrollable"));

            cut.Find(".modal").Click();
            Assert.Empty(ModalService.Modals);
        }

        [Fact]
        public void Modal_options_override_the_app_defaults()
        {
            Configure(o =>
            {
                o.Modal.CloseOnClickOutside = true;
                o.Modal.ShowCloseButton = false;
            });

            var cut = ShowModal(new ModalOptions { CloseOnClickOutside = false, ShowCloseButton = true });
            cut.Find(".modal").Click();

            Assert.Single(ModalService.Modals);
            Assert.Single(cut.FindAll(".btn-close"));
        }

        [Fact]
        public void Offcanvas_uses_the_app_defaults_for_unset_options()
        {
            Configure(o =>
            {
                o.Offcanvas.Backdrop = false;
                o.Offcanvas.Narrow = true;
                o.Offcanvas.Floating = true;
            });

            var cut = RenderOffcanvas(new OffcanvasOptions { Floating = false });

            Assert.Empty(cut.FindAll(".offcanvas-backdrop"));
            Assert.Contains("offcanvas-narrow", cut.Find(".offcanvas").ClassList);
            Assert.DoesNotContain("offcanvas-floating", cut.Find(".offcanvas").ClassList);
        }

        [Fact]
        public void Declarative_offcanvas_keeps_its_own_values()
        {
            Configure(o =>
            {
                o.Offcanvas.Backdrop = false;
                o.Offcanvas.Narrow = true;
            });

            var cut = Render<Offcanvas>(p => p.Add(o => o.Open, true));

            Assert.Single(cut.FindAll(".offcanvas-backdrop"));
            Assert.DoesNotContain("offcanvas-narrow", cut.Find(".offcanvas").ClassList);
        }

        [Fact]
        public void Layer_service_knows_if_a_native_dialog_is_open()
        {
            var native = new object();
            OverlayLayers.Register(new object());
            Assert.False(OverlayLayers.HasNative);

            OverlayLayers.Register(native, native: true);
            Assert.True(OverlayLayers.HasNative);

            OverlayLayers.Unregister(native);
            Assert.False(OverlayLayers.HasNative);
        }
    }
}
