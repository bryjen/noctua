<script lang="ts">
	// Routing properly supported for https://bryjen.net/noctua/ via svelte.config.js base path
	import '../app.css';
	import { base } from '$app/paths';
	let { children } = $props();
</script>

<div class="min-h-screen flex flex-col bg-background text-foreground">
	<div class="flex-grow">
		{@render children()}
	</div>

	<footer class="max-w-7xl w-full mx-auto px-6 py-12 font-mono flex flex-col md:flex-row justify-between items-center gap-8 text-[10px] text-muted-foreground uppercase tracking-widest border-t border-border mt-16">
		<div class="flex gap-12">
			<span>© 2026 NOCTUA</span>
			<a href="{base}/legal" class="hover:text-primary transition-colors">Legal Hub</a>
			<a href="{base}/privacy" class="hover:text-primary transition-colors">Privacy</a>
		</div>
		<div class="flex gap-8">
			<span class="text-secondary select-none">●</span>
			<span>SYSTEM STATUS: OPERATIONAL</span>
		</div>
	</footer>
</div>

<style>
	:global(body) {
		margin: 0;
		padding: 0;
		overflow-x: hidden;
	}
</style>
