using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace TabBlazor
{
    /// <summary>
    /// A drop area for files, with a list of the selected files. Built on <see cref="InputFile"/>, so the app reads
    /// each <see cref="IBrowserFile"/> and uploads it. A new selection replaces the list, because the browser
    /// releases the earlier files.
    /// </summary>
    public partial class Dropzone : TablerBaseComponent
    {
        /// <summary>The selected files. Use <c>@bind-Files</c>; set it to an empty list to clear the list after an upload.</summary>
        [Parameter] public IReadOnlyList<IBrowserFile> Files { get; set; }

        /// <summary>Raised when the user selects, drops or removes files.</summary>
        [Parameter] public EventCallback<IReadOnlyList<IBrowserFile>> FilesChanged { get; set; }

        /// <summary>When true, the user can select more than one file. Defaults to false.</summary>
        [Parameter] public bool Multiple { get; set; }

        /// <summary>The file types the picker offers, for example <c>.pdf,image/*</c>.</summary>
        [Parameter] public string Accept { get; set; }

        /// <summary>When true, the drop area and the remove buttons are not available. Defaults to false.</summary>
        [Parameter] public bool Disabled { get; set; }

        /// <summary>The main text in the drop area. <see cref="TablerBaseComponent.ChildContent"/> replaces it and <see cref="Hint"/>.</summary>
        [Parameter] public string Title { get; set; } = "Drop files here or click to select";

        /// <summary>Smaller text below <see cref="Title"/>, for example the allowed file types and sizes.</summary>
        [Parameter] public string Hint { get; set; }

        /// <summary>The accessible label of the remove button, followed by the file name. Defaults to "Remove".</summary>
        [Parameter] public string RemoveLabel { get; set; } = "Remove";

        private IReadOnlyList<IBrowserFile> selectedFiles = [];
        private IReadOnlyList<IBrowserFile> lastFilesParameter;
        private bool dragOver;

        protected override void OnParametersSet()
        {
            if (!ReferenceEquals(Files, lastFilesParameter))
            {
                lastFilesParameter = Files;
                selectedFiles = Files ?? [];
            }
        }

        protected override string ClassNames => ClassBuilder
            .Add("dropzone")
            .AddIf("dropzone-dragover", dragOver)
            .ToString();

        private Task OnChange(InputFileChangeEventArgs args)
        {
            dragOver = false;
            return SetFiles(args.GetMultipleFiles(Math.Max(1, args.FileCount)));
        }

        private Task Remove(IBrowserFile file) => SetFiles(selectedFiles.Where(f => f != file).ToList());

        private Task SetFiles(IReadOnlyList<IBrowserFile> files)
        {
            selectedFiles = files;
            return FilesChanged.InvokeAsync(files);
        }
    }
}
