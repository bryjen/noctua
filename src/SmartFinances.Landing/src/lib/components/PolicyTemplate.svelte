<script lang="ts">
    import StickyHeader from '$lib/components/StickyHeader.svelte';
    import { onMount } from 'svelte';
    import { base } from '$app/paths';

    interface Section {
        id: string;
        label: string;
    }

    export let title: string;
    export let updatedDate: string;
    export let version: string = "1.0";
    export let htmlContent: string;
    export let breadcrumbs: { label: string, href?: string }[] = [];

    let sections: Section[] = [];
    let activeSection = '';

    onMount(() => {
        // Extract sections from rendered HTML
        const parser = new DOMParser();
        const doc = parser.parseFromString(htmlContent, 'text/html');
        const headings = doc.querySelectorAll('h2');
        
        sections = Array.from(headings).map((h, i) => {
            const id = h.id || `section-${i}`;
            // If the heading doesn't have an ID, we'll need to inject it into the real DOM later
            // or better yet, make sure the rendered HTML has IDs.
            return {
                id,
                label: h.textContent || `Section ${i + 1}`
            };
        });

        if (sections.length > 0) activeSection = sections[0].id;

        const observer = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (entry.isIntersecting && entry.intersectionRatio >= 0.5) {
                    activeSection = entry.target.id;
                }
            });
        }, { 
            threshold: [0, 0.5, 1], 
            rootMargin: '-10% 0px -70% 0px' 
        });

        // We need to wait for the HTML to be rendered in the DOM
        setTimeout(() => {
            sections.forEach(s => {
                const el = document.getElementById(s.id);
                if (el) observer.observe(el);
            });
        }, 100);

        return () => observer.disconnect();
    });
</script>

<svelte:head>
    <title>NOCTUA // {title.toUpperCase()}</title>
</svelte:head>

<div class="policy-page min-h-screen bg-background text-foreground selection:bg-primary/20 font-mono">
    <StickyHeader isVisible={true} />

    <main class="max-w-7xl mx-auto px-6 pt-32 pb-24">
        <div class="flex flex-col lg:flex-row gap-16">
            
            <!-- Sidebar -->
            {#if sections.length > 0}
                <aside class="lg:w-64 shrink-0 hidden lg:block">
                    <nav class="sticky top-32 space-y-1">
                        <div class="text-[10px] uppercase tracking-widest text-muted-foreground mb-4 font-bold">Contents</div>
                        {#each sections as section}
                            <a 
                                href="#{section.id}" 
                                class="block py-2 text-sm transition-all border-l-2 pl-4 {activeSection === section.id ? 'border-primary text-primary font-bold' : 'border-border text-foreground/40 hover:text-foreground hover:border-foreground/30'}"
                            >
                                {section.label}
                            </a>
                        {/each}
                        
                        <div class="mt-12 pt-12 border-t border-border">
                            <a href="{base}/legal" class="text-xs text-muted-foreground hover:text-primary transition-colors flex items-center gap-2">
                                 <span>←</span> Back to Legal
                            </a>
                        </div>
                    </nav>
                </aside>
            {/if}

            <!-- Content Area -->
            <div class="flex-1 max-w-3xl">
                <!-- Breadcrumbs -->
                {#if breadcrumbs.length > 0}
                    <nav class="flex items-center gap-2 text-[10px] uppercase tracking-widest text-muted-foreground mb-8">
                        {#each breadcrumbs as crumb, i}
                            {#if crumb.href}
                                <a href={crumb.href} class="hover:text-primary transition-colors">{crumb.label}</a>
                            {:else}
                                <span class="text-foreground">{crumb.label}</span>
                            {/if}
                            {#if i < breadcrumbs.length - 1}
                                <span>/</span>
                            {/if}
                        {/each}
                    </nav>
                {/if}

                <header class="mb-16 space-y-4">
                    <h1 class="text-5xl font-bold tracking-tighter">{title}</h1>
                    <div class="flex items-center gap-4 text-xs text-muted-foreground">
                        <span>Version {version}</span>
                        <span class="w-1 h-1 bg-border rounded-full"></span>
                        <span>Effective {updatedDate}</span>
                    </div>
                </header>

                <div class="policy-content space-y-12 text-foreground/70 leading-relaxed text-sm">
                    {@html htmlContent}
                </div>

                <footer class="mt-24 text-[10px] text-muted-foreground uppercase tracking-widest">
                    Last Modified: {updatedDate} • © 2026 Noctua
                </footer>
            </div>
        </div>
    </main>
</div>

<style>
    @reference "../../app.css";

    :global(html) {
        scroll-behavior: smooth;
    }

    .policy-page {
        background-image: 
            radial-gradient(circle at 0% 0%, oklch(0.7414 0.0738 84.5946 / 0.02) 0%, transparent 50%);
    }

    .policy-content :global(h2) {
        @apply text-xl font-bold text-foreground mt-24 mb-6 scroll-mt-32;
    }

    .policy-content :global(p) {
        @apply mb-4;
    }

    .policy-content :global(ul) {
        @apply list-disc list-inside space-y-2 ml-4 mb-4;
    }

    .policy-content :global(strong) {
        @apply text-foreground font-bold;
    }

    .policy-content :global(a) {
        @apply text-primary underline underline-offset-4 decoration-primary/30 hover:decoration-primary transition-all;
    }
    
    .policy-content :global(h1) {
        @apply hidden; /* We handle the H1 in the header above */
    }
</style>
