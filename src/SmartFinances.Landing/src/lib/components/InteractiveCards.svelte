<script lang="ts">
    import { onMount } from 'svelte';

    let cardsContainer: HTMLElement;

    function handleMouseMove(e: MouseEvent) {
        if (!cardsContainer) return;

        const cards = cardsContainer.getElementsByClassName('glow-card');
        for (let i = 0; i < cards.length; i++) {
            const card = cards[i] as HTMLElement;
            const rect = card.getBoundingClientRect();
            const x = e.clientX - rect.left;
            const y = e.clientY - rect.top;

            card.style.setProperty('--mouse-x', `${x}px`);
            card.style.setProperty('--mouse-y', `${y}px`);
        }
    }

    const cards = [
        { icon: "fa-duotone fa-brain-circuit", title: "Neural Ledger", desc: "AI-powered transaction enrichment that understands the context of every cent." },
        { icon: "fa-duotone fa-comment-question", title: "Financial Oracle", desc: "Natural language querying for your accounts. Ask, don't search." },
        { icon: "fa-duotone fa-link-horizontal", title: "Global Sync", desc: "Real-time connectivity to 12,000+ institutions via secure Plaid integration." },
        { icon: "fa-duotone fa-chart-line-up", title: "Adaptive Budgets", desc: "Budgets that learn from your spending habits and evolve with your life." },
        { icon: "fa-duotone fa-shield-check", title: "Bank-Grade Security", desc: "AES-256 encryption and read-only access ensure your data stays yours." },
        { icon: "fa-duotone fa-microchip-ai", title: "Predictive Insights", desc: "Anticipate upcoming expenses and cash flow bottlenecks before they happen." }
    ];
</script>

<!-- svelte-ignore a11y_no_static_element_interactions -->
<div
    bind:this={cardsContainer}
    on:mousemove={handleMouseMove}
    class="interactive-cards-group flex flex-wrap gap-4 w-full mx-auto justify-center"
>
    {#each cards as card}
        <div class="glow-card relative flex flex-col h-[200px] sm:h-[260px] w-full sm:w-[calc(50%-1rem)] lg:w-[calc(33.33%-1rem)] shrink-0 rounded-[10px] bg-white/10 cursor-pointer overflow-hidden">
            <div class="card-content absolute inset-[1px] bg-[#171717] rounded-[inherit] z-20 flex flex-col p-[10px]">
                <div class="card-image flex justify-center items-center h-[80px] sm:h-[140px] overflow-hidden">
                    <i class="{card.icon} text-5xl sm:text-[6em] opacity-25 text-[#f0f0f0]"></i>
                </div>
                <div class="card-info-wrapper flex grow items-center justify-start px-2.5 sm:px-5">
                    <div class="card-info flex items-start gap-2.5">
                        <i class="{card.icon} text-base sm:text-[1em] h-[20px] leading-[20px] text-[#f0f0f0]"></i>
                        <div class="card-info-title font-sans">
                            <h3 class="text-[#f0f0f0] text-[0.9em] sm:text-[1.1em] leading-[20px] font-normal m-0">{card.title}</h3>
                            <h4 class="text-white/50 text-[0.8em] sm:text-[0.85em] mt-1 sm:mt-2 font-normal m-0">{card.desc}</h4>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    {/each}
</div>

<style>
    .glow-card::before,
    .glow-card::after {
        content: "";
        position: absolute;
        inset: 0;
        border-radius: inherit;
        opacity: 0;
        transition: opacity 500ms;
        width: 100%;
        height: 100%;
    }

    .glow-card::before {
        background: radial-gradient(
            800px circle at var(--mouse-x, 0) var(--mouse-y, 0),
            rgba(255, 255, 255, 0.06),
            transparent 40%
        );
        z-index: 30;
    }

    .glow-card::after {
        background: radial-gradient(
            600px circle at var(--mouse-x, 0) var(--mouse-y, 0),
            rgba(255, 255, 255, 0.4),
            transparent 40%
        );
        z-index: 10;
    }

    .glow-card:hover::before {
        opacity: 1;
    }

    :global(.interactive-cards-group:hover) .glow-card::after {
        opacity: 1;
    }
</style>
