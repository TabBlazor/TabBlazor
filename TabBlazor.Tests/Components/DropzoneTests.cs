using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Components.Forms;

namespace TabBlazor.Tests.Components
{
    public class DropzoneTests : TabBlazorTestContext
    {
        [Fact]
        public void Renders_title_hint_and_file_input()
        {
            var cut = Render<Dropzone>(p => p
                .Add(d => d.Title, "Drop it")
                .Add(d => d.Hint, "PDF only")
                .Add(d => d.Accept, ".pdf")
                .Add(d => d.Multiple, true));

            Assert.Contains("dropzone", cut.Find("div").ClassList);
            Assert.Equal("Drop it", cut.Find("label.dropzone-area .dropzone-title").TextContent);
            Assert.Equal("PDF only", cut.Find(".dropzone-hint").TextContent);
            var input = cut.Find("input.dropzone-input");
            Assert.Equal(".pdf", input.GetAttribute("accept"));
            Assert.True(input.HasAttribute("multiple"));
            Assert.Empty(cut.FindAll(".dropzone-list"));
        }

        [Fact]
        public void Child_content_replaces_title_and_hint()
        {
            var cut = Render<Dropzone>(p => p
                .Add(d => d.Hint, "Hint")
                .AddChildContent("<strong>Custom</strong>"));

            Assert.Equal("Custom", cut.Find(".dropzone-area strong").TextContent);
            Assert.Empty(cut.FindAll(".dropzone-title"));
            Assert.Empty(cut.FindAll(".dropzone-hint"));
        }

        [Fact]
        public void Selecting_files_lists_them_and_raises_files_changed()
        {
            IReadOnlyList<IBrowserFile> changed = null;
            var cut = Render<Dropzone>(p => p
                .Add(d => d.Multiple, true)
                .Add(d => d.FilesChanged, files => changed = files));

            cut.FindComponent<InputFile>().UploadFiles(
                InputFileContent.CreateFromBinary(new byte[2048], "report.pdf"),
                InputFileContent.CreateFromText("x", "notes.txt"));

            Assert.Equal(new[] { "report.pdf", "notes.txt" }, changed.Select(f => f.Name));
            var items = cut.FindAll(".dropzone-item");
            Assert.Equal(2, items.Count);
            Assert.Equal("report.pdf", items[0].QuerySelector(".dropzone-item-name")!.TextContent);
            Assert.Equal("pdf", items[0].QuerySelector(".file-icon")!.GetAttribute("data-type"));
            Assert.Equal("2 KB", items[0].QuerySelector(".dropzone-item-meta")!.TextContent);
        }

        [Fact]
        public void Remove_button_removes_file_and_raises_files_changed()
        {
            IReadOnlyList<IBrowserFile> changed = null;
            var cut = Render<Dropzone>(p => p
                .Add(d => d.Multiple, true)
                .Add(d => d.FilesChanged, files => changed = files));
            cut.FindComponent<InputFile>().UploadFiles(
                InputFileContent.CreateFromText("a", "a.txt"),
                InputFileContent.CreateFromText("b", "b.txt"));

            var remove = cut.Find("button[aria-label='Remove a.txt']");
            remove.Click();

            Assert.Equal(new[] { "b.txt" }, changed.Select(f => f.Name));
            Assert.Single(cut.FindAll(".dropzone-item"));
        }

        [Fact]
        public void Bound_empty_list_clears_file_list()
        {
            var cut = Render<Dropzone>(p => p.Add(d => d.FilesChanged, _ => { }));
            cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("a", "a.txt"));
            Assert.Single(cut.FindAll(".dropzone-item"));

            cut.Render(p => p.Add(d => d.Files, new List<IBrowserFile>()));

            Assert.Empty(cut.FindAll(".dropzone-item"));
        }

        [Fact]
        public void Parent_rerender_without_files_parameter_keeps_file_list()
        {
            var cut = Render<Dropzone>(p => p.Add(d => d.FilesChanged, _ => { }));
            cut.FindComponent<InputFile>().UploadFiles(InputFileContent.CreateFromText("a", "a.txt"));

            cut.Render(p => p.Add(d => d.FilesChanged, _ => { }));

            Assert.Single(cut.FindAll(".dropzone-item"));
        }

        [Fact]
        public void Drag_over_adds_dragover_class_until_drop()
        {
            var cut = Render<Dropzone>();

            cut.Find("label").DragEnter();
            Assert.Contains("dropzone-dragover", cut.Find("div.dropzone").ClassList);

            cut.Find("label").Drop();
            Assert.DoesNotContain("dropzone-dragover", cut.Find("div.dropzone").ClassList);
        }

        [Fact]
        public void Disabled_disables_input_and_hides_remove_buttons()
        {
            var cut = Render<Dropzone>(p => p
                .Add(d => d.Disabled, true)
                .Add(d => d.Files, new List<IBrowserFile>()));

            Assert.True(cut.Find("input.dropzone-input").HasAttribute("disabled"));
            Assert.Empty(cut.FindAll("button.btn-close"));
        }
    }
}
