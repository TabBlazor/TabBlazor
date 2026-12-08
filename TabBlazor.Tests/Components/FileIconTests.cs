namespace TabBlazor.Tests.Components
{
    public class FileIconTests : TabBlazorTestContext
    {
        [Fact]
        public void Renders_file_type_without_leading_dot()
        {
            var cut = Render<FileIcon>(p => p.Add(f => f.Type, ".pdf"));

            var icon = cut.Find("span.file-icon");
            Assert.Equal("pdf", icon.GetAttribute("data-type"));
            Assert.Equal("img", icon.GetAttribute("role"));
            Assert.Equal("pdf", icon.GetAttribute("aria-label"));
        }

        [Fact]
        public void Hides_icon_from_screen_readers_when_type_empty()
        {
            var cut = Render<FileIcon>();

            var icon = cut.Find("span.file-icon");
            Assert.False(icon.HasAttribute("data-type"));
            Assert.Equal("true", icon.GetAttribute("aria-hidden"));
        }

        [Theory]
        [InlineData(FileIconSize.Small, "file-icon-sm")]
        [InlineData(FileIconSize.Large, "file-icon-lg")]
        public void Adds_size_class(FileIconSize size, string cssClass)
        {
            var cut = Render<FileIcon>(p => p.Add(f => f.Size, size));
            Assert.Contains(cssClass, cut.Find("span").ClassList);
        }

        [Fact]
        public void Adds_color_class_from_background_color()
        {
            var cut = Render<FileIcon>(p => p.Add(f => f.BackgroundColor, TablerColor.Purple));
            Assert.Contains("file-icon-purple", cut.Find("span").ClassList);
        }

        [Fact]
        public void Raises_on_click()
        {
            var clicked = false;
            var cut = Render<FileIcon>(p => p.Add(f => f.OnClick, () => clicked = true));

            cut.Find("span").Click();

            Assert.True(clicked);
        }

        [Fact]
        public void White_renders_as_light_file_icon()
        {
            var cut = Render<FileIcon>(p => p.Add(f => f.BackgroundColor, TablerColor.White));
            Assert.Contains("file-icon-light", cut.Find("span").ClassList);
        }
    }
}
