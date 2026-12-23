using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Rendering;

namespace TabBlazor.Tests.Components
{
    /// <summary>Datepicker, ItemSelect and Typeahead inside an EditForm.</summary>
    public class FormFieldStateTests : TabBlazorTestContext
    {
        private static readonly List<string> Options = ["one", "two"];

        private sealed class Model : IValidatableObject
        {
            [Required] public DateTime? Date { get; set; } = new DateTime(2026, 5, 10);
            [Required] public string Select { get; set; } = "one";
            [Required] public string Search { get; set; } = "one";
            public DateTime Earliest { get; set; } = new(2026, 1, 1);

            public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
            {
                if (Date < Earliest) yield return new ValidationResult("Too early", [nameof(Date)]);
            }
        }

        private sealed class Host : ComponentBase
        {
            public Model Model { get; } = new();
            public EditContext Context { get; private set; }

            protected override void OnInitialized()
            {
                Context = new EditContext(Model);
                Context.SetFieldCssClassProvider(new TabFieldCssClassProvider());
            }

            public bool IsModified(string field) => Context.IsModified(Context.Field(field));
            public IEnumerable<string> Messages(string field) => Context.GetValidationMessages(Context.Field(field));

            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                builder.OpenComponent<EditForm>(0);
                builder.AddAttribute(1, "EditContext", Context);
                builder.AddAttribute(2, "ChildContent", (RenderFragment<EditContext>)(_ => b =>
                {
                    b.OpenComponent<DataAnnotationsValidator>(0);
                    b.CloseComponent();

                    b.OpenComponent<Datepicker<DateTime?>>(10);
                    b.AddAttribute(11, "Inline", true);
                    b.AddAttribute(12, "SelectedDate", Model.Date);
                    b.AddAttribute(13, "SelectedDateChanged", EventCallback.Factory.Create<DateTime?>(this, v => Model.Date = v));
                    b.AddAttribute(14, "SelectedDateExpression", (System.Linq.Expressions.Expression<Func<DateTime?>>)(() => Model.Date));
                    b.CloseComponent();

                    b.OpenComponent<ItemSelect<string, string>>(20);
                    b.AddAttribute(21, "Items", Options);
                    b.AddAttribute(22, "SelectedValue", Model.Select);
                    b.AddAttribute(23, "SelectedValueChanged", EventCallback.Factory.Create<string>(this, v => Model.Select = v));
                    b.AddAttribute(24, "SelectedValueExpression", (System.Linq.Expressions.Expression<Func<string>>)(() => Model.Select));
                    b.CloseComponent();

                    b.OpenComponent<Typeahead<string, string>>(30);
                    b.AddAttribute(31, "SearchMethod", (Func<string, Task<IEnumerable<string>>>)(_ => Task.FromResult<IEnumerable<string>>(Options)));
                    b.AddAttribute(32, "SelectedValue", Model.Search);
                    b.AddAttribute(33, "SelectedValueChanged", EventCallback.Factory.Create<string>(this, v => Model.Search = v));
                    b.AddAttribute(34, "SelectedValueExpression", (System.Linq.Expressions.Expression<Func<string>>)(() => Model.Search));
                    b.AddAttribute(35, "SelectedTextExpression", (Func<string, string>)(v => v));
                    b.AddAttribute(36, "ListTemplate", (RenderFragment<string>)(item => c => c.AddContent(0, item)));
                    b.AddAttribute(37, "MinimumLength", 0);
                    b.AddAttribute(38, "Debounce", 1);
                    b.AddAttribute(39, "ShowOptionOnFocus", true);
                    b.CloseComponent();
                }));
                builder.CloseComponent();
            }
        }

        [Fact]
        public void A_new_form_is_not_modified()
        {
            var cut = Render<Host>();
            cut.Render();

            Assert.False(cut.Instance.Context.IsModified());
        }

        [Fact]
        public void A_picked_date_marks_only_that_field_as_modified_and_valid()
        {
            var cut = Render<Host>();

            cut.FindAll(".datepicker-day").First(d => d.TextContent == "15" && !d.ClassList.Contains("datepicker-not-month")).Click();

            Assert.Equal(new DateTime(2026, 5, 15), cut.Instance.Model.Date);
            Assert.True(cut.Instance.IsModified(nameof(Model.Date)));
            Assert.Contains("is-valid", cut.FindComponent<Datepicker<DateTime?>>().Markup);
        }

        [Fact]
        public void A_selected_item_marks_the_field_as_modified_and_valid()
        {
            var cut = Render<Host>();

            cut.Find(".form-select").Click();
            cut.FindComponent<ItemSelect<string, string>>().FindAll("a.dropdown-item")[1].Click();

            Assert.Equal("two", cut.Instance.Model.Select);
            Assert.True(cut.Instance.IsModified(nameof(Model.Select)));
            Assert.Contains("is-valid", cut.Find(".form-select").ClassList);
        }

        [Fact]
        public void A_typeahead_choice_marks_the_field_as_modified()
        {
            var cut = Render<Host>();
            cut.Instance.Model.Search = null;
            cut.Render();
            var typeahead = cut.FindComponent<Typeahead<string, string>>();

            typeahead.Find("input").Focus();
            typeahead.WaitForAssertion(() => Assert.Equal(2, typeahead.FindAll("a.dropdown-item").Count));
            typeahead.FindAll("a.dropdown-item")[1].Click();

            Assert.Equal("two", cut.Instance.Model.Search);
            Assert.True(cut.Instance.IsModified(nameof(Model.Search)));
        }

        [Fact]
        public void Values_that_code_removes_show_the_required_errors()
        {
            var cut = Render<Host>();

            cut.Instance.Model.Date = null;
            cut.Instance.Model.Select = null;
            cut.Instance.Model.Search = null;
            cut.Render();
            cut.Render();

            Assert.All([nameof(Model.Date), nameof(Model.Select), nameof(Model.Search)], f => Assert.NotEmpty(cut.Instance.Messages(f)));
            Assert.Contains("is-invalid", cut.FindComponent<Datepicker<DateTime?>>().Markup);
            Assert.Contains("is-invalid", cut.Find(".form-select").ClassList);
            Assert.Contains("is-invalid", cut.FindComponent<Typeahead<string, string>>().Find("input").ClassList);
        }

        [Fact]
        public void A_rule_across_two_fields_updates_when_the_other_field_changes()
        {
            var cut = Render<Host>();
            Assert.Empty(cut.Instance.Messages(nameof(Model.Date)));

            cut.Instance.Model.Earliest = new DateTime(2026, 6, 1);
            cut.Render();
            Assert.Equal(["Too early"], cut.Instance.Messages(nameof(Model.Date)));

            cut.Instance.Model.Earliest = new DateTime(2026, 1, 1);
            cut.Render();
            Assert.Empty(cut.Instance.Messages(nameof(Model.Date)));
        }
    }
}
