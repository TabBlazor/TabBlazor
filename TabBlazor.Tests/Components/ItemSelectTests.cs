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
    }
}
