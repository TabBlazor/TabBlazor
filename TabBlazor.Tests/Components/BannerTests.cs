namespace TabBlazor.Tests.Components
{
    public class BannerTests : TabBlazorTestContext
    {
        [Fact]
        public void Renders_banner_with_content()
        {
            var cut = Render<Banner>(p => p.AddChildContent("Planned maintenance"));

            var banner = cut.Find("div.banner");
            Assert.Contains("Planned maintenance", banner.TextContent);
            Assert.Empty(cut.FindAll("button.btn-close"));
        }

        [Fact]
        public void Adds_color_lite_and_start_classes()
        {
            var cut = Render<Banner>(p => p
                .Add(b => b.BackgroundColor, TablerColor.Warning)
                .Add(b => b.Lite, true)
                .Add(b => b.AlignStart, true));

            var classes = cut.Find("div").ClassList;
            Assert.Contains("banner-warning", classes);
            Assert.Contains("banner-lt", classes);
            Assert.Contains("banner-start", classes);
        }

        [Fact]
        public void Clicking_close_hides_banner_and_raises_on_dismissed()
        {
            var dismissed = false;
            var cut = Render<Banner>(p => p
                .Add(b => b.Dismissible, true)
                .Add(b => b.OnDismissed, () => dismissed = true)
                .AddChildContent("Body"));

            var close = cut.Find("button.btn-close");
            Assert.Equal("Close", close.GetAttribute("aria-label"));
            close.Click();

            Assert.Empty(cut.FindAll("div.banner"));
            Assert.True(dismissed);
        }

        [Fact]
        public void Raises_on_click()
        {
            var clicked = false;
            var cut = Render<Banner>(p => p.Add(b => b.OnClick, () => clicked = true));

            cut.Find("div.banner").Click();

            Assert.True(clicked);
        }

        [Fact]
        public void White_renders_as_light_banner()
        {
            var cut = Render<Banner>(p => p.Add(b => b.BackgroundColor, TablerColor.White));
            Assert.Contains("banner-light", cut.Find("div").ClassList);
        }
    }
}
