using System;
using System.Linq;
using Microsoft.AspNetCore.Components;

namespace TabBlazor.Tests.Components
{
    public class DropdownTests : TabBlazorTestContext
    {
        private static RenderFragment Menu(bool closeOnClick = true) => builder =>
        {
            builder.OpenComponent<DropdownMenu>(0);
            builder.AddAttribute(1, nameof(DropdownMenu.ChildContent), (RenderFragment)(b =>
            {
                b.OpenComponent<DropdownItem>(0);
                b.AddAttribute(1, nameof(DropdownItem.ChildContent),
                    (RenderFragment)(c => c.AddContent(0, "Item")));
                b.CloseComponent();
            }));
            builder.CloseComponent();
        };

        private IRenderedComponent<Dropdown> RenderDropdown(bool closeOnClick = true)
        {
            return Render<Dropdown>(p => p
                .Add(d => d.CloseOnClick, closeOnClick)
                .AddChildContent("Trigger")
                .Add(d => d.DropdownTemplate, Menu()));
        }

        [Fact]
        public void Renders_dropdown_class()
        {
            var cut = RenderDropdown();
            Assert.Contains("dropdown", cut.Find("div.dropdown").ClassList);
        }

        [Fact]
        public void Menu_hidden_until_trigger_clicked()
        {
            var cut = RenderDropdown();
            Assert.Empty(cut.FindAll("a.dropdown-item"));
        }

        [Fact]
        public void Trigger_click_opens_menu()
        {
            var cut = RenderDropdown();

            cut.Find("div.dropdown").Click();

            Assert.True(cut.Instance.IsExpanded);
            Assert.Single(cut.FindAll("a.dropdown-item"));
        }

        [Fact]
        public void Item_click_closes_menu_when_close_on_click()
        {
            var cut = RenderDropdown(closeOnClick: true);
            cut.Find("div.dropdown").Click();

            cut.Find("a.dropdown-item").Click();

            Assert.False(cut.Instance.IsExpanded);
            Assert.Empty(cut.FindAll("a.dropdown-item"));
        }

        [Fact]
        public void Item_click_keeps_menu_open_when_not_close_on_click()
        {
            var cut = Render<Dropdown>(p => p
                .Add(d => d.CloseOnClick, false)
                .AddChildContent("Trigger")
                .Add(d => d.DropdownTemplate, Menu()));
            cut.Find("div.dropdown").Click();

            cut.Find("a.dropdown-item").Click();

            Assert.True(cut.Instance.IsExpanded);
            Assert.Single(cut.FindAll("a.dropdown-item"));
        }

        [Fact]
        public void Fixed_positioning_without_popper_uses_built_in_positioner()
        {
            var module = JSInterop.SetupModule("./_content/TabBlazor/js/popper-interop.js");
            var cut = Render<Dropdown>(p => p
                .Add(d => d.Positioning, Positioning.Fixed)
                .Add(d => d.Placement, Placement.BottomEnd)
                .AddChildContent("Trigger")
                .Add(d => d.DropdownTemplate, Menu()));

            cut.Find("div.dropdown").Click();

            Assert.Single(cut.FindAll("div.popper-host a.dropdown-item"));
            cut.WaitForAssertion(() => Assert.Contains(module.Invocations, i => i.Identifier == "createAnchored"));
            var options = (System.Text.Json.JsonElement)module.Invocations.First(i => i.Identifier == "createAnchored").Arguments[2]!;
            Assert.Equal("bottom-end", options.GetProperty("placement").GetString());
        }

        [Fact]
        public void Absolute_positioning_without_popper_throws()
        {
            Assert.Throws<InvalidOperationException>(() => Render<Dropdown>(p => p
                .Add(d => d.Positioning, Positioning.Absolute)
                .AddChildContent("Trigger")));
        }

        private static RenderFragment SubMenus(params string[] titles) => builder =>
        {
            builder.OpenComponent<DropdownMenu>(0);
            builder.AddAttribute(1, nameof(DropdownMenu.ChildContent), (RenderFragment)(b =>
            {
                foreach (var title in titles)
                {
                    b.OpenComponent<DropdownItem>(0);
                    b.SetKey(title);
                    b.AddAttribute(1, nameof(DropdownItem.ChildContent), (RenderFragment)(c => c.AddContent(0, title)));
                    b.AddAttribute(2, nameof(DropdownItem.SubMenu), (RenderFragment)(c => c.AddContent(0, $"inside {title}")));
                    b.CloseComponent();
                }
            }));
            builder.CloseComponent();
        };

        [Fact]
        public void Opening_a_submenu_closes_the_other_submenu()
        {
            var cut = Render<Dropdown>(p => p
                .AddChildContent("Trigger")
                .Add(d => d.DropdownTemplate, SubMenus("One", "Two")));
            cut.Find("div.dropdown").Click();

            cut.FindAll("a.dropdown-toggle")[0].Click();
            Assert.Equal("inside One", cut.Find(".dropdown-menu .dropdown-menu").TextContent.Trim());

            cut.FindAll("a.dropdown-toggle")[1].Click();
            Assert.Equal("inside Two", cut.Find(".dropdown-menu .dropdown-menu").TextContent.Trim());

            cut.FindAll("a.dropdown-toggle")[1].Click();
            Assert.Empty(cut.FindAll(".dropdown-menu .dropdown-menu"));
        }

        [Fact]
        public void Items_use_the_changed_submenu_direction()
        {
            var cut = Render<Dropdown>(p => p
                .AddChildContent("Trigger")
                .Add(d => d.DropdownTemplate, SubMenus("One")));
            cut.Find("div.dropdown").Click();
            Assert.Single(cut.FindAll(".dropdown-menu > .dropend"));

            cut.Render(p => p.Add(d => d.SubMenusDirection, DropdownDirection.Down));

            Assert.Single(cut.FindAll(".dropdown-menu > .dropdown"));
        }

        [Fact]
        public void Item_renders_once_when_the_dropdown_renders()
        {
            var cut = RenderDropdown();
            cut.Find("div.dropdown").Click();
            var item = cut.FindComponent<DropdownItem>().FindComponent<HtmlElement>();
            var before = item.RenderCount;

            cut.Render(p => p.AddChildContent("Trigger"));

            Assert.Equal(before + 1, item.RenderCount);
        }
    }
}
