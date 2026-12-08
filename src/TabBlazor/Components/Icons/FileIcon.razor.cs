using Microsoft.AspNetCore.Components;

namespace TabBlazor
{
    /// <summary>
    /// A document icon with the file format as a label, for example "pdf". Common formats get their own color;
    /// <see cref="TablerBaseComponent.BackgroundColor"/> overrides it. <see cref="TablerColor.White"/> renders as light.
    /// </summary>
    public partial class FileIcon : TablerBaseComponent
    {
        /// <summary>The file format shown on the icon, for example <c>pdf</c> or <c>.xlsx</c>. A leading dot is removed.</summary>
        [Parameter] public string Type { get; set; }

        /// <summary>The icon size. Defaults to <see cref="FileIconSize.Default"/>.</summary>
        [Parameter] public FileIconSize Size { get; set; } = FileIconSize.Default;

        private string DataType => string.IsNullOrWhiteSpace(Type) ? null : Type.Trim().TrimStart('.');

        protected override string ClassNames => ClassBuilder
            .Add("file-icon")
            .AddIf("file-icon-sm", Size == FileIconSize.Small)
            .AddIf("file-icon-lg", Size == FileIconSize.Large)
            .Add((BackgroundColor == TablerColor.White ? TablerColor.Light : BackgroundColor).GetColorClass("file-icon"))
            .AddIf("cursor-pointer", OnClick.HasDelegate)
            .ToString();
    }

    /// <summary>The size of a <see cref="FileIcon"/>.</summary>
    public enum FileIconSize
    {
        /// <summary>Standard size.</summary>
        Default,
        /// <summary>Small.</summary>
        Small,
        /// <summary>Large.</summary>
        Large
    }
}
