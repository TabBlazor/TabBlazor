import { expect, test } from '@playwright/test';
import { trimAppPublished } from './playwright.config.mjs';

const trimPort = Number(process.env.E2E_TRIM_PORT ?? 5331);

test.skip(!trimAppPublished, 'TabBlazor.TrimTest is not published');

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

    const prose = page.locator('.rich-text-editor .ProseMirror');
    await prose.click();
    await page.keyboard.press('ControlOrMeta+End');
    await page.keyboard.type(' @ann');
    await page.locator('.rich-text-mention-menu [role="option"]', { hasText: 'Anna Svensson' }).click();
    await expect(page.locator('.notes-value')).toContainText('data-id="1"');

    const markdown = page.locator('.markdown-editor');
    await markdown.locator('textarea').click();
    await page.keyboard.press('ControlOrMeta+End');
    await markdown.locator('[data-md-table-button]').click();
    await markdown.locator('[data-md-open-table-editor]').click();
    const cell = page.locator('input[data-md-row="1"][data-md-column="0"]');
    await expect(cell).toHaveValue('1');
    await cell.fill('Changed');
    await page.locator('[data-md-table-save]').click();
    await expect(page.locator('.markdown-value')).toContainText('Changed');

    expect(errors).toEqual([]);
});
