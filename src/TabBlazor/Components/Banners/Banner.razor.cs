using Microsoft.AspNetCore.Components;

namespace TabBlazor
{
    /// <summary>
    /// A full-width message strip above the navbar, for announcements such as planned maintenance.
    /// Color comes from <see cref="TablerBaseComponent.BackgroundColor"/>; the default is dark. <see cref="TablerColor.White"/> renders as light.
    /// </summary>
    public partial class Banner : TablerBaseComponent
    {
        /// <summary>When true, renders a light tint of the color with body text. Defaults to false.</summary>
        [Parameter] public bool Lite { get; set; }

        /// <summary>When true, aligns the content to the start instead of the center. Defaults to false.</summary>
        [Parameter] public bool AlignStart { get; set; }

        /// <summary>When true, shows a close button that hides the banner. Defaults to false.</summary>
        [Parameter] public bool Dismissible { get; set; }

        /// <summary>The accessible label of the close button. Defaults to "Close".</summary>
        [Parameter] public string CloseLabel { get; set; } = "Close";

        /// <summary>
        /// Raised after the user closes the banner. Store the choice here to keep the banner closed on later visits.
        /// </summary>
        [Parameter] public EventCallback OnDismissed { get; set; }

        private bool dismissed;

        protected override string ClassNames => ClassBuilder
            .Add("banner")
            .Add((BackgroundColor == TablerColor.White ? TablerColor.Light : BackgroundColor).GetColorClass("banner"))
            .AddIf("banner-lt", Lite)
            .AddIf("banner-start", AlignStart)
            .ToString();

        private async Task Dismiss()
        {
            dismissed = true;
            await OnDismissed.InvokeAsync();
        }
    }
}
