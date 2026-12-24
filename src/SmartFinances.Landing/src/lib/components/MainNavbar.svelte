<script lang="ts">
	import * as NavigationMenu from "$lib/components/ui/navigation-menu";
	import { Button } from "$lib/components/ui/button";
	import { base } from "$app/paths";
	import { cn } from "$lib/utils";

	let { class: className } = $props<{ class?: string }>();

	interface NavigationItem {
		label: string;
		title: string;
		description: string;
		href: string;
	}

	const productFeatures: NavigationItem[] = [
		{
			label: "Analysis",
			title: "Detailed Financial Insight",
			description: "Deep dive into your spending patterns with granular categorization and trend analysis.",
			href: `${base}/detailed-financial-insight`
		},
		{
			label: "Intelligence",
			title: "AI Augmented Analysis",
			description: "Leverage advanced LLMs to uncover hidden insights and receive personalized financial recommendations.",
			href: `${base}/ai-augmented-analysis`
		}
	];
</script>

<header class={cn("fixed top-0 left-0 w-full z-50 border-b border-white/5 bg-background/60 backdrop-blur-xl transition-all duration-300", className)}>
	<div class="max-w-7xl mx-auto px-6 h-14 flex items-center justify-between">
		<div class="flex items-center gap-8">
			<!-- Logo -->
			<a href='./' class="flex items-center gap-2 group">
				<div class="w-6 h-6 bg-contain bg-no-repeat" style="background-image: url('./favicon.svg')"></div>
				<span class="font-bold tracking-tight text-foreground/90 group-hover:text-foreground transition-colors uppercase text-sm">Noctua</span>
			</a>

			<!-- Navigation -->
			<NavigationMenu.Root class="hidden md:flex ml-4">
				<NavigationMenu.List class="flex gap-1">
					<NavigationMenu.Item>
						<NavigationMenu.Trigger 
							class="px-3 py-1.5 text-sm font-medium text-muted-foreground hover:text-foreground transition-all rounded-md data-[state=open]:text-foreground data-[state=open]:bg-white/5"
						>
							Product
						</NavigationMenu.Trigger>
						<NavigationMenu.Content class="md:w-auto">
							<div class="grid grid-cols-3 gap-x-12 gap-y-8 p-8 w-[840px]">
								{#each productFeatures as feature}
									<a 
										href={feature.href} 
										class="group block space-y-1.5 p-2 -m-2 rounded-xl hover:bg-white/5 transition-colors"
									>
										<span class="text-[10px] font-bold text-muted-foreground/60 uppercase tracking-widest block">
											{feature.label}
										</span>
										<div>
											<div class="text-sm font-semibold text-foreground/90 group-hover:text-primary transition-colors">
												{feature.title}
											</div>
											<p class="text-[11px] text-muted-foreground leading-relaxed mt-0.5">
												{feature.description}
											</p>
										</div>
									</a>
								{/each}
							</div>
						</NavigationMenu.Content>
					</NavigationMenu.Item>
				</NavigationMenu.List>
			</NavigationMenu.Root>
		</div>

		<!-- Right Side Actions -->
		<div class="flex items-center gap-4">
			<a 
				href="https://noctua.bryjen.net" 
				class="text-sm font-medium text-muted-foreground hover:text-foreground transition-colors"
			>
				Log in
			</a>
			<Button 
				variant="outline"
				class="text-white hover:bg-white/90 hover:text-primary border-transparent text-xs font-bold px-4 h-8 rounded-md shadow-sm transition-all"
				onclick={() => window.location.href = 'https://noctua.bryjen.net'}
			>
				Sign up
			</Button>
		</div>
	</div>
</header>

<style>
    /* Premium transition for the viewport */
    :global(.navigation-menu-viewport) {
        transform-origin: top center;
        animation: enter 200ms ease-out;
    }

    @keyframes enter {
        from {
            opacity: 0;
            transform: translateY(-10px) scale(0.98);
        }
        to {
            opacity: 1;
            transform: translateY(0) scale(1);
        }
    }
</style>
