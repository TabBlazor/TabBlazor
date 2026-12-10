using Microsoft.AspNetCore.Components.Forms;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.Options;
using TabBlazor.Components.Modals;
using TabBlazor.Components.Tables;
using TabBlazor.Components.Tables.Components;
using TabBlazor.Services;
// ReSharper disable AsyncApostle.ConfigureAwaitHighlighting
// ReSharper disable AsyncApostle.AsyncAwaitMayBeElidedHighlighting
// ReSharper disable AsyncApostle.AsyncMethodNamingHighlighting

namespace TabBlazor
{
    /// <summary>
    /// Base class for the standard <c>Table</c> component: a feature-rich table over a list of
    /// <typeparamref name="Item"/> with editing (inline or popup), selection, grouping, paging, search and
    /// detail rows. Define columns in <see cref="ChildContent"/>; wire <see cref="OnItemEdited"/>,
    /// <see cref="OnItemAdded"/> and <see cref="OnItemDeleted"/> to enable the corresponding actions.
    /// </summary>
    public partial class Table<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Item>;

    public class TableBase<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicParameterlessConstructor)] Item> : ComponentBase, IPopupEditTable<Item>, ITable<Item>, IInlineEditTable<Item>, IDetailsTable<Item>, ITableRow<Item>, ITableState<Item>
    {
        private Item StateBeforeEdit;

        protected ElementReference table;
        private bool tableInitialized;
        [Inject] private TablerService tabService { get; set; }
        [Inject] private IModalService modalService { get; set; }
        [Inject] private IOptionsMonitor<TablerOptions> tablerOptions { get; set; }

        /// <summary>Unmatched HTML attributes applied to the table element.</summary>
        [Parameter(CaptureUnmatchedValues = true)]
        public IDictionary<string, object> UnknownParameters { get; set; }

        /// <summary>When true, shows the header area above the table. Defaults to true.</summary>
        [Parameter] public bool ShowHeader { get; set; } = true;
        /// <summary>When true, shows the column header row. Defaults to true.</summary>
        [Parameter] public bool ShowTableHeader { get; set; } = true;
        /// <summary>When true, rows can be selected. Defaults to false.</summary>
        [Parameter] public bool Selectable { get; set; }
        /// <summary>When true, shows a label when there are no items. Defaults to true.</summary>
        [Parameter] public bool ShowNoItemsLabel { get; set; } = true;
        /// <summary>CSS classes for the table element. Defaults to Tabler card-table styling.</summary>
        [Parameter] public string TableClass { get; set; } = "table card-table table-vcenter no-footer";
        /// <summary>The validation rule set applied while editing. Defaults to <c>"default"</c>.</summary>
        [Parameter] public string ValidationRuleSet { get; set; } = "default";
        /// <summary>Optional custom content for the table header area.</summary>
        [Parameter] public RenderFragment HeaderTemplate { get; set; }
        /// <summary>The column definitions for the table.</summary>
        [Parameter] public RenderFragment ChildContent { get; set; }
        /// <summary>Raised when a row is clicked.</summary>
        [Parameter] public EventCallback<Item> OnRowClicked { get; set; }
        /// <summary>Raised before an item enters edit mode.</summary>
        [Parameter] public EventCallback<Item> OnBeforeEdit { get; set; }
        /// <summary>Raised when an edited item is saved. Having a handler enables editing.</summary>
        [Parameter] public EventCallback<Item> OnItemEdited { get; set; }
        /// <summary>Raised when a new item is added. Having a handler enables adding.</summary>
        [Parameter] public EventCallback<Item> OnItemAdded { get; set; }
        /// <summary>Raised when an item is deleted. Having a handler enables deletion.</summary>
        [Parameter] public EventCallback<Item> OnItemDeleted { get; set; }
        /// <summary>When true, highlights rows on hover. Defaults to false.</summary>
        [Parameter] public bool Hover { get; set; }
        /// <summary>When true, wraps the table for horizontal scrolling on small screens. Defaults to false.</summary>
        [Parameter] public bool Responsive { get; set; }
        /// <summary>Factory used to create a new item when adding; defaults to <c>Activator.CreateInstance</c>.</summary>
        [Parameter] public Func<Task<Item>> AddItemFactory { get; set; }
        /// <summary>Custom delete confirmation; return false to cancel. Overrides <see cref="ConfirmDelete"/>.</summary>
        [Parameter] public Func<Item, Task<bool>> ConfirmDeleteFunction { get; set; }
        /// <summary>When true, shows a confirm dialog before deleting. Defaults to true.</summary>
        [Parameter] public bool ConfirmDelete { get; set; } = true;
        /// <summary>How rows are edited (e.g. inline or popup).</summary>
        [Parameter] public TableEditMode EditMode { get; set; }

        /// <summary>
        /// Required when <see cref="EditMode"/> is <see cref="TableEditMode.Custom"/>. Invoked when a row is
        /// edited or a new row is added; show your own modal for the supplied item and return its
        /// <see cref="ModalResult"/>. On a non-cancelled result the table raises <see cref="OnItemEdited"/> /
        /// <see cref="OnItemAdded"/> (with the result's data, or the original item) and refreshes. The custom
        /// component owns layout and validation.
        /// </summary>
        [Parameter] public Func<Item, Task<ModalResult>> CustomEdit { get; set; }

        [Parameter] public OnCancelStrategy? CancelStrategy { get; set; }

        protected IEnumerable<TableResult<object, Item>> TempItems { get; set; } = Enumerable.Empty<TableResult<object, Item>>();
        public bool ReloadingItems { get; set; }
        protected IDictionary<string, object> Attributes { get; set; }
        public bool ChangedItem { get; set; }
        public bool AllowAdd => OnItemAdded.HasDelegate && (EditMode != TableEditMode.Custom || CustomEdit != null);
        public bool HasGrouping => Columns.Any(x => x.GroupBy);
        [Parameter] public RenderFragment<Item> DetailsTemplate { get; set; }
        [Parameter] public Func<Item, bool> ShowDetails { get; set; }
        [Parameter] public bool ShowCheckboxes { get; set; }
        [Parameter] public Action<TableEditPopupOptions<Item>> EditPopupMutator { get; set; }
        public bool IsRowValid { get; set; }
        public List<IColumn<Item>> Columns { get; } = new();
        public List<IColumn<Item>> VisibleColumns => Columns.Where(x => x.Visible && x.ShowIn != ColumnVisibility.EditOnly).ToList();
        public List<IColumn<Item>> EditColumns => Columns.Where(x => x.ShowIn != ColumnVisibility.ViewOnly && (x.Visible || x.ShowIn == ColumnVisibility.EditOnly)).ToList();
        public bool IsAddInProgress { get; set; }
        public Item CurrentEditItem { get; private set; }

        /// <summary>True while the row being edited is saving (the OnItemEdited/OnItemAdded handler is running).</summary>
        public bool IsSaving { get; private set; }

        /// <summary>When true, the editing row is dimmed while its save handler runs. Defaults to true.</summary>
        [Parameter] public bool ShowSavingDimmer { get; set; } = true;

        private RefreshState lastRefreshState;

        public async Task OnValidSubmit(EditContext editContext)
        {
            IsSaving = true;
            await Refresh();

            try
            {
                if (IsAddInProgress)
                {
                    await OnItemAdded.InvokeAsync(CurrentEditItem);
                }
                else
                {
                    await OnItemEdited.InvokeAsync(CurrentEditItem);
                }
            }
            catch
            {
                IsSaving = false;
                await Refresh();
                throw;
            }

            IsSaving = false;
            await CloseEdit();
        }

        public async Task CancelEdit()
        {
            if (IsAddInProgress)
            {
                Items.Remove(CurrentEditItem);
            }

            if (StateBeforeEdit is not null)
            {
                var editItemIndex = Items.IndexOf(CurrentEditItem);
                Items.RemoveAt(editItemIndex);
                Items.Insert(editItemIndex, StateBeforeEdit);
            }

            await CloseEdit();
        }

        public async Task CloseEdit()
        {
            StateBeforeEdit = default;
            CurrentEditItem = default;
            IsAddInProgress = false;
            await Update();
        }

        [Parameter] public SelectAllStrategy SelectAllStrategy { get; set; } = SelectAllStrategy.AllPages;

        [Parameter] public bool ResetSortCycle { get; set; }
        [Parameter] public bool ShowFooter { get; set; } = true;
        [Parameter] public int PageSize { get; set; } = 20;
        [Parameter] public IList<Item> Items { get; set; }
        public IList<Item> CurrentItems => TempItems?.FirstOrDefault() ?? Items;
        [Parameter] public RenderFragment<Item> RowActionTemplate { get; set; }
        [Parameter] public List<Item> SelectedItems { get; set; }
        [Parameter] public bool MultiSelect { get; set; }
        [Parameter] public Func<Task<IList<Item>>> OnRefresh { get; set; }
        [Parameter] public int TotalCount { get; set; }
        [Parameter] public IDataProvider<Item> DataProvider { get; set; }
        public bool HasRowActions => RowActionTemplate != null || RowActionEndTemplate != null || AllowDelete || AllowEdit;

        public bool HasActionColumn => Columns.Any(e => e.ActionColumn);

        public bool ShowSearch { get; set; } = true;
        public int PageNumber { get; set; }
        public int VisibleColumnCount => Columns.Count(x => x.Visible) + (HasRowActions ? 1 : 0) + (ShowCheckboxes ? 1 : 0);
        public string SearchText { get; set; }

        public async Task RefreshItems(MouseEventArgs args)
        {
            ReloadingItems = true;
            Items.Clear();
            await Update();
            Items = await OnRefresh();
            ReloadingItems = false;
            await Update();
        }

        public async Task Search(string searchText)
        {
            try
            {
                SearchText = searchText;
                await Update(true);
            }
            catch (Exception)
            {
                //HandleError("Something went wrong when searching", e);
                SearchText = "";
                await Update();
            }
        }

        public async Task UnSelectAll()
        {
            SelectedItems.Clear();
            SelectedItem = default;
            await UpdateSelected();
        }

        public async Task SelectAll()
        {
            if (CurrentItems == null || !CurrentItems.Any()) return;
            if (SelectAllStrategy == SelectAllStrategy.AllPages)
            {
                var currentPageNumber = PageNumber;
                var currentPageSize = PageSize;
                PageNumber = 0;
                PageSize = int.MaxValue;
                SelectedItems = (await DataProvider.GetData(Columns, this, CurrentItems).ConfigureAwait(false)).First();
                PageNumber = currentPageNumber;
                PageSize = currentPageSize;
            }
            else
            {
                SelectedItems = CurrentItems.ToList();
            }

            SelectedItem = SelectedItems.First();
            await UpdateSelected();
        }

        public Task ClearSelectedItem()
        {
            //if (ChangedItem)
            //{
            //    ChangedItem = false;
            //    return;
            //}

            //SelectedItem = default;
            //await Update();
            return Task.CompletedTask;
        }

        public async Task Update(bool resetPage = false)
        {
            if (DataProvider == null) return;
            if (CurrentEditItem == null || !TempItems.Any())
            {
                TempItems = await DataProvider.GetData(Columns, this, Items, resetPage);
                await Refresh();
            }
        }

        public void AddColumn(IColumn<Item> column)
        {
            Columns.Add(column);
            ShowSearch = Columns.Any(x => x.Searchable);
            StateHasChanged();
        }

        public void RemoveColumn(IColumn<Item> column)
        {
            Columns.Remove(column);
            StateHasChanged();
        }

        public async Task SetPage(int pageNumber)
        {
            PageNumber = pageNumber;
            await Update();
        }

        public async Task FirstPage()
        {
            if (PageNumber != 0)
            {
                PageNumber = 0;
                await Update();
            }
        }

        public async Task NextPage()
        {
            if (PageNumber < TotalCount / PageSize)
            {
                PageNumber++;
                await Update();
            }
        }

        public async Task PreviousPage()
        {
            if (PageNumber >= 1)
            {
                PageNumber--;
                await Update();
            }
        }

        public async Task LastPage()
        {
            PageNumber = (int)Math.Ceiling((decimal)TotalCount / PageSize) - 1;
            await Update();
        }

        public void SetPageSize(int pageSize)
        {
            PageSize = pageSize;
        }

        public string GetColumnWidth()
        {
            var width = 16; //(AllRowActions.Count * 25) + 16;
            return Math.Max(width, 80) + "px";
        }

        [Parameter] public RenderFragment<Item> RowActionEndTemplate { get; set; }
        [Parameter] public EventCallback<List<Item>> SelectedItemsChanged { get; set; }
        [Parameter] public EventCallback<Item> OnItemSelected { get; set; }
        [Parameter] public Func<Item, bool> AllowDeleteExpression { get; set; }
        [Parameter] public Func<Item, bool> AllowEditExpression { get; set; }
        [Parameter] public bool KeyboardNavigation { get; set; }
        public bool AllowDelete => OnItemDeleted.HasDelegate;
        public bool AllowEdit =>
            (EditMode == TableEditMode.Custom ? CustomEdit != null : OnItemEdited.HasDelegate)
            && !IsAddInProgress;
        public Item SelectedItem { get; set; }

        public async Task RowClicked(Item item)
        {
            if (!ShowCheckboxes)
            {
                await SetSelectedItem(item);
            }

            await OnRowClicked.InvokeAsync(item);
        }

        public async Task SetSelectedItem(Item item)
        {
            SelectedItems ??= [];

            if (IsSelected(item))
            {
                SelectedItems.Remove(item);
                SelectedItem = default;
            }
            else
            {
                if (!MultiSelect)
                {
                    SelectedItems.Clear();
                }

                SelectedItems.Add(item);
            }

            SelectedItem = item;
            await UpdateSelected();
        }

        public async Task OnDeleteItem(Item item)
        {
            if (ConfirmDeleteFunction != null)
            {
                if (!await ConfirmDeleteFunction(item))
                {
                    return;
                }
            }
            else if (ConfirmDelete)
            {
                var result = await modalService.ShowDialogAsync(new DialogOptions
                {
                    MainText = "Are you sure you want to delete?",
                    IconType = InternalIcons.Alert_triangle,
                    StatusColor = TablerColor.Danger
                });
                if (!result)
                {
                    return;
                }
            }

            Items.Remove(item);
            await OnItemDeleted.InvokeAsync(item);
            await CloseEdit();
        }

        public void EditItem(Item tableItem)
        {
            var onCancelStrategy = CancelStrategy ?? tablerOptions.CurrentValue.DefaultOnCancelStrategy;
            if (!IsAddInProgress && onCancelStrategy == OnCancelStrategy.Revert)
            {
                StateBeforeEdit = tableItem.Copy();
            }

            if (OnBeforeEdit.HasDelegate)
            {
                OnBeforeEdit.InvokeAsync(tableItem);
            }

            CurrentEditItem = tableItem;
            StateHasChanged();
        }

        public async Task EditItemAsync(Item tableItem)
        {
            if (EditMode == TableEditMode.Custom)
            {
                if (CustomEdit is null) return;

                var result = await CustomEdit(tableItem);
                if (result is { Cancelled: false })
                {
                    var edited = result.Data is Item updated ? updated : tableItem;
                    await OnItemEdited.InvokeAsync(edited);
                    await Update();
                }

                return;
            }

            EditItem(tableItem);
        }

        [Parameter] public bool UseNaturalSort { get; set; } = false;

        protected override async Task OnParametersSetAsync()
        {
            var current = RefreshState.Capture(this);
            var needsRefresh = current.NeedsRefresh(lastRefreshState);
            lastRefreshState = current;

            if (needsRefresh)
            {
                await Update();
            }
        }

        private sealed record RefreshState(
            IList<Item> Items,
            int? ItemsCount,
            IDataProvider<Item> DataProvider,
            int PageSize)
        {
            public static RefreshState Capture(ITable<Item> table) =>
                new(table.Items, table.Items?.Count, table.DataProvider, table.PageSize);

            public bool NeedsRefresh(RefreshState previous) =>
                previous is null
                || !ReferenceEquals(Items, previous.Items)
                || ItemsCount != previous.ItemsCount
                || !ReferenceEquals(DataProvider, previous.DataProvider)
                || PageSize != previous.PageSize;
        }

        protected override async Task OnAfterRenderAsync(bool firstRender)
        {
            if (!firstRender && !tableInitialized)
            {
                if (KeyboardNavigation)
                {
                    await tabService.PreventDefaultKey(table, "keydown", ["ArrowUp", "ArrowDown"]);
                }

                tableInitialized = true;
                await Update();
            }
        }

        protected override void OnInitialized()
        {
            DataProvider ??= new TheGridDataFactory<Item>();
            if (Hover)
            {
                TableClass += " table-hover";
            }

            var baseAttributes = new Dictionary<string, object>
            {
                {"class", TableClass}
            };
            if (UnknownParameters?.TryGetValue("class", out var parameter) is true)
            {
                baseAttributes["class"] = TableClass + " " + parameter;
                baseAttributes.Union(UnknownParameters.Where(x => x.Key != "class") ?? new Dictionary<string, object>()).ToDictionary(x => x.Key, x => x.Value);
            }

            Attributes = baseAttributes;
        }

        public string GetTableCssClass()
        {
            var classBuilder = new ClassBuilder();
            return classBuilder
                .Add("tabler-table")
                .AddIf("grouped-table", HasGrouping)
                .AddIf("table-responsive", Responsive)
                .ToString();
        }

        public bool IsSelected(Item item)
        {
            return SelectedItems != null && SelectedItems.Contains(item);
        }

        public bool IsEditingItem(Item item)
        {
            return CurrentEditItem != null && EqualityComparer<Item>.Default.Equals(item, CurrentEditItem);
        }

        protected bool ShowDetailsRow(Item item)
        {
            var showDetails = ShowDetails == null || ShowDetails.Invoke(item);
            return showDetails && DetailsTemplate != null && IsSelected(item);
        }

        private async Task UpdateSelected()
        {
            await OnItemSelected.InvokeAsync(SelectedItem);
            await SelectedItemsChanged.InvokeAsync(SelectedItems);
            await Update();
        }

        public async Task MoveToItem(Item item)
        {
            TempItems = await DataProvider.GetData(Columns, this, Items, false, true, item);
            await Refresh();
        }

        public async Task Refresh()
        {
            await InvokeAsync(StateHasChanged);
        }

        protected async Task OnAddItem()
        {
            if (IsAddInProgress)
            {
                return;
            }

            if (EditMode == TableEditMode.Custom)
            {
                if (CustomEdit is null) return;

                var newItem = AddItemFactory != null
                    ? await AddItemFactory()
                    : (Item)Activator.CreateInstance(typeof(Item));

                var result = await CustomEdit(newItem);
                if (result is { Cancelled: false })
                {
                    var added = result.Data is Item created ? created : newItem;
                    await OnItemAdded.InvokeAsync(added);
                    await Update();
                }

                return;
            }

            IsAddInProgress = true;
            Item tableItem;
            if (AddItemFactory != null)
            {
                tableItem = await AddItemFactory();
            }
            else
            {
                tableItem = (Item)Activator.CreateInstance(typeof(Item));
            }

            Items.Add(tableItem);
            EditItem(tableItem);
            TempItems = await DataProvider.GetData(Columns, this, Items, false, false, tableItem);
        }
    }

    public enum SelectAllStrategy
    {
        AllPages = 0,
        CurrentPage = 1
    }
}