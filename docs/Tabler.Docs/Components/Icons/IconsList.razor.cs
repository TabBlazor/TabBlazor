using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Timers;
using TabBlazor;
using TabBlazor.Services;
using Tabler.Docs.Icons;

namespace Tabler.Docs.Components.Icons
{
    public partial class IconsList : ComponentBase, IDisposable
    {
        [Inject] private TablerService tabService { get; set; }
        [Inject] private ToastService toastService { get; set; }

        private List<ListIcon> icons = new List<ListIcon>();
        private List<ListIcon> filteredIcons = new List<ListIcon>();
        private List<ListIcon> selectedIcons = new List<ListIcon>();
        private int size = 24;
        private int rotate = 0;
        private IconAnimation animation = IconAnimation.None;
        private string searchText;
        private string color;

        // One scan of all icons costs roughly 60 ms on WebAssembly, so a burst of
        // typing is collapsed into a single search.
        private const int SearchDebounce = 150;
        private Timer searchDebounceTimer;
        private string category = AllCategories;
        private List<string> categories = new();
        private const string AllCategories = "All categories";

        private string style = AllStyles;
        private readonly List<string> styles = new() { AllStyles, OutlineOnly, FilledOnly };
        private const string AllStyles = "All styles";
        private const string OutlineOnly = "Outline";
        private const string FilledOnly = "Filled";
        private ContentRect iconContainerRect;

        private List<IconProvider> filterProviders = new List<IconProvider>();
        private List<IconProvider> supportedProviders = new List<IconProvider>();
        protected override void OnInitialized()
        {
            searchDebounceTimer = new Timer { Interval = SearchDebounce, AutoReset = false };
            searchDebounceTimer.Elapsed += async (_, _) =>
            {
                SearchIcons();
                await InvokeAsync(StateHasChanged);
            };

            LoadIcons(typeof(TablerIcons), TablerIconsMetadata.ByPropertyName);
            LoadIcons(typeof(MDIcons), null);

            categories = icons
                .Select(e => e.Metadata?.Category)
                .Where(e => !string.IsNullOrWhiteSpace(e))
                .Distinct()
                .OrderBy(e => e)
                .Prepend(AllCategories)
                .ToList();

            supportedProviders = EnumHelper.GetList<IconProvider>().Where(e => e != IconProvider.Other).ToList();
            filterProviders = supportedProviders.ToList();

            icons = icons.OrderBy(e => e.Name).ToList();
            filteredIcons = icons;

        }

        private void ToggleFilterProvider(IconProvider provider)
        {
            if (filterProviders.Contains(provider))
            {
                filterProviders.Remove(provider);
            }
            else
            {
                filterProviders.Add(provider);
            }
            SearchIcons();
        }

        private void LoadIcons(Type iconsType, IReadOnlyDictionary<string, IconMetadata> metadata)
        {
            var properties = iconsType.GetProperties(BindingFlags.Public | BindingFlags.Static);

            foreach (var property in properties)
            {
                // Obsolete properties are shims for names the provider retired; they
                // point at an icon already in the list.
                if (property.GetCustomAttribute<ObsoleteAttribute>() != null) { continue; }

                var value = property.GetValue(null);
                IconMetadata iconMetadata = null;
                metadata?.TryGetValue(property.Name, out iconMetadata);

                icons.Add(new ListIcon
                {
                    Name = property.Name,
                    IconType = (IIconType)value,
                    Metadata = iconMetadata
                });
            }
        }

        private void IconContainerResized(ResizeObserverEntry resizeObserverEntry)
        {
            iconContainerRect = resizeObserverEntry.ContentRect;
        }

        private void Search(ChangeEventArgs e)
        {
            searchText = e.Value?.ToString();
            searchDebounceTimer.Stop();
            searchDebounceTimer.Start();
        }

        public void Dispose()
        {
            searchDebounceTimer?.Dispose();
        }


        private void SearchIcons()
        {
            if (!filterProviders.Any())
            {
                filteredIcons.Clear();
                return;
            }

            IEnumerable<ListIcon> query;
            query = icons;

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                query = query.Where(x => x.Matches(searchText));
            }

            if (!string.IsNullOrWhiteSpace(category) && category != AllCategories)
            {
                query = query.Where(x => x.Metadata?.Category == category);
            }

            // Material Design icons are solid shapes, so MDIcon always reports
            // Filled: picking Outline leaves only the Tabler outline icons.
            if (style == FilledOnly)
            {
                query = query.Where(x => x.IconType.Filled);
            }
            else if (style == OutlineOnly)
            {
                query = query.Where(x => !x.IconType.Filled);
            }

            if (supportedProviders.Count != filterProviders.Count)
            {
                foreach (var filterProvider in filterProviders.Take(1))
                {
                    query = query.Where(e => e.IconType.Provider == filterProvider);
                }
            }
            filteredIcons = query.ToList();
        }

        private bool IsSelected(ListIcon icon) => selectedIcons.Contains(icon);

        private int GetRowCount()
        {
            var iconSize = size + 30;
            var width = iconContainerRect?.Width ?? 100;

            return (int)Math.Floor((width / iconSize));
        }

        private void SelectIcon(ListIcon icon)
        {
            if (IsSelected(icon))
            {
                selectedIcons.Remove(icon);
            }
            else
            {
                selectedIcons.Add(icon);
            }

        }

        private void ClearSelected()
        {
            selectedIcons = new List<ListIcon>();
        }

        private async Task CopyToClipboard()
        {
            var iconlist = "";
            foreach (var icon in selectedIcons)
            {
                iconlist += icon.DotNetProperty + Environment.NewLine;
            }

            await tabService.CopyToClipboard(iconlist);
            await toastService.AddToastAsync(new ToastModel { Title = $"{selectedIcons.Count} icons copied to clipboard", Options = new TabBlazor.ToastOptions { Delay = 2 } });
        }

    }

    public class ListIcon
    {
        public string Name { get; set; }
        public IIconType IconType { get; set; }

        /// <summary>Upstream name, category and tags, when the provider supplies them.</summary>
        public IconMetadata Metadata { get; set; }

        /// <summary>Matches the .NET name, and the upstream name, category and tags.</summary>
        public bool Matches(string term)
            => Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
               (Metadata?.Matches(term) ?? false);

        public string Tooltip
        {
            get
            {
                var tooltip = $"{Name} - {IconType.Provider}";

                if (Metadata == null) { return tooltip; }

                if (!string.IsNullOrWhiteSpace(Metadata.Category))
                {
                    tooltip += $"\n{Metadata.Category}";
                }

                if (Metadata.Tags.Count > 0)
                {
                    tooltip += $"\n{string.Join(", ", Metadata.Tags)}";
                }

                return tooltip;
            }
        }

        public string DotNetProperty
        {
            get
            {
                if (IconType.Filled)
                {
                    return $"public static IIconType {Name} => new {IconType.ClassName}(@\"{IconType?.Elements}\", true);";
                }
                

                return $"public static IIconType {Name} => new {IconType.ClassName}(@\"{IconType?.Elements}\");";
            }
        }
    }

}
