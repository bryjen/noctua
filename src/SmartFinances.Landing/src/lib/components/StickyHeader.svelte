<script lang="ts">
    import { Button } from '$lib/components/ui/button';
    import { base } from '$app/paths';

    export let isVisible: boolean = false;
</script>

<header 
    class="fixed top-0 left-0 w-full z-50 bg-background/80 backdrop-blur-md border-b border-border transition-all duration-500 ease-[cubic-bezier(0.16,1,0.3,1)]"
    class:-translate-y-full={!isVisible}
    class:translate-y-0={isVisible}
    class:opacity-0={!isVisible}
    class:opacity-100={isVisible}
    class:invisible={!isVisible}
>
    <div class="max-w-7xl mx-auto px-6 h-16 flex items-center justify-between">
        <a href={base} class="font-bold text-lg sm:text-xl tracking-widest text-foreground hover:opacity-80 transition-opacity">NOCTUA</a>

        <div class="flex gap-2 sm:gap-4">
            <Button variant="outline" class="h-8 sm:h-9 px-3 sm:px-5 font-mono text-[10px] sm:text-xs rounded-full border-border bg-background/50 hover:bg-muted text-foreground transition-all" onclick={() => window.location.href = 'https://noctua.bryjen.net'}>
                <span class="mr-1 sm:mr-2 text-secondary">⎋</span> <span class="hidden xs:inline">Log In</span><span class="xs:hidden">IN</span>
            </Button>
            <Button variant="outline" class="h-8 sm:h-9 px-3 sm:px-5 font-mono text-[10px] sm:text-xs rounded-full border-border bg-background/50 hover:bg-muted text-foreground transition-all" onclick={() => window.location.href = 'https://noctua.bryjen.net'}>
                <span class="mr-1 sm:mr-2 text-primary">⚲</span> <span class="hidden xs:inline">Sign Up</span><span class="xs:hidden">UP</span>
            </Button>
        </div>
    </div>
</header>
