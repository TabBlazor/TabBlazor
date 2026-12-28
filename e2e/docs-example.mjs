// Helpers for the docs examples. A docs page shows one example at a time; ?example=<slug> in the URL selects it
// (see DocsExample.Slugify).

/** The slug the docs give an example, from its title. */
export function anchor(title) {
    return title
        .normalize('NFD')
        .replace(/[̀-ͯ]/g, '')
        .toLowerCase()
        .replace(/[^a-z0-9]+/g, '-')
        .replace(/^-+|-+$/g, '');
}

/** The docs example with the given title. */
export function section(page, title) {
    return page.getByRole('region', { name: title, exact: true });
}

/** Opens a docs page with the given example selected, and returns the example. */
export async function openExample(page, path, title) {
    await page.goto(`${path}?example=${anchor(title)}`);
    return section(page, title);
}
