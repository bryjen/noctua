let canvas, container, ctx, buffer, bCtx;
let width, height, cols, rows;
let particles = [];
let frame = 0;
let currentSymbolIndex = 0;
let animationFrameId;
let mouse = { x: -1000, y: -1000, active: false };
let currentSpotlightIntensity = 0;
let framesUntilNext = 0;

const CONFIG = {
    chars: "$@B%8&WM#*oahkbdpqwmZO0QLCJUYXzcvunxrjft/\\|()1{}[]?-_+~<>i!lI;:,\"^`'. ".split(""),
    symbols: [
        { text: "£", scale: 0.725, frames: 100 },
        { text: "noctua", scale: 0.25, frames: 350 },
        { text: "🏛️", scale: 0.5, frames: 350 },
        { text: "$", scale: 0.725, frames: 100 },
    ],
    fontSize: 7,
    particleCount: 5_000,
    minSpeed: 0.02,
    maxSpeed: 0.07,
    defaultTransitionFrames: 175,
    spotlightRadius: 750,
    spotlightIntensity: 0.95,
    parallaxMultiplier: 0.1,
    gridParallaxMultiplier: -0.02
};

export function init(canvasElement, containerElement) {
    canvas = canvasElement;
    container = containerElement;
    ctx = canvas.getContext('2d', { alpha: false });
    buffer = document.createElement('canvas');
    bCtx = buffer.getContext('2d');

    const resizeObserver = new ResizeObserver(() => resize());
    resizeObserver.observe(container);
    container.__resizeObserver = resizeObserver;

    resize();
    loop();
}

function resize() {
    if (!canvas || !buffer || !container) return;
    width = canvas.width = container.clientWidth;
    height = canvas.height = container.clientHeight;
    cols = Math.ceil(width / CONFIG.fontSize);
    rows = Math.ceil(height / CONFIG.fontSize);
    buffer.width = cols;
    buffer.height = rows;
    initParticles();
}

function initParticles() {
    particles = [];
    for (let i = 0; i < CONFIG.particleCount; i++) {
        particles.push({
            x: Math.random() * cols,
            y: Math.random() * rows,
            baseDestX: Math.random() * cols,
            baseDestY: Math.random() * rows,
            destX: Math.random() * cols,
            destY: Math.random() * rows,
            active: false,
            v: Math.random() * (CONFIG.maxSpeed - CONFIG.minSpeed) + CONFIG.minSpeed
        });
    }
}

function getSymbolPoints(symbolDef) {
    if (!bCtx) return [];
    bCtx.fillStyle = 'black';
    bCtx.fillRect(0, 0, cols, rows);
    bCtx.fillStyle = 'white';
    bCtx.font = `bold ${Math.floor(rows * symbolDef.scale)}px serif`;
    bCtx.textAlign = 'center';
    bCtx.textBaseline = 'middle';
    bCtx.fillText(symbolDef.text, cols / 2, rows / 2);

    const data = bCtx.getImageData(0, 0, cols, rows).data;
    const points = [];
    for (let y = 0; y < rows; y += 1) {
        for (let x = 0; x < cols; x += 1) {
            if (data[(y * cols + x) * 4] > 128) {
                points.push({ x, y });
            }
        }
    }
    return points;
}

function updateTransition() {
    if (framesUntilNext <= 0 && bCtx) {
        const currentSymbol = CONFIG.symbols[currentSymbolIndex];
        const points = getSymbolPoints(currentSymbol);

        particles.forEach((p, i) => {
            if (i < points.length) {
                p.baseDestX = points[i].x;
                p.baseDestY = points[i].y;
                p.active = true;
            } else {
                p.baseDestX = Math.random() * cols;
                p.baseDestY = Math.random() * rows;
                p.active = false;
            }
        });

        framesUntilNext = currentSymbol.frames || CONFIG.defaultTransitionFrames;
        currentSymbolIndex = (currentSymbolIndex + 1) % CONFIG.symbols.length;
    }

    framesUntilNext--;

    let offsetX = 0;
    let offsetY = 0;

    if (mouse.x > -1000) {
        const centerX = width / 2;
        const centerY = height / 2;
        offsetX = ((mouse.x - centerX) / CONFIG.fontSize) * CONFIG.parallaxMultiplier;
        offsetY = ((mouse.y - centerY) / CONFIG.fontSize) * CONFIG.parallaxMultiplier;
    }

    particles.forEach(p => {
        p.destX = p.baseDestX + offsetX;
        p.destY = p.baseDestY + offsetY;
        p.x += (p.destX - p.x) * p.v;
        p.y += (p.destY - p.y) * p.v;
    });
}

function render() {
    if (!ctx) return;
    ctx.fillStyle = '#000';
    ctx.fillRect(0, 0, width, height);
    ctx.font = `${CONFIG.fontSize}px monospace`;

    const densityMap = new Array(rows * cols).fill(0);

    particles.forEach(p => {
        const x = Math.floor(p.x);
        const y = Math.floor(p.y);
        if (x >= 0 && x < cols && y >= 0 && y < rows) {
            densityMap[y * cols + x] += p.active ? 255 : 40;
        }
    });

    let gridOffsetX = 0;
    let gridOffsetY = 0;

    if (!mouse.active && mouse.x !== -1000) {
        mouse.x += ((width / 2) - mouse.x) * 0.05;
        mouse.y += ((height / 2) - mouse.y) * 0.05;
    }

    if (mouse.x > -1000) {
        const centerX = width / 2;
        const centerY = height / 2;
        gridOffsetX = (mouse.x - centerX) * CONFIG.gridParallaxMultiplier;
        gridOffsetY = (mouse.y - centerY) * CONFIG.gridParallaxMultiplier;
    }

    const targetIntensity = mouse.active ? CONFIG.spotlightIntensity : 0;
    currentSpotlightIntensity += (targetIntensity - currentSpotlightIntensity) * 0.1;

    const batches = {};

    function addDrawCall(color, char, x, y) {
        if (!batches[color]) batches[color] = [];
        batches[color].push({ char, x, y });
    }

    const maxSpotlightDist = CONFIG.spotlightRadius * currentSpotlightIntensity;

    for (let y = 0; y < rows; y++) {
        for (let x = 0; x < cols; x++) {
            const r = densityMap[y * cols + x];
            const drawX = x * CONFIG.fontSize + gridOffsetX;
            const drawY = y * CONFIG.fontSize + gridOffsetY;

            let spotlight = 0;
            if (currentSpotlightIntensity > 0.01 && Math.abs(drawX - mouse.x) < maxSpotlightDist && Math.abs(drawY - mouse.y) < maxSpotlightDist) {
                const dist = Math.hypot(drawX - mouse.x, drawY - mouse.y);
                spotlight = Math.max(0, currentSpotlightIntensity - dist / CONFIG.spotlightRadius);
            }

            if (r > 0 || spotlight > 0.1) {
                let charIdx = Math.floor((Math.min(r, 255) / 255) * (CONFIG.chars.length - 1));
                if (r === 0) charIdx = CONFIG.chars.length - 2;

                const char = CONFIG.chars[charIdx];
                const alphaValue = Math.min(1, (r / 255) + spotlight).toFixed(2);
                const baseColor = `rgba(255, 255, 255, ${alphaValue})`;

                if (r > 100) {
                    addDrawCall(`rgba(255, 50, 50, 0.3)`, char, drawX - 1, drawY);
                    addDrawCall(`rgba(50, 50, 255, 0.3)`, char, drawX + 1, drawY);
                }
                addDrawCall(baseColor, char, drawX, drawY);
            }
        }
    }

    for (const color in batches) {
        ctx.fillStyle = color;
        const batch = batches[color];
        for (let i = 0; i < batch.length; i++) {
            ctx.fillText(batch[i].char, batch[i].x, batch[i].y);
        }
    }
}

function loop() {
    updateTransition();
    render();
    animationFrameId = requestAnimationFrame(loop);
}

export function handleMouseMove(clientX, clientY) {
    if (!container) return;
    const rect = container.getBoundingClientRect();
    mouse.x = clientX - rect.left;
    mouse.y = clientY - rect.top;
    mouse.active = true;
}

export function handleMouseLeave() {
    mouse.active = false;
}

export function dispose() {
    if (animationFrameId) cancelAnimationFrame(animationFrameId);
    if (container && container.__resizeObserver) {
        container.__resizeObserver.disconnect();
    }
}
