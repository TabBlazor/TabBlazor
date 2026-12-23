namespace TabBlazor
{
    /// <summary>Options for one modal. A <c>null</c> setting uses the app default in <see cref="OverlayOptions"/>.</summary>
    public class ModalOptions
    {
        /// <summary>Renders this modal as a native <c>&lt;dialog&gt;</c>. See <see cref="OverlayOptions.UseNativeDialog"/>.</summary>
        public bool? UseNativeDialog { get; set; }
        public bool? ShowHeader { get; set; }
        public bool? ShowCloseButton { get; set; }
        public bool? Scrollable { get; set; }
        public bool? CloseOnClickOutside { get; set; }
        public bool? BlurBackground { get; set; }
        public bool? Backdrop { get; set; }
        public bool? CloseOnEsc { get; set; }
        public bool? Draggable { get; set; }
        public string ModalCssClass { get; set; }
        public string ModalBodyCssClass { get; set; }

        public ModalVerticalPosition VerticalPosition { get; set; }

        public ModalSize Size { get; set; } = ModalSize.Medium;
        public ModalFullscreen Fullscreen { get; set; } = ModalFullscreen.Never;

        public TablerColor? StatusColor { get; set; }
    }

    public enum ModalVerticalPosition
    {
        Default = 0,
        Centered = 1
    }
}
