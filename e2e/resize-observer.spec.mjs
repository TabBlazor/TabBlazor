// Browser side of ResizeObserver on its docs page: it reports sizes, and stops when the component leaves the page.
import { expect, test } from '@playwright/test';

test('reports a new width and makes no call after the component is gone', async ({ page }) => {
    const problems = [];
    page.on('pageerror', error => problems.push(error.message));
    page.on('console', message => message.type() === 'error' && problems.push(message.text()));
    await page.goto('/docs/helpers/resize-observer');
    const width = page.getByRole('heading', { name: /^Width is/ });
    await expect(width).toBeVisible();
    const before = await width.textContent();

    await page.setViewportSize({ width: 700, height: 700 });
    await expect(width).not.toHaveText(before);

    await page.setViewportSize({ width: 1280, height: 720 });
    problems.length = 0;
    await page.evaluate(() => window.Blazor.navigateTo('/docs/forms/item-selects'));
    await expect(width).toHaveCount(0);
    await page.waitForTimeout(500);

    expect(problems).toEqual([]);
});
