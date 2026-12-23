# TabBlazor — AI agent guide

Usage notes for AI coding agents consuming the `TabBlazor` NuGet package. Goal: wire up
the library, pick the right component and use it correctly without reading the source.

**Parameter reference:** `componentapi.json` (package root) is a machine-readable manifest
of every component and its parameters — name, type, whether it's
`[Parameter]`/`[CascadingParameter]`, `EditorRequired`, default value, the declaring type
for inherited params, and the XML summary. It is generated from the built assembly on every
pack, so it matches this version. Schema: `tabblazor-component-api/v1`. For non-component
types (services, options, `DataRequest`, …) read the XML docs (`TabBlazor.xml`, next to
`TabBlazor.dll`) or step into source via Source Link.

This file covers what the manifest can't: which component to use, how the pieces fit
together, and the traps.

- Packages: `TabBlazor` (components), `TabBlazor.QuickTable.EntityFramework` (optional EF Core adapter for `QuickTable` only),
  `TabBlazor.Markdown` (Markdig renderer for `MarkdownEditor`), `TabBlazor.TipTap` (`RichTextEditor`, WYSIWYG)
- Root namespace: `TabBlazor`
- Target: .NET 10 and .NET 11, Blazor Server and WebAssembly
- UI base: [Tabler](https://preview.tabler.io/) 1.8 (Bootstrap-based). Minimal JS interop.
- Live examples with source: https://tabblazor.com

## Setup (required)

1. Register services in `Program.cs`:
   ```csharp
   builder.Services.AddTabBlazor(options =>
   {
       options.EnablePopper = true; // optional: dynamic tooltip/dropdown/popover positioning
   });
   ```
   `AddTabBlazor` returns a `TabBlazorBuilder`. Chain `.AddValidation<TValidator>()` to plug
   in a custom `IFormValidator` (default is DataAnnotations). See [Options](#options).

2. Add to `_Imports.razor`:
   ```razor
   @using TabBlazor
   ```

3. Reference styles and script in `App.razor` (Server) or `index.html` (WebAssembly):
   ```html
   <link rel="stylesheet" href="https://unpkg.com/@tabler/core@1.8.1/dist/css/tabler.min.css" />
   <link rel="stylesheet" href="_content/TabBlazor/css/tabblazor.min.css" />
   <link rel="stylesheet" href="YourApp.styles.css" />
   <script src="_content/TabBlazor/js/tabblazor.js"></script>
   ```
   `YourApp.styles.css` is the app's scoped-CSS bundle (the Blazor templates link it already;
   in .NET 9+ templates it is `@Assets["YourApp.styles.css"]`). It imports TabBlazor's scoped
   styles; without it Tabs, DataView, Dropdown, Datepicker, Offcanvas, Tooltip, Popover and
   RangeSlider render without part of their styling.

4. Put the hosts for the services once in the main layout. Without them
   `IModalService`, `IOffcanvasService` and `ToastService` calls show nothing:
   ```razor
   <ModalContainer />
   <ToastContainer />
   <OffcanvasContainer />
   ```

## Pick the right component

| Need | Use |
| --- | --- |
| List or table of records, new code | `DataView` (preview) — see below |
| Existing screens built on `Table` / `QuickTable` | Keep them; they are unchanged. Don't migrate unless asked. |
| Form with validation | `TablerForm` + inputs |
| Markdown text with toolbar, preview, uploads | `MarkdownEditor` (+ `TabBlazor.Markdown` for the preview) |
| Rich text (WYSIWYG), stored as HTML or JSON | `RichTextEditor` from `TabBlazor.TipTap` (+ `RichTextView` to show it) |
| Tabbed page or card | `Tabs` / `Tab` |
| Dialog returning a result | `IModalService.ShowAsync<T>` |
| Yes/no confirm | `IModalService.ShowDialogAsync` |
| Side panel | `<Offcanvas>` (declarative) or `IOffcanvasService` |
| Notification | `ToastService` |
| File selection by drag and drop | `Dropzone` (`@bind-Files`; the app reads and uploads each `IBrowserFile`) |
| Announcement strip above the navbar | `Banner` |
| Admin layout | `Page`, `Navbar`, `Card` — see the demo site's layout |

## Component conventions

- Most components inherit `TablerBaseComponent`. Common params: `TextColor`,
  `BackgroundColor` (both `TablerColor`), `ChildContent`, `OnClick`.
- Unmatched HTML attributes pass through to the root element. A user-supplied `class` is
  merged with the component's classes, not replaced.
- Colors come from the `TablerColor` enum (`TablerColor.Primary`, `TablerColor.Danger`, …).
  Don't hand-write Bootstrap color classes on TabBlazor components.

## Icons: no icon set ships

Components that take an icon (`Icon`, `Tab.Icon`, `RowAction.Icon`, …) want an `IIconType`.
The package contains **no icon catalog**. `TablerIcons.Heart` and friends in the demo site
come from a static class in the docs project, not from the package. Create your own with the
icons you use; the SVG elements come from https://tabler.io/icons:

```csharp
public static class AppIcons
{
    public static IIconType Heart => new TablerIcon(
        "<path stroke='none' d='M0 0h24v24H0z' fill='none' /><path d='M19.5 12.572l-7.5 7.428l-7.5 -7.428a5 5 0 1 1 7.5 -6.566a5 5 0 1 1 7.5 6.572' />");
}
```
```razor
<Icon IconType="AppIcons.Heart" Size="16" TextColor="TablerColor.Red" />
```
`MDIcon` does the same for Material Design icon paths.

## DataView (preview)

One component for tables and lists: paging, sorting, word search, column filters, editing,
selection, row and bulk actions, detail rows, virtualization and URL state.

### Data in — pick one

- `Items` — an in-memory `IEnumerable<TItem>`. Paging, sorting, search and filters run in memory.
- `ItemsProvider` — `Func<DataRequest, CancellationToken, Task<DataPage<TItem>>>` for a server or
  database. Translate the request yourself and pass the token on.
- `Source` — an `IDataViewSource<TItem>` (same contract as a class; `InMemorySource<TItem>` is
  the built-in one).

`DataRequest` carries `Page` (offset or cursor), `Sorts`, `Search`, `Filters` and `Columns`.
Sorts and filters name columns by id. Return `new DataPage<TItem>(items, totalCount)`, or
`(items, null, nextCursor)` with `PagingMode.Cursor`.

Always set `KeySelector` (`o => o.Id`): selection, editing and stable paging rely on it.

```razor
<DataView Items="orders" Title="Orders" KeySelector="o => o.Id" PageSize="10">
    <DataColumn Value="o => o.OrderNo" Title="Order" Sortable Searchable />
    <DataColumn Value="o => o.Customer.Name" Title="Customer" Sortable Searchable />
    <DataColumn Value="o => o.Status" Sortable Filterable />
    <DataColumn Value="o => o.OrderDate" Format="yyyy-MM-dd" Sortable DefaultSort="SortOrder.Descending" />
    <DataColumn Value="o => o.Total" Format="N2" Align="Align.End" Sortable />
</DataView>
```

```razor
<DataView TItem="Order" ItemsProvider="LoadAsync" KeySelector="o => o.Id" Title="Orders">
    ...
</DataView>

@code {
    private async Task<DataPage<Order>> LoadAsync(DataRequest request, CancellationToken cancellationToken)
    {
        // EF Core: create one DbContext per call from IDbContextFactory<T>, apply request.Sorts,
        // request.Search and request.Filters, then Skip/Take from request.Page.
        return await api.GetOrdersAsync(request, cancellationToken);
    }
}
```

### Columns

- `DataColumn Value="o => …"` takes a member path or a calculated value. Use `Template`
  (`RenderFragment<TItem>`) for custom cell content.
- Column id: the camelCased member path (`customer.name`); for a calculated value, the members
  it uses joined with `-` (`firstName-lastName`). Override with `Id`, `SortBy`, `FilterBy`.
  These ids appear in `DataRequest`, URL state and `EditResult.Invalid` field names.
- Useful flags: `Sortable`, `Searchable`, `Filterable`, `DefaultSort`, `Format`, `Align`,
  `HideBelow` (breakpoint), `Visible`, `Editable`/`ReadOnly`, `Options` (choices for filters and editors).

### Editing

```razor
<DataView Items="orders" KeySelector="o => o.Id" EditMode="DataEditMode.Inline"
          SaveItem="SaveAsync" DeleteItem="DeleteAsync" NewItem="() => new Order()">
    ...
</DataView>

@code {
    // ctx.Draft is a copy; the row only changes when this returns Saved.
    private async Task<EditResult<Order>> SaveAsync(DataEditContext<Order> ctx)
    {
        if (await api.OrderNoTakenAsync(ctx.Draft))
            return EditResult.Invalid(("orderNo", "Order number already exists"));
        return EditResult.Saved(await api.SaveAsync(ctx.Draft));
    }

    private async Task<EditResult> DeleteAsync(Order order)
    {
        await api.DeleteAsync(order.Id);
        return EditResult.Deleted();
    }
}
```
`EditMode`: `Inline`, `Popup`, `Drawer`, or `Custom` (handle `OnCustomEdit` yourself).
Failures: `EditResult.Failed("message")`.

### Actions, selection, details, views

```razor
<DataView Items="orders" KeySelector="o => o.Id"
          SelectionMode="DataSelectionMode.Multiple" @bind-SelectedItems="selected"
          DeleteItems="DeleteSelectedAsync" DetailsMode="DataDetailsMode.Drawer"
          Views="DataViewKind.Table | DataViewKind.List">
    <DataColumn Value="o => o.OrderNo" Sortable Searchable />
    <RowActions>
        <EditAction />
        <DeleteAction />
        <RowAction Title="Open" Icon="AppIcons.External" Href="@(o => $"orders/{o.Id}")" />
        <RowAction Title="Archive" OnClick="@(o => ArchiveAsync(o))" Confirm="Archive this order?" Danger />
    </RowActions>
    <BulkActions>
        <BulkAction Title="Export" OnClick="@(s => ExportAsync(s))" />
        <BulkDeleteAction />
    </BulkActions>
    <DetailsTemplate>@context.Item.Notes</DetailsTemplate>
    <ListItemTemplate>@context.OrderNo</ListItemTemplate>
</DataView>
```
- `SelectedItems` is an `IReadOnlyList<TItem>` that survives paging and search. Bulk handlers get
  a `DataSelection<TItem>`; when `AllMatching` is true it carries the request instead of every row.
- Other slots: `ToolbarTemplate`, `HeaderTemplate`, `EmptyTemplate`, `NoResultsTemplate`,
  `LoadingTemplate`, `ErrorTemplate` (gets the `Exception`), `MobileTemplate`, `RowActionsTemplate`.
- `UrlState` (with a unique `Id`) keeps page, sort, search and filters in the query string;
  `UrlHistory="UrlHistoryMode.Push"` adds a history entry per change.
- `Virtualize` shows one scrolling list instead of pages. It needs a fixed row height
  (`ItemSize`) and a `Height` on the view.
- UI strings: the `Text` parameter, or app-wide via [Options](#options).

## Tabs

```razor
<Tabs UrlParameter="tab">
    <Tab Id="overview" Title="Overview" Icon="AppIcons.Dashboard">…</Tab>
    <Tab Id="orders" Title="Orders" Badge="@orderCount.ToString()" OnActivated="LoadOrdersAsync">…</Tab>
</Tabs>
```
- `UrlParameter` makes `?tab=orders` select a tab (by `Id`, else 1-based position). Each Tabs on a
  page needs its own parameter name.
- Inactive tabs are not rendered until visited. `KeepAlive` keeps visited tabs rendered;
  `Preload` renders them ahead (`TabPreload.Hover` or `TabPreload.Eager`).
- Phones get a sideways-scrolling tab row. `MobilePlacement="TabsMobilePlacement.Bottom"` pins
  the tabs to a bottom bar instead — use it for **one page-level Tabs only**, with an `Icon` on
  every tab. `ShowMobileTitle` controls the title strip above the content.

## Forms

```razor
<TablerForm Model="model" OnValidSubmit="SaveAsync">
    <div class="mb-3">
        <label class="form-label">Name</label>
        <InputText class="form-control" @bind-Value="model.Name" />
        <TabValidationMessage For="() => model.Name" />
    </div>
    <div class="mb-3">
        <Select Items="countries" @bind-SelectedValue="model.CountryCode"
                TextExpression="c => c.Name" ConvertExpression="c => c.Code" />
    </div>
    <Button Type="ButtonType.Submit" BackgroundColor="TablerColor.Primary">Save</Button>
</TablerForm>
```
- Text fields use Blazor's own `InputText`/`InputNumber`/`InputTextArea` with Bootstrap classes.
  There is no `TextInput` component.
- TabBlazor inputs: `Select`, `ItemSelect` (single or multi), `Typeahead`, `Autocomplete`,
  `Datepicker`, `NumberInput`, `ValueInput`, `Checkbox`, `RangeSlider`, `Dropzone`. Binding names differ per
  input (`@bind-Value`, `@bind-SelectedValue`, `@bind-SelectedValues`, `@bind-SelectedDate`, `@bind-Files`) —
  check the manifest. `Select`/`ItemSelect` need `ConvertExpression` when the bound value is not
  the item itself.

## Markdown editor

```razor
<MarkdownEditor @bind-Value="model.Description" Label="Description" Mode="MarkdownEditorMode.Split"
                UploadFile="UploadAsync" OnUploadStateChanged="busy => saving = busy" />
```
- A text area with a toolbar (including a table size picker), shortcuts, and Enter continuing lists,
  quotes and table rows. In a table, Tab/Shift+Tab move between cells and line up the columns
  (Escape, then Tab leaves the editor); the table editor dialog (grid, rows/columns, alignment,
  spreadsheet paste) opens from the table menu, from Ctrl+Alt+T, or from the table button itself,
  which turns into "Edit table" while the caret is in a table. Outer pipes are optional;
  a table needs a separator row under its header. It works inside and outside a form,
  and in static server rendering it is a plain text area that posts as `Model.Description`
  (override with `Name`).
- The value reaches .NET after `DebounceMs` (300) of no typing, on blur and after toolbar
  actions — not on every key.
- **Preview needs a renderer**: `services.AddTabBlazorMarkdown()` from the `TabBlazor.Markdown`
  package (Markdig, safe by default), or any `IMarkdownRenderer`. Without one there are no
  preview buttons. Use the same `IMarkdownRenderer` to show saved markdown elsewhere:
  `<div class="markdown">@Markdown.Render(text)</div>`.
- `Mode="MarkdownEditorMode.Hybrid"` keeps the markdown text but styles it as you type
  (monospace, bold/headings/links/code highlighted, markers dimmed). It needs no renderer;
  with one it is also a view button.
- `Modes="[MarkdownEditorMode.Edit, MarkdownEditorMode.Hybrid]"` picks the view buttons and
  their order (default: all; Preview/Split only with a renderer). One mode = no buttons.
- **Uploads**: `UploadFile(EditorUploadFile file, CancellationToken token)` stores the file
  and returns `new EditorUploadResult(url)`. Images are embedded, other files linked.
  `AcceptedFileTypes` defaults to `"image/*"`; `MaxFileSize` to 10 MB. Throw
  `EditorUploadException("…")` to reject a file with a message. Disable saving while
  `IsUploading`, or the saved text contains placeholders. Serve uploaded files with
  `Content-Disposition: attachment` (or from another domain) and `X-Content-Type-Options: nosniff`.
- Custom buttons: `<ToolbarExtra>` plus `editorRef.InsertAsync("…")`.

## Rich text editor (TabBlazor.TipTap)

```razor
<RichTextEditor @bind-Value="model.Body" Label="Body"
                Extensions="RichTextExtensions.Default | RichTextExtensions.Table | RichTextExtensions.Mention"
                MentionSearch="SearchPeopleAsync" UploadFile="UploadAsync" />
<RichTextView Html="@article.Body" />
```
- A TipTap (ProseMirror) WYSIWYG editor with a Tabler toolbar. `Value` is HTML (`Format` =
  `RichTextEditorFormat.Json` for the TipTap JSON document, `Markdown` for markdown); an empty editor is `null`. Same sync
  rules as `MarkdownEditor`: `DebounceMs` (300), blur and toolbar actions, never per key.
- `Extensions` (flags): `Basic` (headings, marks, lists, quote, code block, link, undo), `Image`,
  `Table`, `TaskList`, `TextAlign`, `Highlight`, `Typography`, `Mention`. `Default` = Basic | Image.
  Content of a feature that is off is reduced to paragraphs on paste and load.
- `Format="RichTextEditorFormat.Markdown"` stores markdown (GFM tables and task lists) while editing
  visually; underline, highlight and alignment are off in that mode. Mentions become
  `[@ id="…" label="…"]`. Show it with an `IMarkdownRenderer`.
- `Toolbar` picks buttons and order: `RichTextToolbar.Minimal` (bold, italic, lists, link),
  `RichTextToolbar.Full` (default), or a list of `RichTextTool` with `Separator` between groups. It does
  not restrict content; set `Extensions` too.
- **Sanitize**: HTML from the browser can contain anything. Sanitize where you save, and show it
  with `RichTextView`, which needs `services.AddTabBlazorTipTap(o => o.AllowHtml(sanitize))` (or
  `AllowUnsanitizedHtml = true`) and throws otherwise. Allow the `data-*` attributes of mentions
  and task lists in the sanitizer (see the package README).
- **JSON to HTML**: `RichTextJson.ToHtml(json)` turns a `Format="Json"` value into HTML in .NET
  (no browser, so emails, PDFs, APIs). Safe by construction, no sanitizer needed; show it with
  `<RichTextView Json="@json" />`. Unknown nodes are dropped unless `o.Json.Nodes["type"]`
  renders them (encode values with `RichTextJson.Encode`).
- If `tiptap.js` can't load (blocked, missing, CSP), the editor falls back to a plain text area
  with the raw value (still bound), raises `OnLoadError` and sets `LoadFailed`; it never throws.
- **Mentions**: `RichTextExtensions.Mention` + `MentionSearch(query, token)` returning
  `RichTextMention(id, label)`. Stored as `<span data-type="mention" data-id="…">`;
  `RichTextMentions.GetIds(html)` returns the ids.
- **Uploads**: same `UploadFile`/`EditorUploadResult` contract as `MarkdownEditor`. Images are never
  stored as base64; pasted `data:` images are uploaded.
- **Custom extensions**: list ES modules in `TipTapOptions.ExtensionModules`; each exports
  `register(registry)` and calls `registry.add(name, options => Node.create(...))`, importing TipTap
  from `_content/TabBlazor.TipTap/tiptap.js` (never npm). Turn on with `CustomExtensions="['name']"`.
  Toolbar buttons: `<ToolbarExtra>` with `data-rt-command="toggleBold"` (+ `data-rt-args` JSON), or
  `RunCommandAsync` / `InsertContentAsync`.

## Modals

```csharp
@inject IModalService ModalService

var result = await ModalService.ShowAsync("Edit order",
    new RenderComponent<EditOrder>().Set(c => c.OrderId, id));

if (!result.Cancelled)
{
    var data = result.Data; // from ModalService.Close(ModalResult.Ok(data))
}
```
- Inside the modal component, inject `IModalService` and call `Close(ModalResult.Ok(payload))`,
  or `Close()` to cancel.
- Confirm: `await ModalService.ShowDialogAsync(new DialogOptions { … })` returns `bool`.

## Offcanvas

- Declarative: `<Offcanvas @bind-Open="open" Title="Details" Position="OffcanvasPosition.End" Size="OffcanvasSize.Medium" OnClosing="…">…</Offcanvas>`.
- Service: `await OffcanvasService.ShowAsync("Title", new RenderComponent<T>().Set(…))` returns an
  `OffcanvasResult`; close from inside with `IOffcanvasService.Close(…)`.

## Toasts

```csharp
await ToastService.AddToastAsync(new ToastModel
{
    Title = "Saved",
    Message = "The order was saved.",
    Options = new ToastOptions { Delay = 0 } // 0 = stays until closed
});
```

## Options

Set in `AddTabBlazor(options => …)`:

- `EnablePopper` — load Popper (from `PopperScriptUrl`) for positioning. Also turned on by a
  non-default `DefaultPositioning`.
- `DefaultPositioning` — default for every component with a `Positioning` parameter. A `Dropdown`
  with `Positioning="Positioning.Fixed"` also works without Popper; DataView's table menus use it
  so a scroll box does not clip them.
- `Tabs` — app-wide `Preload`, `PreloadDelay`, `KeepAlive`, `UrlHistory` for Tabs.
- `Overlays.UseNativeDialog` — render modals and offcanvas panels as a native `<dialog>` (default
  `false`). `UseNativeDialog` on `ModalOptions`, `OffcanvasOptions` or `<Offcanvas>` overrides it for
  one overlay, but an overlay above a native one is always native. Handwritten overlays (`z-index`)
  do not show above a native dialog; CSS and tests must not depend on `div.modal` or `.modal-backdrop`.
- `Overlays.Modal` / `Overlays.Offcanvas` — app-wide `CloseOnEsc`, `CloseOnClickOutside`, `Backdrop`, …
  for settings that `ModalOptions` / `OffcanvasOptions` leave `null`. `<Offcanvas>` ignores them.
  With `CloseOnClickOutside` on, set it to `false` on modals that hold a form. The settings on
  `ModalOptions` / `OffcanvasOptions` are `bool?`, so `@bind-Value` needs a `bool` of your own.
- In a native dialog, Esc raises `cancel` on the dialog. Content that uses Esc itself (an open list) must
  set `data-handles-escape` while it does, or call `preventDefault()` on the `keydown`.
- `DataViewText` — app-wide DataView UI strings.
- `DataViewTextResource` — a resource marker type to translate DataView strings through
  `IStringLocalizerFactory` (`services.AddLocalization()`); keys are the `DataViewText` property names.
- `MarkdownEditorText` / `MarkdownEditorTextResource` — the same for `MarkdownEditor`.

## Registered services (from AddTabBlazor)

`IModalService`, `IOffcanvasService`, `ToastService`, `TablerService` (JS interop),
`IFormValidator` (default `TablerDataAnnotationsValidator`), `FlagService`,
`TableFilterService`, plus internal registries for Tabs/DataView URL state and overlay
stacking. `IPopperService` is registered only when Popper is enabled.

## Traps

- **No icons in the package** — see [Icons](#icons-no-icon-set-ships).
- **Missing layout hosts** — modal/offcanvas/toast service calls do nothing without
  `ModalContainer`, `OffcanvasContainer`, `ToastContainer`.
- **Missing `YourApp.styles.css`** — components look partly unstyled.
- **`Align` is ambiguous** when another library also has one. Add
  `@using Align = TabBlazor.Align`.
- **bUnit tests:** TabBlazor has a `RenderComponent<T>` type. Use bUnit's `Render<T>(…)`.
- **Tabler CSS version:** link the Tabler version this package targets (1.8.x), not an older one.
- **Long text on Blazor Server**: a text field sends its whole value in one SignalR message, and
  the default limit is 32 KB. Raise it for `MarkdownEditor` (and `InputTextArea`) with
  `.AddInteractiveServerComponents().AddHubOptions(o => o.MaximumReceiveMessageSize = 1024 * 1024)`.
- **`TabBlazor.QuickTable.EntityFramework` is for QuickTable only.** DataView needs no
  adapter: query EF Core in an `ItemsProvider`.

## Where to look for more

- `componentapi.json` and `TabBlazor.xml` in the package; Source Link for exact source.
- https://tabblazor.com — every component with live examples and their source.
- Component folders in the repo (`src/TabBlazor/Components/`): Accordions, Alerts, Avatars, Banners,
  Badges, Buttons, Cards, Carousel, Confetti, Dashboards, DataGrid, DataViews, Dimmers,
  Dropdowns, Flags, Forms, Icons, Inputs, Layouts, Modals, Navbars, Navigation, ObjectBrowser,
  Offcanvas, Pages, Popovers, Progresses, QuickTables, RangeSliders, Signals, Sparklines,
  Statuses, SwitchContent, Tables, Tabs, Timelines, Toasts, Tooltips, TreeViews, Utilities.
