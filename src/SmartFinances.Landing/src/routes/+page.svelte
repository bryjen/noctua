<script lang="ts">
    import CanvasHero from '$lib/components/CanvasHero.svelte';
    import { Button } from '$lib/components/ui/button';
    import StickyHeader from '$lib/components/StickyHeader.svelte';
    import InteractiveCards from '$lib/components/InteractiveCards.svelte';
    import { onMount, onDestroy } from 'svelte';

    let isHeaderVisible = false;
    let heroSection: HTMLElement;
    let observer: IntersectionObserver;

    onMount(() => {
        if (!heroSection) return;

        observer = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                const isPast = !entry.isIntersecting && entry.boundingClientRect.bottom < 0;
                isHeaderVisible = isPast;
            });
        }, {
            threshold: 0
        });

        observer.observe(heroSection);
    });

    onDestroy(() => {
        if (observer) {
            observer.disconnect();
        }
    });
</script>

<svelte:head>
    <title>NOCTUA // HOME</title>
</svelte:head>

<div class="landing-page text-foreground bg-background">
    <StickyHeader isVisible={isHeaderVisible} />

    <!-- Top 75vh Hero Section -->
    <section class="hero-section" bind:this={heroSection}>
        <CanvasHero>
            <div class="hero-actions flex gap-4 mt-16 mt-auto mb-16">
                <Button variant="outline" 
                    class="bg-background/80 backdrop-blur-sm border-border text-foreground hover:bg-muted font-mono h-12 px-8 rounded-full shadow-lg"
                    onclick={() => window.location.href = 'https://noctua-demo.bryjen.net'}>
                    <span class="mr-2 text-primary">⚲</span> Sign Up
                </Button>
                <Button variant="outline" 
                    class="bg-background/80 backdrop-blur-sm border-border text-foreground hover:bg-muted font-mono h-12 px-8 rounded-full shadow-lg"
                    onclick={() => window.location.href = 'https://noctua-demo.bryjen.net'}>
                    <span class="mr-2 text-secondary">⎋</span> Log In
                </Button>
                <Button variant="outline" 
                    class="bg-background/80 backdrop-blur-sm border-border text-foreground hover:bg-muted font-mono h-12 px-8 rounded-full shadow-lg"
                    onclick={() => window.location.href = 'https://noctua-demo.bryjen.net'}>
                    <span class="mr-2 text-destructive">⌬</span> Explore Demo
                </Button>
            </div>
        </CanvasHero>
    </section>

    <!-- Below the fold content -->
    <main class="max-w-7xl mx-auto px-6 py-16 font-mono space-y-162">
        <!-- About Section -->
        <section class="about-section max-w-5xl">
            <div class="flex items-center gap-3 mb-8">
                <span class="w-6 h-6 border-[1.5px] border-primary rounded-full flex items-center justify-center text-primary text-[10px] shrink-0">i</span>
                <h2 class="text-3xl font-bold tracking-tight">Intelligence</h2>
            </div>
            
            <div class="space-y-8 text-foreground/80 leading-relaxed text-lg">
                <p>
                    Most finance apps are mirrors of the past. <span class="text-primary underline decoration-primary/50 underline-offset-4">Noctua</span> is a compass for the future.
                </p>
                
                <p>
                    By combining bank-grade security with the latest in Large Language Models, we turn the noise of your bank statements into a clear, actionable conversation. We believe your data shouldn't just be tracked &mdash; it should be understood.
                </p>
            </div>
        </section>

        <!-- Projects Section -->
        <section class="projects-section max-w-7xl">
            <div class="flex items-center gap-3 mb-8">
                <span class="w-6 h-6 flex items-center justify-center text-primary text-lg shrink-0">⚙</span>
                <h2 class="text-3xl font-bold tracking-tight">The Ecosystem</h2>
            </div>
            
            <div class="space-y-8 text-foreground/80 leading-relaxed text-lg mb-12 max-w-4xl">
                <p>
                    Powered by semantic kernel technology and real-time Plaid integration, our suite of tools represents the next generation of financial management.
                </p>
            </div>

            <!-- Glow Cards from extracted component -->
            <div class="mt-8">
                <InteractiveCards />
            </div>
        </section>
    </main>
</div>

<style>
    .landing-page {
        min-height: 100vh;
        width: 100%;
        display: flex;
        flex-direction: column;
    }

    .hero-section {
        height: 80vh;
        width: 100%;
        position: relative;
        border-bottom: 1px solid var(--border);
    }
    
    .about-section {
        min-height: 50vh;
    }
</style>
