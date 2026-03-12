<script lang="ts">
    import CanvasHero from '$lib/components/CanvasHero.svelte';
    import { Button } from '$lib/components/ui/button';
</script>

<svelte:head>
    <title>NOCTUA // HOME</title>
</svelte:head>

<div class="landing-page text-foreground bg-background">
    <!-- Top 75vh Hero Section -->
    <section class="hero-section">
        <CanvasHero>
            <div class="hero-actions flex gap-4 mt-16 mt-auto mb-16">
                <Button variant="outline" class="bg-background/80 backdrop-blur-sm border-border text-foreground hover:bg-muted font-mono h-12 px-8 rounded-full shadow-lg">
                    <span class="mr-2 text-primary">⚲</span> Sign Up
                </Button>
                <Button variant="outline" class="bg-background/80 backdrop-blur-sm border-border text-foreground hover:bg-muted font-mono h-12 px-8 rounded-full shadow-lg">
                    <span class="mr-2 text-secondary">⎋</span> Log In
                </Button>
                <Button variant="outline" class="bg-background/80 backdrop-blur-sm border-border text-foreground hover:bg-muted font-mono h-12 px-8 rounded-full shadow-lg">
                    <span class="mr-2 text-destructive">⌬</span> Explore
                </Button>
            </div>
        </CanvasHero>
    </section>

    <!-- Below the fold content -->
    <main class="max-w-5xl mx-auto px-6 py-24 font-mono space-y-32">
        <!-- About Section -->
        <section class="about-section max-w-4xl">
            <div class="flex items-center gap-3 mb-8">
                <span class="w-6 h-6 border-[1.5px] border-primary rounded-full flex items-center justify-center text-primary text-[10px] shrink-0">i</span>
                <h2 class="text-3xl font-bold tracking-tight">About</h2>
            </div>
            
            <div class="space-y-8 text-foreground/80 leading-relaxed text-lg">
                <p>
                    We're a <span class="text-primary underline decoration-primary/50 underline-offset-4">community-funded research</span> lab of 60 people known for building the most beautiful AI models in the world.
                </p>
                
                <p>
                    We believe that we are all midjourney: that we have a rich past behind us and an unimaginable future ahead &mdash; and the question we want to most help answer is: what do we want to become?
                </p>
            </div>
        </section>

        <!-- Projects Section -->
        <section class="projects-section max-w-4xl">
            <div class="flex items-center gap-3 mb-8">
                <span class="w-6 h-6 flex items-center justify-center text-primary text-lg shrink-0">⚙</span>
                <h2 class="text-3xl font-bold tracking-tight">Projects</h2>
            </div>
            
            <div class="space-y-8 text-foreground/80 leading-relaxed text-lg mb-12">
                <p>
                    Over the coming months, we're unveiling a wide range of ambitious projects under the themes of imagination, coordination, reflection, beauty, and human flourishing.
                </p>
                
                <p>
                    We hope our work will help tell stories of a humane future that we all want to be a part of, and convince you that we aren't at the end of time, or the beginning, but that we are all midjourney in a vast and great adventure.
                </p>
            </div>

            <!-- Project Grid Placeholders -->
            <div class="grid grid-cols-2 lg:grid-cols-4 gap-4">
                {#each Array(4) as _, i}
                    <div class="aspect-square rounded-xl border border-primary/20 bg-primary/5 flex items-center justify-center text-primary/30 text-4xl hover:bg-primary/10 hover:border-primary/40 transition-colors cursor-pointer">
                        ✦
                    </div>
                {/each}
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
