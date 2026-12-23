using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Text.Json;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace TabBlazor.Services
{
    public class TablerService
    {
        private readonly IJSRuntime jsRuntime;

        public TablerService(IJSRuntime jSRuntime)
        {
            this.jsRuntime = jSRuntime;
        }

        public async Task SetTheme(bool darkTheme)
        {
            var theme = "";
            if (darkTheme)
            {
                theme = "dark";
            }

            await jsRuntime.InvokeVoidAsync("tabBlazor.setTheme", theme);
        }



        public async Task<string> OpenContentWindow(string contentType, byte[] content, string urlSuffix = null, string name = null, string features = null)
        {
            return await jsRuntime.InvokeAsync<string>("tabBlazor.openContentWindow", contentType, content, urlSuffix, name, features);
        }

        public async Task<string> CreateObjectURLAsync(string contentType, byte[] content)
        {
            return await jsRuntime.InvokeAsync<string>("tabBlazor.createObjectURL", contentType, content);
        }

        public async Task RevokeObjectURLAsync(string objectURL)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.revokeObjectURL", objectURL);
        }

        public async Task SaveAsBinary(string fileName, string contentType, byte[] content)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.saveAsBinary", fileName, contentType, content);
        }

        public async Task SaveAsFile(string fileName, string href)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.saveAsFile", fileName, href);
        }

        public async Task PreventDefaultKey(ElementReference element, string eventName, string[] keys)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.preventDefaultKey", element, eventName, keys);
        }

        public async Task FocusFirstInTableRow(ElementReference tableRow)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.focusFirstInTableRow", tableRow, "");
        }

        public async Task NavigateTable(ElementReference tableCell, string key)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.navigateTable", tableCell, key);
        }

        public async Task<bool> CenterActiveNavItem(ElementReference list)
        {
            return await jsRuntime.InvokeAsync<bool>("tabBlazor.centerActiveNavItem", list);
        }

        /// <param name="smooth">
        /// Animate the scroll. Pass false when the page is still settling, e.g. when jumping to a
        /// fragment on load - a smooth scroll is cancelled by content that grows while it animates.
        /// </param>
        public async Task ScrollToFragment(string fragmentId, bool smooth = true)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.scrollToFragment", fragmentId, smooth);
        }

        public async Task ScrollIntoView(string elementId, ScrollIntoViewOptions options)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.scrollIntoView", JsonSerializer.SerializeToElement(options, TabBlazorJsonContext.Default.ScrollIntoViewOptions));
        }

        public async Task ShowAlert(string message)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.showAlert", message);
        }

        public async Task CopyToClipboard(string text)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.copyToClipboard", text);
        }

        public async Task<string> ReadFromClipboard()
        {
            return await jsRuntime.InvokeAsync<string>("tabBlazor.readFromClipboard");
        }

        public async Task DisableDraggable(ElementReference container, ElementReference element)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.disableDraggable", container, element);
        }

        /// <summary>
        /// Opens a native <c>&lt;dialog&gt;</c> and remembers the focused element under <paramref name="focusKey"/>.
        /// With <paramref name="modal"/> false the page stays usable, except above another modal dialog.
        /// Returns whether it opened as a modal.
        /// </summary>
        public async Task<bool> ShowDialogAsync(ElementReference dialog, string focusKey, bool modal)
        {
            return await jsRuntime.InvokeAsync<bool>("tabBlazor.showDialog", dialog, focusKey, modal);
        }

        /// <summary>Closes a dialog opened with <see cref="ShowDialogAsync"/> and gives focus back.</summary>
        public async Task CloseDialogAsync(ElementReference dialog, string focusKey)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.closeDialog", dialog, focusKey);
        }

        /// <summary>Remembers the focused element under <paramref name="key"/>.</summary>
        public async Task SaveFocusAsync(string key)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.saveFocus", key);
        }

        /// <summary>Gives focus back to the element remembered under <paramref name="key"/>, if it is still on the page.</summary>
        public async Task RestoreFocusAsync(string key)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.restoreFocus", key);
        }

        public async Task SetElementProperty(ElementReference element, string property, object value)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.setPropByElement", element, property, value);
        }

        /// <summary>Pours a confetti shower over the page. Returns the burst id for <see cref="StopConfettiAsync"/>.</summary>
        public async Task<int> ConfettiAsync(ConfettiOptions options = null, DotNetObjectReference<Confetti> endCallback = null)
        {
            options ??= new ConfettiOptions();
            var jsOptions = JsonSerializer.SerializeToElement(
                new ConfettiJsOptions(options.Count, options.Duration, options.Speed, options.Colors),
                TabBlazorJsonContext.Default.ConfettiJsOptions);
            return await jsRuntime.InvokeAsync<int>("tabBlazor.confetti.burst", jsOptions, endCallback);
        }

        /// <summary>Stops a running confetti burst; pieces already in the air keep falling.</summary>
        public async Task StopConfettiAsync(int burstId)
        {
            await jsRuntime.InvokeVoidAsync("tabBlazor.confetti.stop", burstId);
        }

    }


}
