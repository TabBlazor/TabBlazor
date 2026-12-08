let popperLoadPromise = null;

function ensurePopper(scriptUrl) {
    if (window.Popper) return Promise.resolve(window.Popper);
    if (popperLoadPromise) return popperLoadPromise;

    popperLoadPromise = new Promise((resolve, reject) => {
        const existing = document.querySelector(`script[data-tabblazor-popper]`);
        if (existing) {
            existing.addEventListener('load', () => resolve(window.Popper));
            existing.addEventListener('error', () => reject(new Error('popper script failed')));
            return;
        }
        // Hide AMD loader (e.g. Monaco's RequireJS) so popper UMD picks the
        // browser-global branch and attaches to window.Popper.
        const savedDefine = window.define;
        const hasAmd = typeof savedDefine === 'function' && savedDefine.amd;
        if (hasAmd) {
            try { window.define = undefined; } catch (_) { }
        }
        const restoreDefine = () => {
            if (hasAmd) {
                try { window.define = savedDefine; } catch (_) { }
            }
        };
        const s = document.createElement('script');
        s.src = scriptUrl;
        s.async = true;
        s.setAttribute('data-tabblazor-popper', '');
        s.onload = () => {
            restoreDefine();
            if (window.Popper) resolve(window.Popper);
            else reject(new Error('popper loaded but window.Popper missing'));
        };
        s.onerror = () => {
            restoreDefine();
            reject(new Error('failed loading popper from ' + scriptUrl));
        };
        document.head.appendChild(s);
    });
    return popperLoadPromise;
}

export async function create(reference, popper, options, scriptUrl) {
    const lib = await ensurePopper(scriptUrl);

    const boundary = options.strategy === 'fixed' ? document.body : 'clippingParents';

    const popperOpts = {
        placement: options.placement,
        strategy: options.strategy,
        modifiers: [
            { name: 'offset', options: { offset: [0, options.offset || 0] } },
            { name: 'preventOverflow', options: { padding: 8, boundary } },
            { name: 'flip', options: { padding: 8, boundary } }
        ]
    };

    popper.style.zIndex = popper.style.zIndex || '1080';

    const instance = lib.createPopper(reference, popper, popperOpts);

    return {
        update: () => instance.update(),
        forceUpdate: () => instance.forceUpdate(),
        show: () => {
            popper.setAttribute('data-show', '');
            instance.update();
        },
        hide: () => {
            popper.removeAttribute('data-show');
        },
        setPlacement: (placement) => {
            instance.setOptions((opts) => ({ ...opts, placement }));
        },
        destroy: () => instance.destroy()
    };
}

// Fixed positioning without the Popper library, so menus inside a scroll box are not clipped.
export function createAnchored(reference, popper, options) {
    const [side, align] = options.placement.split('-');
    const offset = options.offset || 0;
    const padding = 8;

    const place = () => {
        const anchor = reference.getBoundingClientRect();
        const menu = popper.getBoundingClientRect();
        const viewportWidth = document.documentElement.clientWidth;
        const viewportHeight = document.documentElement.clientHeight;

        const below = anchor.bottom + offset;
        const above = anchor.top - offset - menu.height;
        const fitsBelow = below + menu.height <= viewportHeight - padding;
        const fitsAbove = above >= padding;
        const top = side === 'top' ? (fitsAbove || !fitsBelow ? above : below) : (fitsBelow || !fitsAbove ? below : above);

        const left = align === 'end' ? anchor.right - menu.width
            : align === 'start' ? anchor.left
            : anchor.left + (anchor.width - menu.width) / 2;

        popper.style.position = 'fixed';
        popper.style.top = `${Math.max(padding, top)}px`;
        popper.style.left = `${Math.max(padding, Math.min(left, viewportWidth - menu.width - padding))}px`;
    };

    popper.style.zIndex = popper.style.zIndex || '1080';
    const resizeObserver = new ResizeObserver(place);
    resizeObserver.observe(popper);
    window.addEventListener('scroll', place, true);
    window.addEventListener('resize', place);

    return {
        update: place,
        forceUpdate: place,
        show: () => {
            place();
            popper.setAttribute('data-show', '');
        },
        hide: () => popper.removeAttribute('data-show'),
        setPlacement: () => place(),
        destroy: () => {
            resizeObserver.disconnect();
            window.removeEventListener('scroll', place, true);
            window.removeEventListener('resize', place);
        }
    };
}
