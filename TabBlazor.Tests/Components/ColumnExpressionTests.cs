using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using TabBlazor.Components.QuickTables;

namespace TabBlazor.Tests.Components
{
    /// <summary>Razor creates new expression trees on every render, so the hosts here do the same.</summary>
    public class ColumnExpressionTests : TabBlazorTestContext
    {
        private sealed class Owner
        {
            public string City { get; set; }
        }

        private sealed class Row
        {
            public string Name { get; set; }
            public int Amount { get; set; }
            public Owner Owner { get; set; }
        }

        private abstract class Host : ComponentBase
        {
            public List<Row> Rows { get; } = [new Row { Name = "a", Amount = 5, Owner = new Owner { City = "Lund" } }, new Row { Name = "b", Amount = 7 }];
            public bool ShowAmount { get; set; }
            public string Suffix { get; set; } = "";
            public string Format { get; set; }
        }

        private sealed class TableHost : Host
        {
            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                builder.OpenComponent<Table<Row>>(0);
                builder.AddAttribute(1, "Items", Rows);
                builder.AddAttribute(2, "ChildContent", (RenderFragment)(b =>
                {
                    AddColumn(b, 0, ShowAmount ? r => r.Amount : r => r.Name);
                    AddColumn(b, 20, r => r.Owner.City);
                }));
                builder.CloseComponent();
            }

            private static void AddColumn(RenderTreeBuilder builder, int sequence, Expression<Func<Row, object>> property)
            {
                builder.OpenComponent<Column<Row>>(sequence);
                builder.AddAttribute(sequence + 1, "Title", "Title");
                builder.AddAttribute(sequence + 2, "Property", property);
                builder.CloseComponent();
            }
        }

        private sealed class QuickTableHost : Host
        {
            protected override void BuildRenderTree(RenderTreeBuilder builder)
            {
                builder.OpenComponent<QuickTable<Row>>(0);
                builder.AddAttribute(1, "Items", Rows.AsQueryable());
                builder.AddAttribute(2, "ChildContent", (RenderFragment)(b =>
                {
                    AddColumn<string>(b, 0, ShowAmount ? r => r.Amount.ToString() : r => r.Name, null);
                    AddColumn(b, 10, r => r.Name + Suffix, null);
                    AddColumn(b, 20, r => r.Amount, Format);
                }));
                builder.CloseComponent();
            }

            private static void AddColumn<TValue>(RenderTreeBuilder builder, int sequence, Expression<Func<Row, TValue>> property, string format)
            {
                builder.OpenComponent<PropertyColumn<Row, TValue>>(sequence);
                builder.AddAttribute(sequence + 1, "Property", property);
                builder.AddAttribute(sequence + 2, "Format", format);
                builder.CloseComponent();
            }
        }

        private static List<string> Cells(IRenderedComponent<IComponent> cut) =>
            cut.FindAll("tbody td").Select(c => c.TextContent.Trim().TrimEnd(';')).ToList();

        [Fact]
        public void Table_shows_an_empty_cell_when_the_path_has_a_null()
        {
            var cut = Render<TableHost>();

            Assert.Equal(["a", "Lund", "b", ""], Cells(cut));
        }

        [Fact]
        public void Table_shows_new_values_after_a_render()
        {
            var cut = Render<TableHost>();

            cut.Instance.Rows[0].Name = "aa";
            cut.Instance.Rows[1].Owner = new Owner { City = "Malmo" };
            cut.Render();

            Assert.Equal(["aa", "Lund", "b", "Malmo"], Cells(cut));
        }

        [Fact]
        public void Table_shows_another_property_when_the_expression_changes()
        {
            var cut = Render<TableHost>();

            cut.Instance.ShowAmount = true;
            cut.Render();

            Assert.Equal(["5", "Lund", "7", ""], Cells(cut));
        }

        [Fact]
        public void Table_keeps_the_column_expression_when_a_render_repeats_it()
        {
            var cut = Render<TableHost>();
            var before = cut.FindComponents<Column<Row>>().Select(c => c.Instance.PropertyNullSafe).ToList();

            cut.Render();

            Assert.All(cut.FindComponents<Column<Row>>().Zip(before), p => Assert.Same(p.Second, p.First.Instance.PropertyNullSafe));
        }

        [Fact]
        public void QuickTable_shows_changed_values_expressions_and_page_variables()
        {
            var cut = Render<QuickTableHost>();
            cut.WaitForAssertion(() => Assert.Equal(["a", "a", "5", "b", "b", "7"], Cells(cut)));

            cut.Instance.Rows[0].Name = "aa";
            cut.Instance.ShowAmount = true;
            cut.Instance.Suffix = "!";
            cut.Render();

            cut.WaitForAssertion(() => Assert.Equal(["5", "aa!", "5", "7", "b!", "7"], Cells(cut)));
        }

        [Fact]
        public void QuickTable_applies_a_changed_format()
        {
            var cut = Render<QuickTableHost>();

            cut.Instance.Format = "000";
            cut.Render();

            cut.WaitForAssertion(() => Assert.Equal(["a", "a", "005", "b", "b", "007"], Cells(cut)));
        }

        [Fact]
        public void QuickTable_keeps_the_sort_expression_when_a_render_repeats_it()
        {
            var cut = Render<QuickTableHost>();
            var before = SortBuilder(cut);

            cut.Render();

            Assert.Same(before, SortBuilder(cut));
        }

        private static object SortBuilder(IRenderedComponent<QuickTableHost> cut) =>
            ((ISortBuilderColumn<Row>)cut.FindComponent<PropertyColumn<Row, int>>().Instance).SortBuilder;
    }
}
