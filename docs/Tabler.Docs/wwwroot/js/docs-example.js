// Keeps the docs example page still while its content changes. This runs in the browser at the click and not from
// .NET after the render, because on Blazor Server the new content would show first and the page would move later.
document.addEventListener('click', event => {
    const main = document.getElementById('docs-main');
    if (!main) {
        return;
    }

    if (event.target.closest('.docs-examples a, .docs-pager a')) {
        const margin = parseFloat(getComputedStyle(main).scrollMarginTop);
        if (main.getBoundingClientRect().top < margin) {
            main.scrollIntoView({ behavior: 'instant' });
        }
        return;
    }

    // Shorter content below the tabs would make the page shorter, and the browser would scroll it up.
    const dock = event.target.closest('.docs-dock');
    if (dock) {
        dock.style.minHeight = `${window.innerHeight - dock.getBoundingClientRect().top}px`;
    }
}, true);
