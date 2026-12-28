// The docs pages show one example at a time: the list, the URL and the pager select it.
import { expect, test } from '@playwright/test';
import { openExample, section } from './docs-example.mjs';

for (const path of ['/docs/alerts', '/docs/utilities/colors', '/docs/data-views']) {
    test(`each link in the example list of ${path} opens its example`, async ({ page }) => {
        await page.goto(path);
        const links = page.locator('.docs-examples a');
        await expect(page.locator('.docs-examples a[aria-current]')).toHaveCount(1);

        for (const link of await links.all()) {
            const title = (await link.textContent()).trim();
            await link.click();
            await expect(section(page, title)).toBeVisible();
            await expect(link).toHaveAttribute('aria-current', 'true');
            await expect(page.locator('.docs-section')).toHaveCount(1);
            await expect(page.locator('.docs-examples a[aria-current]')).toHaveCount(1);
        }
    });
}

test('an old #fragment link opens the example, and the back button returns to it', async ({ page }) => {
    await page.goto('/docs/buttons#sizes');
    await expect(section(page, 'Sizes')).toBeVisible();

    await page.locator('.docs-examples a', { hasText: 'Shape' }).click();
    await expect(section(page, 'Shape')).toBeVisible();

    await page.goBack();
    await expect(section(page, 'Sizes')).toBeVisible();
});

test('an example that writes its state to the URL stays open', async ({ page }) => {
    const example = await openExample(page, '/docs/data-views', 'URL state');
    await expect(async () => {
        await example.getByPlaceholder('Search').fill('ada');
        await expect(page).toHaveURL(/shipments\.q=ada/, { timeout: 2000 });
    }).toPass();

    await expect(example).toBeVisible();
    await expect(page).toHaveURL(/example=url-state/);
});

test.describe('on a phone', () => {
    test.use({ viewport: { width: 390, height: 844 } });

    test('the pager opens the next example at its start', async ({ page }) => {
        await page.goto('/docs/buttons');
        const next = page.locator('.docs-pager [rel=next]');
        await expect(async () => {
            await page.evaluate(() => window.scrollTo(0, document.body.scrollHeight));
            await next.click();
            await expect(section(page, 'Colors')).toBeVisible({ timeout: 1000 });
        }).toPass();

        await expect(page.getByRole('heading', { name: 'Colors' })).toBeInViewport();
        await expect(page.locator('.docs-examples a[aria-current]')).toBeInViewport();
    });

    test('the tab row and the code tabs stay where they are when the content changes', async ({ page }) => {
        await openExample(page, '/docs/buttons', 'Button List');
        const top = locator => locator.evaluate(element => Math.round(element.getBoundingClientRect().top));
        const tabRow = page.locator('.docs-examples');
        const codeTabs = page.locator('.docs-dock-bar');
        const tab = name => page.getByRole('button', { name, exact: true });
        await expect(async () => {
            await tab('Component API').click();
            await expect(page.locator('.docs-api')).toBeVisible({ timeout: 1000 });
        }).toPass();
        await codeTabs.evaluate(element => window.scrollBy(0, element.getBoundingClientRect().top - 60));
        const codeTabsTop = await top(codeTabs);

        await tab('Razor').click();
        await expect(page.locator('.highlight')).toBeVisible();
        expect(await top(codeTabs)).toBe(codeTabsTop);

        for (const title of ['Behavior', 'Shape', 'Sizes']) {
            await page.locator('.docs-pager [rel=prev]').click();
            await expect(section(page, title)).toBeVisible();
            expect(await top(tabRow)).toBe(0);
        }
    });

    test('an open menu is not cut off by the preview', async ({ page }) => {
        const example = await openExample(page, '/docs/dropdowns', 'Basic Setup');
        const menu = example.locator('.dropdown-menu');
        await expect(async () => {
            await example.getByRole('button', { name: 'Click me' }).click();
            await expect(menu).toBeVisible({ timeout: 1000 });
        }).toPass();

        await expect(example.locator('.docs-stage')).toHaveCSS('overflow-y', 'visible');
    });
});
