using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.Web;

namespace TabBlazor.Tests.Components
{
    public class AutocompleteTests : TabBlazorTestContext
    {
        [Fact]
        public void Handles_escape_only_while_suggestions_show()
        {
            var cut = Render<Autocomplete<string>>(p => p
                .Add(a => a.SearchMethod, _ => Task.FromResult(new List<string> { "Apple" }))
                .Add(a => a.ResultTemplate, item => builder => builder.AddContent(0, item))
                .Add(a => a.DisableValidation, true)
                .Add(a => a.MinimumLength, 1)
                .Add(a => a.Debounce, 1));
            Assert.False(cut.Find("input").HasAttribute("data-handles-escape"));

            cut.Find("input").Input("app");
            cut.WaitForAssertion(() => Assert.True(cut.Find("input").HasAttribute("data-handles-escape")));

            cut.Find("input").KeyUp(new KeyboardEventArgs { Key = "Escape" });
            cut.WaitForAssertion(() => Assert.False(cut.Find("input").HasAttribute("data-handles-escape")));
        }
    }
}
