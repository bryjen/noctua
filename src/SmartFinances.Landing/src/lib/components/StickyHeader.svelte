<script lang="ts">
    import { Button } from '$lib/components/ui/button';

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
        <div class="font-bold text-xl tracking-widest text-foreground">NOCTUA</div>
        
        <nav class="hidden md:flex gap-8 font-mono text-sm text-foreground/70">
            <a href="#about" class="hover:text-foreground transition-colors selection:bg-primary/20">About</a>
            <a href="#projects" class="hover:text-foreground transition-colors selection:bg-primary/20">Projects</a>
            <a href="#mission" class="hover:text-foreground transition-colors selection:bg-primary/20">Mission</a>
        </nav>
        
        <div class="flex gap-4">
            <Button variant="outline" class="h-9 px-5 font-mono text-xs rounded-full border-border bg-background/50 hover:bg-muted text-foreground transition-all" onclick={() => window.location.href = 'https://noctua-demo.bryjen.net'}>
                <span class="mr-2 text-secondary">⎋</span> Log In
            </Button>
            <Button variant="outline" class="h-9 px-5 font-mono text-xs rounded-full border-border bg-background/50 hover:bg-muted text-foreground transition-all" onclick={() => window.location.href = 'https://noctua-demo.bryjen.net'}>
                <span class="mr-2 text-primary">⚲</span> Sign Up
            </Button>
        </div>
    </div>
</header>
