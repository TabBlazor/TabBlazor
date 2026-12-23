namespace TabBlazor;

/// <summary>App-wide defaults for modals and offcanvas panels. A value on one modal or panel takes precedence.</summary>
public class OverlayOptions
{
    /// <summary>
    /// Renders modals and offcanvas panels as the browser's own <c>&lt;dialog&gt;</c>: the page behind is inert,
    /// Tab stays inside, Esc works from every field and focus returns to the opener. Defaults to <c>false</c>.
    /// An overlay that opens above a native one is always native, because nothing else can cover it.
    /// </summary>
    public bool UseNativeDialog { get; set; }

    /// <summary>Defaults for every modal.</summary>
    public ModalDefaults Modal { get; set; } = new();

    /// <summary>Defaults for every panel opened through <c>IOffcanvasService</c>. The <c>Offcanvas</c> component has its own parameters.</summary>
    public OffcanvasDefaults Offcanvas { get; set; } = new();
}

/// <summary>App-wide values for the settings a <see cref="ModalOptions"/> leaves unset.</summary>
public class ModalDefaults
{
    public bool ShowHeader { get; set; } = true;
    public bool ShowCloseButton { get; set; } = true;
    public bool Scrollable { get; set; } = true;
    public bool CloseOnClickOutside { get; set; }
    public bool BlurBackground { get; set; } = true;
    public bool Backdrop { get; set; } = true;
    public bool CloseOnEsc { get; set; }
    public bool Draggable { get; set; }
}

/// <summary>App-wide values for the settings an <see cref="OffcanvasOptions"/> leaves unset.</summary>
public class OffcanvasDefaults
{
    public bool Backdrop { get; set; } = true;
    public bool CloseOnClickOutside { get; set; }
    public bool CloseOnEsc { get; set; }
    public bool Narrow { get; set; }
    public bool Floating { get; set; }
}
