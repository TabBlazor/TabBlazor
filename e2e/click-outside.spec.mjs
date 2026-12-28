// Browser side of ClickOutside, through an ItemSelect on the docs pages.
import { expect, test } from '@playwright/test';
import { openExample } from './docs-example.mjs';

test('a click outside closes the list each time it opens', async ({ page }) => {
    const example = await openExample(page, '/docs/forms/item-selects', 'Basic');
    const items = example.locator('a.dropdown-item');

    for (let i = 0; i < 2; i++) {
        await expect(async () => {
            await example.locator('.form-select').first().click();
            await expect(items.first()).toBeVisible({ timeout: 1000 });
        }).toPass();
        // The handler ignores clicks in the first half second after it is registered.
        await page.waitForTimeout(600);
        await example.click({ position: { x: 2, y: 2 } });
        await expect(items).toHaveCount(0);
    }
});
