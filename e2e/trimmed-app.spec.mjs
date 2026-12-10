// Smoke test of TabBlazor in a Blazor WebAssembly app published with TrimMode=full: trimming must keep what the
// flag lookup, enum display names and the DataView inline editor read by reflection.
import { expect, test } from '@playwright/test';

const trimPort = Number(process.env.E2E_TRIM_PORT ?? 5331);

test('trimmed app renders flags, enum names and edits a row', async ({ page }) => {
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    page.on('console', message => { if (message.text().includes('Unhandled exception')) errors.push(message.text()); });

    await page.goto(`http://127.0.0.1:${trimPort}/`);

    await expect(page.locator('svg.flag rect')).toHaveCount(2);
    await expect(page.locator('tbody tr').nth(1)).toContainText('Sent to customer');

    await page.locator('tbody tr').nth(1).getByRole('button', { name: 'Edit' }).click();
    const row = page.locator('tr.dv-edit-row');
    await expect(row.locator('select option')).toHaveText(['Open', 'Sent to customer']);

    await row.getByLabel('Name').fill('');
    await row.locator('.dv-save').click();
    await expect(row.locator('.is-invalid')).not.toHaveCount(0);

    await row.getByLabel('Name').fill('Renamed');
    await row.locator('select').selectOption({ label: 'Open' });
    await row.locator('.dv-save').click();
    await expect(row).toHaveCount(0);
    await expect(page.locator('tbody tr').nth(1)).toContainText('Renamed');
    await expect(page.locator('tbody tr').nth(1)).toContainText('Open');

    expect(errors).toEqual([]);
});
