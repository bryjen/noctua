const MIN_WIDTH = 200;
const MAX_WIDTH = 700;

let _dotNetRef = null;
let _handle = null;
let _startX = 0;
let _startWidth = 0;

function getCurrentWidth() {
    const raw = getComputedStyle(document.documentElement)
        .getPropertyValue('--debug-expanded')
        .trim();
    // Could be a rem value (e.g. "25rem") or a px value from a previous drag
    if (raw.endsWith('rem')) {
        return parseFloat(raw) * parseFloat(getComputedStyle(document.documentElement).fontSize);
    }
    return parseFloat(raw);
}

function setWidth(px) {
    const clamped = Math.min(Math.max(px, MIN_WIDTH), MAX_WIDTH);
    document.documentElement.style.setProperty('--debug-expanded', `${clamped}px`);
    document.documentElement.style.setProperty('--debug-offset-expanded', `${clamped}px`);
    return clamped;
}

function onMouseMove(e) {
    const delta = _startX - e.clientX;
    setWidth(_startWidth + delta);
}

async function onMouseUp(e) {
    document.removeEventListener('mousemove', onMouseMove);
    document.removeEventListener('mouseup', onMouseUp);
    document.body.style.userSelect = '';
    document.body.style.cursor = '';

    // Re-enable smooth transition
    document.documentElement.style.removeProperty('--panel-transition-duration');

    const delta = _startX - e.clientX;
    const finalWidth = setWidth(_startWidth + delta);

    if (_dotNetRef) {
        await _dotNetRef.invokeMethodAsync('OnResizeDone', finalWidth);
    }
}

function onMouseDown(e) {
    e.preventDefault();
    _startX = e.clientX;
    _startWidth = getCurrentWidth();

    // Suppress transition during drag so it tracks the cursor live
    document.documentElement.style.setProperty('--panel-transition-duration', '0ms');
    document.body.style.userSelect = 'none';
    document.body.style.cursor = 'col-resize';

    document.addEventListener('mousemove', onMouseMove);
    document.addEventListener('mouseup', onMouseUp);
}

export function initialize(dotNetRef, handleId) {
    _dotNetRef = dotNetRef;
    _handle = document.getElementById(handleId);
    if (_handle) {
        _handle.addEventListener('mousedown', onMouseDown);
    }
}

export function dispose() {
    if (_handle) {
        _handle.removeEventListener('mousedown', onMouseDown);
        _handle = null;
    }
    document.removeEventListener('mousemove', onMouseMove);
    document.removeEventListener('mouseup', onMouseUp);
    _dotNetRef = null;
}
