<script lang="ts">
    import { onMount } from 'svelte';

    let canvas: HTMLCanvasElement;
    
    // Canvas context and buffer
    let ctx: CanvasRenderingContext2D;
    let buffer: HTMLCanvasElement;
    let bCtx: CanvasRenderingContext2D;

    // --- CONFIGURATION PARAMETERS ---
    const CONFIG = {
        chars: "$@B%8&WM#*oahkbdpqwmZO0QLCJUYXzcvunxrjft/\\|()1{}[]?-_+~<>i!lI;:,\"^`'. ".split(""),
        symbols: [
            { text: "$", scale: 0.725 },
            { text: "noc", scale: 0.4 },
            { text: "tua", scale: 0.4 },
            { text: "£", scale: 0.725 },
        ],
        fontSize: 7,
        particleCount: 5000,
        minSpeed: 0.02,
        maxSpeed: 0.07, // original was random * 0.05 + 0.02
        transitionFrames: 175,
        spotlightRadius: 450,
        spotlightIntensity: 1.15,
        parallaxMultiplier: 0.3, // Controls how intensely the symbol "leans" with the mouse
        gridParallaxMultiplier: -0.02 // Controls how the physical terminal grid shifts (null space and background)
    };
    // --------------------------------
    
    let width: number, height: number, cols: number, rows: number;
    let particles: Array<any> = [];
    let frame = 0;
    let currentSymbolIndex = 0;
    let animationFrameId: number;

    const mouse = { x: -1000, y: -1000 };
    
    const handleMouseMove = (e: MouseEvent) => {
        mouse.x = e.clientX;
        mouse.y = e.clientY;
    };

    function resize() {
        if (!canvas || !buffer) return;
        width = canvas.width = window.innerWidth;
        height = canvas.height = window.innerHeight;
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

    function updateTransition() {
        if (frame % CONFIG.transitionFrames === 0 && bCtx) {
            const points = getSymbolPoints(CONFIG.symbols[currentSymbolIndex]);
            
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
            currentSymbolIndex = (currentSymbolIndex + 1) % CONFIG.symbols.length;
        }

        let offsetX = 0;
        let offsetY = 0;
        
        if (mouse.x > -1000) {
            const centerX = window.innerWidth / 2;
            const centerY = window.innerHeight / 2;
            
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
        
        if (mouse.x > -1000) {
            const centerX = window.innerWidth / 2;
            const centerY = window.innerHeight / 2;
            gridOffsetX = (mouse.x - centerX) * CONFIG.gridParallaxMultiplier;
            gridOffsetY = (mouse.y - centerY) * CONFIG.gridParallaxMultiplier;
        }

        // Color batching dictionary to minimize expensive ctx.fillStyle changes
        const batches: Record<string, Array<{char: string, x: number, y: number}>> = {};
        
        function addDrawCall(color: string, char: string, x: number, y: number) {
            if (!batches[color]) batches[color] = [];
            batches[color].push({char, x, y});
        }

        const maxSpotlightDist = CONFIG.spotlightRadius * CONFIG.spotlightIntensity; // Bounding box trick

        // Calculate all positions and group them
        for (let y = 0; y < rows; y++) {
            for (let x = 0; x < cols; x++) {
                const r = densityMap[y * cols + x];
                
                const drawX = x * CONFIG.fontSize + gridOffsetX;
                const drawY = y * CONFIG.fontSize + gridOffsetY;
                
                let spotlight = 0;
                // Fast bounding box check to skip heavy Math.hypot() if way outside mouse zone
                if (Math.abs(drawX - mouse.x) < maxSpotlightDist && Math.abs(drawY - mouse.y) < maxSpotlightDist) {
                    const dist = Math.hypot(drawX - mouse.x, drawY - mouse.y);
                    spotlight = Math.max(0, CONFIG.spotlightIntensity - dist / CONFIG.spotlightRadius);
                }

                if (r > 0 || spotlight > 0.1) {
                    let charIdx = Math.floor((Math.min(r, 255) / 255) * (CONFIG.chars.length - 1));
                    if (r === 0) charIdx = CONFIG.chars.length - 2;

                    const char = CONFIG.chars[charIdx];
                    
                    // Quantize the alpha to 2 decimals so we can cleanly group similar colored pixels
                    const alphaValue = Math.min(1, (r/255) + spotlight).toFixed(2);
                    const baseColor = `rgba(255, 255, 255, ${alphaValue})`;
                    
                    if (r > 100) {
                        // Chromatic aberration batching
                        addDrawCall('rgba(255, 50, 50, 0.3)', char, drawX - 1, drawY);
                        addDrawCall('rgba(50, 50, 255, 0.3)', char, drawX + 1, drawY);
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

    onMount(() => {
        // Only run logic on client-side
        ctx = canvas.getContext('2d', { alpha: false }) as CanvasRenderingContext2D;
        buffer = document.createElement('canvas');
        bCtx = buffer.getContext('2d') as CanvasRenderingContext2D;

        window.addEventListener('resize', resize);
        window.addEventListener('mousemove', handleMouseMove);

        resize();
        loop();

        return () => {
            window.removeEventListener('resize', resize);
            window.removeEventListener('mousemove', handleMouseMove);
            if (animationFrameId) cancelAnimationFrame(animationFrameId);
        };
    });
</script>

<svelte:head>
    <title>NOCTUA // PARTICLE_TRANSITION</title>
</svelte:head>

<div class="crt-overlay"></div>
<div class="grain"></div>
<canvas bind:this={canvas} id="asciiCanvas"></canvas>

<style>
    :global(body) { 
        margin: 0; 
        background: #000; 
        overflow: hidden; 
        color: #fff; 
        font-family: monospace; 
    }

    canvas { 
        position: absolute; 
        inset: 0; 
        width: 100vw;
        height: 100vh;
        z-index: 1;
    }

    .crt-overlay {
        position: fixed; 
        inset: 0; 
        pointer-events: none; 
        z-index: 10;
        background: linear-gradient(rgba(18, 16, 16, 0) 50%, rgba(0, 0, 0, 0.2) 50%),
                    linear-gradient(90deg, rgba(255, 0, 0, 0.04), rgba(0, 255, 0, 0.01), rgba(0, 0, 255, 0.04));
        background-size: 100% 3px, 3px 100%;
    }

    .grain {
        position: fixed; 
        inset: 0; 
        z-index: 11; 
        opacity: 0.12; 
        pointer-events: none;
        background-image: url("data:image/svg+xml,%3Csvg viewBox='0 0 200 200' xmlns='http://www.w3.org/2000/svg'%3E%3Cfilter id='n'%3E%3CfeTurbulence type='fractalNoise' baseFrequency='0.8' numOctaves='3'/%3E%3C/filter%3E%3Crect width='100%25' height='100%25' filter='url(%23n)'/%3E%3C/svg%3E");
    }
</style>
