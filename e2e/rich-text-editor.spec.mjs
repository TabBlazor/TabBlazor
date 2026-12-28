// Smoke test of RichTextEditor's browser side (TipTap glue) on the docs page: typing and value sync, a toolbar
// command, paste with a data: image (uploaded, never stored inline), mentions, and a clean dispose.
import { expect, test } from '@playwright/test';
import { openExample } from './docs-example.mjs';

const page_ = '/docs/forms/rich-text-editors';

/** The editor in the docs example with the given title. */
async function example(page, title) {
    const editor = (await openExample(page, page_, title)).locator('.rich-text-editor').first();
    // Interactive once TipTap has mounted.
    await expect(editor.locator('.ProseMirror')).toBeVisible();
    return editor;
}

test.beforeEach(async ({ page }) => {
    const errors = [];
    page.on('pageerror', error => errors.push(error.message));
    page.on('console', message => {
        if (message.type() === 'error' && !message.text().includes('Failed to load resource')) {
            errors.push(message.text());
        }
    });
    page.errors = errors;
});

test.afterEach(async ({ page }) => {
    expect(page.errors).toEqual([]);
});

test('typing reaches .NET after the debounce', async ({ page }) => {
    const editor = await example(page, 'Basic');
    const prose = editor.locator('.ProseMirror');
    await prose.click();
    await page.keyboard.press('ControlOrMeta+End');
    await page.keyboard.press('Enter');
    await page.keyboard.type('Typed by Playwright');

    await expect(editor.locator('input.rich-text-editor-value')).toHaveValue(/<p>Typed by Playwright<\/p>/);
    await expect(page.locator('pre').filter({ hasText: 'Typed by Playwright' }).first()).toBeVisible();
});

test('toolbar bolds the selection and shows the button pressed', async ({ page }) => {
    const editor = await example(page, 'Basic');
    const prose = editor.locator('.ProseMirror');
    await prose.click();
    await page.keyboard.press('ControlOrMeta+End');
    await page.keyboard.press('Enter');
    await page.keyboard.type('make me bold');
    await page.keyboard.press('Shift+Home');

    const bold = editor.locator('[data-rt-command="toggleBold"]');
    await bold.click();

    await expect(prose.locator('strong', { hasText: 'make me bold' })).toBeVisible();
    await expect(bold).toHaveAttribute('aria-pressed', 'true');
    await expect(editor.locator('input.rich-text-editor-value')).toHaveValue(/<strong>make me bold<\/strong>/);
});

test('a pasted data: image is uploaded instead of stored inline', async ({ page }) => {
    const editor = await example(page, 'Images and files');
    const prose = editor.locator('.ProseMirror');
    await prose.click();
    await page.keyboard.press('ControlOrMeta+End');

    await prose.evaluate(element => {
        const png = 'iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==';
        const data = new DataTransfer();
        data.setData('text/html', `<p>From Word</p><img src="data:image/png;base64,${png}">`);
        data.setData('text/plain', 'From Word');
        element.dispatchEvent(new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true }));
    });

    // The text is pasted at once; the image arrives through UploadFile (the docs demo returns a data URL).
    await expect(prose.getByText('From Word')).toBeVisible();
    await expect(prose.locator('img[alt="pasted-image-1"]')).toBeVisible({ timeout: 15_000 });
    await expect(editor.locator('.rich-text-upload-placeholder')).toHaveCount(0);
});

test('mentions search .NET and store the id', async ({ page }) => {
    const editor = await example(page, 'Mentions');
    const prose = editor.locator('.ProseMirror');
    await prose.click();
    await page.keyboard.press('ControlOrMeta+End');
    await page.keyboard.type(' @ann');

    const option = page.locator('.rich-text-mention-menu [role="option"]', { hasText: 'Anna Svensson' });
    await expect(option).toBeVisible();
    await page.keyboard.press('Enter');

    await expect(prose.locator('span[data-type="mention"][data-id="1"]')).toBeVisible();
    await expect(page.getByText(/Mentioned ids: 2, 1/)).toBeVisible();
});

test('markdown value loads as rich text and saves as markdown', async ({ page }) => {
    const editor = await example(page, 'Markdown value');
    const prose = editor.locator('.ProseMirror');
    await expect(prose.locator('table')).toBeVisible();
    await expect(prose.locator('li[data-checked="true"]')).toHaveCount(1);
    await expect(editor.locator('[data-rt-command="toggleUnderline"]')).toHaveCount(0);

    await prose.locator('h2').click();
    await page.keyboard.press('End');
    await page.keyboard.type(' now');
    await page.keyboard.press('Shift+Home');
    await editor.locator('[data-rt-command="toggleItalic"]').click();

    await expect(editor.locator('input.rich-text-editor-value')).toHaveValue(/^## \*Stored as markdown now\*\n/);
});

test('markdown escapes block markers that start a paragraph, so it loads back as a paragraph (#315)', async ({ page }) => {
    const prose = (await example(page, 'Markdown value')).locator('.ProseMirror');
    const roundTrip = await prose.evaluate(element => {
        const editor = element.editor;
        const save = content => {
            editor.commands.setContent({ type: 'doc', content });
            return editor.getMarkdown().replace(/\s+$/, '');
        };
        const paragraphs = ['- first item', '1. not a list', '# not a heading', '> not a quote', '*not italic*', 'a | b'].map(text => {
            const markdown = save([{ type: 'paragraph', content: [{ type: 'text', text }] }]);
            editor.commands.setContent(markdown, { contentType: 'markdown' });
            const loaded = editor.getJSON().content[0];
            return [markdown, loaded.type, loaded.content?.[0]?.text === text];
        });
        const p = (...content) => ({ type: 'paragraph', content });
        const text = value => ({ type: 'text', text: value });
        const br = { type: 'hardBreak' };
        const sameAfterReload = [
            [p(text('+ plus'))], [p(text('1) paren'))], [p(text('---'))], [p(text('- - -'))], [p(text('    indented'))],
            [p(text('\ttab'))], [p(text('a'), br, text('- b'))], [p(text('Total'), br, text('==='))],
            [p(text('Total'), br, text('--'))], [p(text('a | b'), br, text('--- | ---'))],
            [{ type: 'bulletList', content: [{ type: 'listItem', content: [p(text('- nested'))] }] }]
        ].filter(content => {
            save(content);
            const before = JSON.stringify(editor.getJSON());
            editor.commands.setContent(editor.getMarkdown(), { contentType: 'markdown' });
            return JSON.stringify(editor.getJSON()) !== before;
        }).map(content => JSON.stringify(content));
        const blocks = save([
            { type: 'heading', attrs: { level: 1 }, content: [{ type: 'text', text: 'Heading' }] },
            { type: 'bulletList', content: [{ type: 'listItem', content: [{ type: 'paragraph', content: [{ type: 'text', text: 'item' }] }] }] }
        ]);
        return { paragraphs, sameAfterReload, blocks };
    });

    expect(roundTrip.paragraphs).toEqual([
        ['\\- first item', 'paragraph', true],
        ['1\\. not a list', 'paragraph', true],
        ['\\# not a heading', 'paragraph', true],
        ['&gt; not a quote', 'paragraph', true],
        ['\\*not italic\\*', 'paragraph', true],
        ['a | b', 'paragraph', true]
    ]);
    expect(roundTrip.sameAfterReload).toEqual([]);
    expect(roundTrip.blocks).toBe('# Heading\n\n- item');
});

test('leaving the page disposes the editors cleanly', async ({ page }) => {
    await example(page, 'Basic');
    // Client-side navigation, so the components are disposed rather than the page unloaded.
    await page.evaluate(() => window.Blazor.navigateTo('/docs/forms/markdown-editors'));
    await expect(page.locator('.markdown-editor').first()).toBeVisible();
});
