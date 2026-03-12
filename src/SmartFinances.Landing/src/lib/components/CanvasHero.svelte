<script lang="ts">
    import { onMount } from 'svelte';

    let canvas: HTMLCanvasElement;
    let container: HTMLDivElement;
    
    // Canvas context and buffer
    let ctx: CanvasRenderingContext2D;
    let buffer: HTMLCanvasElement;
    let bCtx: CanvasRenderingContext2D;

    // --- CONFIGURATION PARAMETERS ---
    const CONFIG = {
        chars: "$@B%8&WM#*oahkbdpqwmZO0QLCJUYXzcvunxrjft/\\|()1{}[]?-_+~<>i!lI;:,\"^`'. ".split(""),
        symbols: [
            { text: "$", scale: 0.725, frames: 100 },
            { text: "noctua", scale: 0.375, frames: 350 },
            { text: "£", scale: 0.725, frames: 100 },
        ],
        fontSize: 6,
        particleCount: 7_500,
        minSpeed: 0.02,
        maxSpeed: 0.07, // original was random * 0.05 + 0.02
        defaultTransitionFrames: 175,
        spotlightRadius: 750,
        spotlightIntensity: 0.95,
        parallaxMultiplier: 0.3, // Controls how intensely the symbol "leans" with the mouse
        gridParallaxMultiplier: -0.02 // Controls how the physical terminal grid shifts (null space and background)
    };
    // --------------------------------
    
    let width: number, height: number, cols: number, rows: number;
    let particles: Array<any> = [];
    let frame = 0;
    let currentSymbolIndex = 0;
    let animationFrameId: number;

    const mouse = { x: -1000, y: -1000, active: false };
    let currentSpotlightIntensity = 0;
    
    const handleMouseMove = (e: MouseEvent) => {
        if (!container) return;
        const rect = container.getBoundingClientRect();
        mouse.x = e.clientX - rect.left;
        mouse.y = e.clientY - rect.top;
        mouse.active = true;
    };
    
    const handleMouseLeave = () => {
        mouse.active = false;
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

    function getSymbolPoints(symbolDef: { text: string, scale: number }) {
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
                    points.push({x, y});
                }
            }
        }
        return points;
    }

    let framesUntilNext = 0;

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
            
            // Set frames until next transition based on the symbol's preference or default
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
            // Gently glide the mouse back to center when inactive so parallax fades nicely
            mouse.x += ((width / 2) - mouse.x) * 0.05;
            mouse.y += ((height / 2) - mouse.y) * 0.05;
        }
        
        if (mouse.x > -1000) {
            const centerX = width / 2;
            const centerY = height / 2;
            gridOffsetX = (mouse.x - centerX) * CONFIG.gridParallaxMultiplier;
            gridOffsetY = (mouse.y - centerY) * CONFIG.gridParallaxMultiplier;
        }

        // Smoothly fade spotlight intensity
        const targetIntensity = mouse.active ? CONFIG.spotlightIntensity : 0;
        currentSpotlightIntensity += (targetIntensity - currentSpotlightIntensity) * 0.1;

        // Color batching dictionary to minimize expensive ctx.fillStyle changes
        const batches: Record<string, Array<{char: string, x: number, y: number}>> = {};
        
        function addDrawCall(color: string, char: string, x: number, y: number) {
            if (!batches[color]) batches[color] = [];
            batches[color].push({char, x, y});
        }

        const maxSpotlightDist = CONFIG.spotlightRadius * currentSpotlightIntensity; // Bounding box trick

        // Calculate all positions and group them
        for (let y = 0; y < rows; y++) {
            for (let x = 0; x < cols; x++) {
                const r = densityMap[y * cols + x];
                
                const drawX = x * CONFIG.fontSize + gridOffsetX;
                const drawY = y * CONFIG.fontSize + gridOffsetY;
                
                let spotlight = 0;
                // Fast bounding box check to skip heavy Math.hypot() if way outside mouse zone
                if (currentSpotlightIntensity > 0.01 && Math.abs(drawX - mouse.x) < maxSpotlightDist && Math.abs(drawY - mouse.y) < maxSpotlightDist) {
                    const dist = Math.hypot(drawX - mouse.x, drawY - mouse.y);
                    spotlight = Math.max(0, currentSpotlightIntensity - dist / CONFIG.spotlightRadius);
                }

                if (r > 0 || spotlight > 0.1) {
                    let charIdx = Math.floor((Math.min(r, 255) / 255) * (CONFIG.chars.length - 1));
                    if (r === 0) charIdx = CONFIG.chars.length - 2;

                    const char = CONFIG.chars[charIdx];
                    
                    // Quantize the alpha to 2 decimals so we can cleanly group similar colored pixels
                    const alphaValue = Math.min(1, (r/255) + spotlight).toFixed(2);
                    const baseColor = `rgba(255, 255, 255, ${alphaValue})`;
                    
                    if (r > 100) {
                        // Original chromatic aberration batching
                        addDrawCall(`rgba(255, 50, 50, 0.3)`, char, drawX - 1, drawY);
                        addDrawCall(`rgba(50, 50, 255, 0.3)`, char, drawX + 1, drawY);
                    }
                    
                    addDrawCall(baseColor, char, drawX, drawY);
                }
            }
        }

        // Execute all draw calls efficiently directly on the canvas
        for (const color in batches) {
            ctx.fillStyle = color;
            const batch = batches[color];
            for (let i = 0; i < batch.length; i++) {
                ctx.fillText(batch[i].char, batch[i].x, batch[i].y);
            }
        }
    }

    function loop() {
        frame++;
        updateTransition();
        render();
        animationFrameId = requestAnimationFrame(loop);
    }

    let resizeObserver: ResizeObserver;

    onMount(() => {
        if (!container || !canvas) return;
        
        // Only run logic on client-side
        ctx = canvas.getContext('2d', { alpha: false }) as CanvasRenderingContext2D;
        buffer = document.createElement('canvas');
        bCtx = buffer.getContext('2d') as CanvasRenderingContext2D;

        resizeObserver = new ResizeObserver(() => resize());
        resizeObserver.observe(container);

        resize();
        loop();

        return () => {
            if (resizeObserver) resizeObserver.disconnect();
            if (animationFrameId) cancelAnimationFrame(animationFrameId);
        };
    });
</script>

<div class="canvas-hero-container" bind:this={container} on:mousemove={handleMouseMove} on:mouseleave={handleMouseLeave} role="region" aria-label="Interactive Terminal Background">
    <div class="crt-overlay"></div>
    <div class="grain"></div>
    <canvas bind:this={canvas} id="asciiCanvas"></canvas>
    
    <div class="hero-content">
        <slot></slot>
    </div>
</div>

<style>
    .canvas-hero-container {
        position: relative;
        width: 100%;
        height: 100%;
        background: #000;
        overflow: hidden;
        color: #fff;
        font-family: monospace;
    }

    canvas { 
        position: absolute; 
        inset: 0; 
        width: 100%;
        height: 100%;
        z-index: 1;
    }

    .hero-content {
        position: absolute;
        inset: 0;
        z-index: 20;
        display: flex;
        flex-direction: column;
        align-items: center;
        justify-content: center;
        pointer-events: none; /* Let clicks pass through to canvas if needed, or handle in slot */
    }
    
    /* Make slotted content interactive again */
    :global(.hero-content > *) {
        pointer-events: auto;
    }

    .crt-overlay {
        position: absolute; 
        inset: 0; 
        pointer-events: none; 
        z-index: 10;
        background: linear-gradient(rgba(18, 16, 16, 0) 50%, rgba(0, 0, 0, 0.2) 50%),
                    linear-gradient(90deg, rgba(255, 0, 0, 0.04), rgba(0, 255, 0, 0.01), rgba(0, 0, 255, 0.04));
        background-size: 100% 3px, 3px 100%;
    }

    .grain {
        position: absolute; 
        inset: 0; 
        z-index: 11; 
        opacity: 0.12; 
        pointer-events: none;
        background-image: url("data:image/svg+xml,%3Csvg viewBox='0 0 200 200' xmlns='http://www.w3.org/2000/svg'%3E%3Cfilter id='n'%3E%3CfeTurbulence type='fractalNoise' baseFrequency='0.8' numOctaves='3'/%3E%3C/filter%3E%3Crect width='100%25' height='100%25' filter='url(%23n)'/%3E%3C/svg%3E");
    }
</style>
