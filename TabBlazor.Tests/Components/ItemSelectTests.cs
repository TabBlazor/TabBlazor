using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Components.Web;

namespace TabBlazor.Tests.Components
{
    public class ItemSelectTests : TabBlazorTestContext
    {
        private static readonly List<string> Fruits = ["Apple", "Pear"];

        [Fact]
        public void Handles_escape_only_while_the_list_is_open()
        {
            var cut = Render<ItemSelect<string, string>>(p => p
                .Add(s => s.Items, Fruits)
                .Add(s => s.SearchMethod, text => Fruits.Where(f => f.Contains(text))));
            Assert.Empty(cut.FindAll("[data-handles-escape]"));

            cut.Find(".form-select").Click();
            Assert.NotNull(cut.Find("[data-handles-escape] input.form-control"));

            cut.Find("[data-handles-escape]").KeyDown(new KeyboardEventArgs { Key = "Escape" });
            Assert.Empty(cut.FindAll("[data-handles-escape]"));
        }

        private static readonly List<string> Letters = ["a", "ab", "b"];

        private IRenderedComponent<ItemSelect<string, string>> RenderOpened(System.Action<string> changed = null)
        {
            var cut = Render<ItemSelect<string, string>>(p => p
                .Add(s => s.Items, Letters)
                .Add(s => s.SelectedValueChanged, changed ?? (_ => { }))
                .Add(s => s.SearchMethod, text => Letters.Where(l => l.Contains(text))));
            cut.Find(".form-select").Click();
            return cut;
        }

        private static void Press(IRenderedComponent<ItemSelect<string, string>> cut, string key) =>
            cut.Find("[data-handles-escape]").KeyDown(new KeyboardEventArgs { Key = key });

        [Fact]
        public void Arrow_keys_move_the_highlight_and_enter_selects()
        {
            string selected = null;
            var cut = RenderOpened(v => selected = v);

            Press(cut, "ArrowDown");
            Press(cut, "ArrowDown");
            Assert.Equal("ab", cut.Find("a.highlight").TextContent.Trim());
            Press(cut, "ArrowUp");
            Assert.Equal("a", cut.Find("a.highlight").TextContent.Trim());

            Press(cut, "Enter");
            Assert.Equal("a", selected);
            Assert.Empty(cut.FindAll("a.dropdown-item"));
        }

        [Fact]
        public void Search_filters_the_items_and_a_click_selects()
        {
            string selected = null;
            var cut = RenderOpened(v => selected = v);

            cut.Find("input.form-control").Input("b");
            Assert.Equal(["ab", "b"], cut.FindAll("a.dropdown-item").Select(i => i.TextContent.Trim()));

            cut.FindAll("a.dropdown-item")[1].Click();
            Assert.Equal("b", selected);
        }

        [Fact]
        public void Multi_select_shows_the_active_items()
        {
            var cut = Render<ItemSelect<string, string>>(p => p.Add(s => s.Items, Letters).Add(s => s.MultiSelect, true));
            cut.Find(".form-select").Click();

            cut.FindAll("a.dropdown-item")[0].Click();
            cut.FindAll("a.dropdown-item")[2].Click();
            Assert.Equal(["a", "b"], cut.FindAll("a.active").Select(i => i.TextContent.Trim()));

            cut.FindAll("a.dropdown-item")[0].Click();
            Assert.Equal(["b"], cut.FindAll("a.active").Select(i => i.TextContent.Trim()));
        }

        [Fact]
        public void Each_item_renders_once_for_one_arrow_key()
        {
            var cut = RenderOpened();
            Press(cut, "ArrowDown");
            var items = cut.FindComponents<DropdownItem>().Select(i => i.FindComponent<HtmlElement>()).ToList();
            var before = items.Sum(i => i.RenderCount);

            Press(cut, "ArrowDown");

            Assert.Equal(before + Letters.Count, items.Sum(i => i.RenderCount));
        }
    }
}
