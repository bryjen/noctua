<script lang="ts">
    import MainNavbar from '$lib/components/MainNavbar.svelte';
    import { base } from '$app/paths';

    let isHeaderVisible = true;
</script>

<svelte:head>
    <title>NOCTUA // AI AUGMENTED ANALYSIS</title>
</svelte:head>

<div class="feature-page min-h-screen bg-background text-foreground selection:bg-primary/30">
    <MainNavbar class="translate-y-0 opacity-100" />

    <main class="pt-32 pb-20 px-6 max-w-7xl mx-auto space-y-24">
        <!-- Hero Section -->
        <section class="space-y-6 max-w-3xl">
            <div class="inline-flex items-center gap-2 px-3 py-1 rounded-full border border-white/10 bg-white/5 text-[10px] font-bold uppercase tracking-widest text-primary">
                <span class="w-1.5 h-1.5 rounded-full bg-primary animate-pulse"></span>
                Advanced Intelligence
            </div>
            <h1 class="text-5xl md:text-7xl font-bold tracking-tight leading-[1.1]">
                AI Augmented <span class="text-transparent bg-clip-text bg-gradient-to-r from-primary to-primary/40">Analysis</span>.
            </h1>
            <p class="text-xl text-muted-foreground leading-relaxed font-mono">
                Engage with your data. Our AI doesn't just show you numbers; it explains them, predicts them, and helps you optimize them through natural language.
            </p>
        </section>

        <!-- Feature Showcase -->
        <section class="space-y-16">
            <div class="grid grid-cols-1 lg:grid-cols-2 gap-12 items-center">
                <div class="space-y-6">
                    <h3 class="text-3xl font-bold">Natural Language Querying</h3>
                    <p class="text-muted-foreground text-lg leading-relaxed">
                        "How much did I spend on coffee in the last 3 months?" or "Can I afford a $2000 vacation in July?" Just ask. Our Financial Oracle understands context and provides immediate, data-backed answers.
                    </p>
                </div>
                <div class="aspect-video bg-white/5 rounded-2xl border border-white/10 flex items-center justify-center relative overflow-hidden group">
                    <div class="absolute inset-0 bg-gradient-to-tr from-primary/10 to-transparent"></div>
                    <div class="p-6 bg-background/80 backdrop-blur-md rounded-xl border border-white/5 max-w-xs shadow-2xl transform group-hover:scale-105 transition-transform">
                        <p class="text-xs text-muted-foreground mb-2">You</p>
                        <p class="text-sm">What's my biggest unnecessary expense this month?</p>
                        <div class="mt-4 pt-4 border-t border-white/5">
                            <p class="text-xs text-primary mb-2">Noctua AI</p>
                            <p class="text-sm">You've spent $142 on overlapping streaming services. You could save $84/mo by consolidating...</p>
                        </div>
                    </div>
                </div>
            </div>

            <div class="grid grid-cols-1 lg:grid-cols-2 gap-12 items-center lg:flex-row-reverse">
                <div class="lg:order-2 space-y-6">
                    <h3 class="text-3xl font-bold">Automated Anomaly Detection</h3>
                    <p class="text-muted-foreground text-lg leading-relaxed">
                        Noctua learns your "normal." When an unusual bill arrives or a subscription price jumps, you'll be the first to know. We find the leaks so you can plug them.
                    </p>
                </div>
                <div class="lg:order-1 aspect-video bg-white/5 rounded-2xl border border-white/10 flex items-center justify-center relative overflow-hidden group">
                    <div class="absolute inset-0 bg-gradient-to-bl from-secondary/10 to-transparent"></div>
                    <div class="flex flex-col gap-3 w-3/4">
                        <div class="h-2 bg-white/10 rounded-full w-full"></div>
                        <div class="h-2 bg-white/10 rounded-full w-5/6"></div>
                        <div class="h-2 bg-primary/40 rounded-full w-4/6 animate-pulse"></div>
                        <div class="h-2 bg-white/10 rounded-full w-full"></div>
                    </div>
                </div>
            </div>
        </section>

        <!-- CTA Section -->
        <section class="py-20 rounded-3xl bg-gradient-to-b from-primary/10 to-transparent border border-white/5 flex flex-col items-center text-center space-y-8">
            <h2 class="text-3xl font-bold max-w-xl">Experience the future of personal finance.</h2>
            <a 
                href="https://noctua.bryjen.net" 
                class="px-8 py-3 bg-primary text-primary-foreground font-bold rounded-lg hover:opacity-90 transition-opacity"
            >
                Launch Oracle
            </a>
        </section>
    </main>
</div>

<style>
    :global(html) {
        scroll-behavior: smooth;
    }
</style>
