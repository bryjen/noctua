<script lang="ts">
    import { Button } from '$lib/components/ui/button';
    
    interface Props {
        icon: string;
        label: string;
        onClick?: () => void;
        variant?: "primary" | "secondary" | "destructive" | "outline";
    }

    let { icon, label, onClick, variant = "primary" }: Props = $props();

    const variantColors = {
        primary: 'text-primary',
        secondary: 'text-secondary',
        destructive: 'text-destructive',
        outline: 'text-foreground'
    };
</script>

<Button 
    variant="outline" 
    class="bg-background/80 backdrop-blur-sm border-border text-foreground hover:bg-muted font-mono h-12 px-6 sm:px-8 rounded-full shadow-lg transition-all hover:scale-105 active:scale-95"
    onclick={onClick}>
    <span class="mr-2 {variantColors[variant] || 'text-primary'}">{icon}</span> {label}
</Button>
