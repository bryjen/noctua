<script lang="ts">
    import MainNavbar from '$lib/components/MainNavbar.svelte';
    import { onMount } from 'svelte';
    import { base } from '$app/paths';

    let isHeaderVisible = true;
</script>

<svelte:head>
    <title>NOCTUA // DETAILED FINANCIAL INSIGHT</title>
</svelte:head>

<div class="feature-page min-h-screen bg-background text-foreground selection:bg-primary/30">
    <MainNavbar class="translate-y-0 opacity-100" />

    <main class="pt-32 pb-20 px-6 max-w-7xl mx-auto space-y-24">
        <!-- Hero Section -->
        <section class="space-y-6 max-w-3xl">
            <div class="inline-flex items-center gap-2 px-3 py-1 rounded-full border border-white/10 bg-white/5 text-[10px] font-bold uppercase tracking-widest text-primary">
                <span class="w-1.5 h-1.5 rounded-full bg-primary animate-pulse"></span>
                Core Feature
            </div>
            <h1 class="text-5xl md:text-7xl font-bold tracking-tight leading-[1.1]">
                Detailed <span class="text-transparent bg-clip-text bg-gradient-to-r from-primary to-primary/40">Financial</span> Insight.
            </h1>
            <p class="text-xl text-muted-foreground leading-relaxed font-mono">
                Stop guessing where your money goes. Noctua's granular categorization engine breaks down every transaction, providing a crystalline view of your financial landscape.
            </p>
        </section>

        <!-- Grid Section -->
        <section class="grid grid-cols-1 md:grid-cols-2 gap-8">
            <div class="p-8 rounded-2xl border border-white/5 bg-white/2 hover:bg-white/[0.04] transition-all group">
                <div class="w-12 h-12 rounded-xl bg-primary/10 flex items-center justify-center mb-6 group-hover:scale-110 transition-transform">
                    <span class="text-2xl text-primary">📊</span>
                </div>
                <h3 class="text-2xl font-bold mb-4">Granular Categorization</h3>
                <p class="text-muted-foreground leading-relaxed">
                    Our system goes beyond simple labels. We analyze merchant metadata, location context, and historical patterns to categorize transactions with 99% accuracy.
                </p>
            </div>

            <div class="p-8 rounded-2xl border border-white/5 bg-white/2 hover:bg-white/[0.04] transition-all group">
                <div class="w-12 h-12 rounded-xl bg-primary/10 flex items-center justify-center mb-6 group-hover:scale-110 transition-transform">
                    <span class="text-2xl text-primary">📈</span>
                </div>
                <h3 class="text-2xl font-bold mb-4">Trend Analysis</h3>
                <p class="text-muted-foreground leading-relaxed">
                    Visualize your spending over time with interactive charts. Identify seasonal spikes, subscription creep, and opportunities for optimization.
                </p>
            </div>

            <div class="p-8 rounded-2xl border border-white/5 bg-white/2 hover:bg-white/[0.04] transition-all group">
                <div class="w-12 h-12 rounded-xl bg-primary/10 flex items-center justify-center mb-6 group-hover:scale-110 transition-transform">
                    <span class="text-2xl text-primary">🔄</span>
                </div>
                <h3 class="text-2xl font-bold mb-4">Historical Comparisons</h3>
                <p class="text-muted-foreground leading-relaxed">
                    Compare your current month against historical averages or specific time periods. Understand if you're truly saving or just shifting expenses.
                </p>
            </div>

            <div class="p-8 rounded-2xl border border-white/5 bg-white/2 hover:bg-white/[0.04] transition-all group">
                <div class="w-12 h-12 rounded-xl bg-primary/10 flex items-center justify-center mb-6 group-hover:scale-110 transition-transform">
                    <span class="text-2xl text-primary">🔒</span>
                </div>
                <h3 class="text-2xl font-bold mb-4">Private & Secure</h3>
                <p class="text-muted-foreground leading-relaxed">
                    Your financial data is processed with bank-grade encryption. We provide insights without ever compromising your privacy.
                </p>
            </div>
        </section>

        <!-- CTA Section -->
        <section class="py-20 rounded-3xl bg-gradient-to-b from-white/5 to-transparent border border-white/5 flex flex-col items-center text-center space-y-8">
            <h2 class="text-3xl font-bold max-w-xl">Ready to master your finances?</h2>
            <a 
                href="https://noctua.bryjen.net" 
                class="px-8 py-3 bg-primary text-primary-foreground font-bold rounded-lg hover:opacity-90 transition-opacity"
            >
                Get Started Now
            </a>
        </section>
    </main>
</div>

<style>
    :global(html) {
        scroll-behavior: smooth;
    }
</style>
