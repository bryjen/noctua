<script lang="ts">
    import CanvasHero from '$lib/components/CanvasHero.svelte';
    import HeroButton from '$lib/components/HeroButton.svelte';
    import MainNavbar from '$lib/components/MainNavbar.svelte';
    import InteractiveCards from '$lib/components/InteractiveCards.svelte';
    import { base } from '$app/paths';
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

<div class="landing-page">
    <MainNavbar class={isHeaderVisible ? "translate-y-0 opacity-100" : "-translate-y-full opacity-0 pointer-events-none"} />

    <!-- Top 75vh Hero Section -->
    <section class="hero-section" bind:this={heroSection}>
        <CanvasHero>
            <div class="hero-actions flex flex-col sm:flex-row gap-4 mt-auto mb-16 px-6 sm:px-0">
                <HeroButton 
                    icon="⚲" 
                    label="Sign Up" 
                    variant="primary"
                    onClick={() => window.location.href = 'https://noctua.bryjen.net'} 
                />
                <HeroButton 
                    icon="⎋" 
                    label="Log In" 
                    variant="secondary"
                    onClick={() => window.location.href = 'https://noctua.bryjen.net'} 
                />
                <HeroButton 
                    icon="⌬" 
                    label="Explore Demo" 
                    variant="destructive"
                    onClick={() => window.location.href = 'https://noctua.bryjen.net'} 
                />
            </div>
        </CanvasHero>
    </section>

    <!-- Below the fold content -->
    <main class="max-w-7xl mx-auto px-6 py-16 font-mono space-y-16">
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
        height: 80dvh; /* Use dvh for better mobile support */
        width: 100%;
        position: relative;
        border-bottom: 1px solid var(--border);
    }
</style>
