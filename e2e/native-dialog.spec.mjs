// Smoke test of the browser side of native dialogs (UseNativeDialog) on the docs pages: Esc, stacking and focus.
import { expect, test } from '@playwright/test';
import { openExample as openDocsExample } from './docs-example.mjs';

async function openExample(page, path, title, options = []) {
    const example = await openDocsExample(page, path, title);
    await expect(async () => {
        const native = example.getByLabel('Native dialog');
        await native.check();
        await expect(native).toBeChecked({ timeout: 500 });
    }).toPass();
    for (const option of options) {
        await example.getByLabel(option).check();
    }
    return example;
}

test('Esc in a field closes the modal and focus returns to the opener', async ({ page }) => {
    const example = await openExample(page, '/docs/modals', 'Options', ['Close on Esc']);
    const opener = example.getByRole('button', { name: 'Show Modal' });
    await opener.click();

    const dialog = page.getByRole('dialog', { name: 'This is a Title' });
    await dialog.getByPlaceholder('Your report name').focus();
    await page.keyboard.press('Escape');

    await expect(dialog).toHaveCount(0);
    await expect(opener).toBeFocused();
});

test('Esc keeps the modal open when it does not close on Esc', async ({ page }) => {
    const example = await openExample(page, '/docs/modals', 'Options');
    await example.getByRole('button', { name: 'Show Modal' }).click();
    const name = page.getByRole('dialog').getByPlaceholder('Your report name');

    for (let i = 0; i < 4; i++) {
        await page.keyboard.press('Escape');
    }

    await name.fill('Still open');
    await expect(name).toHaveValue('Still open');
});

test('Esc closes stacked overlays one at a time', async ({ page }) => {
    const example = await openExample(page, '/docs/offcanvas', 'Opened from a modal');
    await example.getByRole('button', { name: 'Show modal' }).click();
    const modal = page.locator('dialog.modal');
    const panel = page.locator('dialog.offcanvas');
    await modal.getByRole('button', { name: /offcanvas/i }).click();
    await expect(panel).toBeVisible();

    await page.keyboard.press('Escape');
    await expect(panel).toHaveCount(0);
    await expect(modal).toBeVisible();

    await page.keyboard.press('Escape');
    await expect(modal).toHaveCount(0);
});

test('a click on the backdrop closes the panel and keeps the modal', async ({ page }) => {
    const example = await openExample(page, '/docs/offcanvas', 'Opened from a modal');
    await example.getByRole('button', { name: 'Show modal' }).click();
    await page.locator('dialog.modal').getByRole('button', { name: /offcanvas/i }).click();
    const panel = page.locator('dialog.offcanvas');
    await expect(panel).toBeVisible();

    // ClickOutside ignores clicks in the first half second.
    await page.waitForTimeout(600);
    await page.mouse.click(20, 300);

    await expect(panel).toHaveCount(0);
    await expect(page.locator('dialog.modal')).toBeVisible();
});

async function openModal(page) {
    const example = await openExample(page, '/docs/modals', 'Options', ['Close on Esc']);
    await example.getByRole('button', { name: 'Show Modal' }).click();
    const modal = page.locator('dialog.modal');
    await expect(modal).toBeVisible();
    return modal;
}

async function addToModal(modal, html) {
    await modal.locator('.modal-body').evaluate((body, content) => body.insertAdjacentHTML('beforeend', content), html);
}

test('Esc in a dialog of the app closes that dialog and keeps the modal', async ({ page }) => {
    const modal = await openModal(page);
    await addToModal(modal, '<dialog id="app-dialog"><input></dialog>');
    const appDialog = page.locator('#app-dialog');
    await appDialog.evaluate(dialog => dialog.showModal());

    await page.keyboard.press('Escape');
    await expect(appDialog).toBeHidden();
    await expect(modal).toBeVisible();

    await page.keyboard.press('Escape');
    await expect(modal).toHaveCount(0);
});

for (const attribute of ['popover', 'popover="auto"']) {
    test(`Esc closes an open <div ${attribute}> and keeps the modal`, async ({ page }) => {
        const modal = await openModal(page);
        await addToModal(modal, `<div ${attribute} id="app-popover">Menu</div>`);
        const popover = page.locator('#app-popover');
        await popover.evaluate(element => element.showPopover());

        await page.keyboard.press('Escape');
        await expect(popover).toBeHidden();
        await expect(modal).toBeVisible();

        await page.keyboard.press('Escape');
        await expect(modal).toHaveCount(0);
    });
}

test('Esc in content that handles it itself keeps the modal', async ({ page }) => {
    const modal = await openModal(page);
    await addToModal(modal, '<div data-handles-escape><input id="open-list"></div>');
    const input = page.locator('#open-list');
    await input.focus();

    await page.keyboard.press('Escape');
    // Blazor WebAssembly removes an open list while it handles the key.
    await input.evaluate(element => element.addEventListener('keydown', () => element.parentElement.remove()));
    await page.keyboard.press('Escape');
    await expect(input).toHaveCount(0);
    await expect(modal).toBeVisible();

    await page.keyboard.press('Escape');
    await expect(modal).toHaveCount(0);
});

for (const outer of ['<dialog popover="manual">', '<div data-handles-escape>']) {
    test(`Esc closes a modal inside ${outer}`, async ({ page }) => {
        await openExample(page, '/docs/modals', 'Options');
        await page.evaluate(html => {
            document.body.insertAdjacentHTML('beforeend', html);
            const parent = document.body.lastElementChild;
            if (parent.popover) {
                parent.showPopover();
            }
            const modal = parent.appendChild(document.createElement('dialog'));
            window.cancels = 0;
            modal.addEventListener('cancel', () => window.cancels++);
            window.tabBlazor.showDialog(modal, 'test', true);
        }, outer);

        await page.keyboard.press('Escape');

        expect(await page.evaluate(() => window.cancels)).toBe(1);
    });
}

test('Esc in a Markdown table is handled by the editor only the first time', async ({ page }) => {
    const example = await openDocsExample(page, '/docs/forms/markdown-editors', 'Basic');
    const textarea = example.locator('textarea');
    await expect(example.locator('.markdown-editor-toolbar button').first()).toBeEnabled();
    await page.evaluate(() => {
        window.handled = [];
        window.addEventListener('keydown', event => window.handled.push(event.defaultPrevented));
    });

    await textarea.fill('| a | b |\n|---|---|\n| 1 | 2 |');
    await textarea.press('Escape');
    await textarea.press('Escape');
    await textarea.fill('No table');
    await textarea.press('Escape');

    expect(await page.evaluate(() => window.handled)).toEqual([true, false, false]);
});

test('fixed content such as a toast stays on the screen when a long modal scrolls', async ({ page }) => {
    const modal = await openModal(page);
    await modal.evaluate(dialog => {
        dialog.querySelector('.modal-dialog').classList.remove('modal-dialog-scrollable');
        dialog.querySelector('.modal-body').insertAdjacentHTML('beforeend', '<div style="height: 3000px"></div>');
        dialog.insertAdjacentHTML('beforeend', '<div id="fixed" style="position: fixed; top: 0">Saved</div>');
        dialog.scrollTo(0, 2000);
    });

    expect(await modal.evaluate(dialog => dialog.scrollTop)).toBe(2000);
    await expect.poll(async () => (await page.locator('#fixed').boundingBox()).y).toBe(0);
});

test('the edit popup of a DataView closes', async ({ page }) => {
    const example = await openDocsExample(page, '/docs/data-views', 'Editing');
    const popup = example.getByRole('button', { name: 'Popup' });
    await expect(async () => {
        await popup.click();
        await expect(popup).toHaveClass(/active/, { timeout: 500 });
    }).toPass();
    await example.locator('tbody tr').first().getByRole('button').first().click();
    const modal = page.locator('.modal');

    await modal.getByRole('button', { name: 'Close' }).click();

    await expect(modal).toHaveCount(0);
});
