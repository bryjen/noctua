<script lang="ts">
    import StickyHeader from '$lib/components/StickyHeader.svelte';
    import { base } from '$app/paths';

    const documents = [
        {
            title: 'Privacy Policy',
            description: 'How we collect, use, and protect your personal and financial information.',
            href: `${base}/privacy`,
            tag: 'Updated'
        },
        {
            title: 'Terms of Service',
            description: 'The rules and regulations for using the Noctua platform and services.',
            href: `${base}/terms`,
            tag: 'Updated'
        },
        {
            title: 'Security Policy',
            description: 'Our commitment to bank-grade encryption and data integrity.',
            href: '#',
            tag: 'Coming Soon'
        },
        {
            title: 'Cookie Policy',
            description: 'Information about how we use cookies and tracking technologies.',
            href: `${base}/cookies`,
            tag: 'Updated'
        }
    ];
</script>

<svelte:head>
    <title>NOCTUA // LEGAL</title>
</svelte:head>

<div class="legal-hub min-h-screen bg-background text-foreground selection:bg-primary/20">
    <StickyHeader isVisible={true} />

    <main class="max-w-5xl mx-auto px-6 pt-32 pb-24 font-mono">
        <!-- Header -->
        <header class="mb-20 space-y-6">
            <div class="flex items-center gap-3">
                <div class="h-[1px] w-12 bg-primary/30"></div>
                <span class="text-primary text-xs tracking-widest uppercase">Legal Resources</span>
            </div>
            <h1 class="text-6xl font-bold tracking-tighter">Legal Hub</h1>
            <p class="text-muted-foreground text-lg max-w-2xl leading-relaxed">
                Transparency is at the core of our "bank-grade" philosophy. Here you can find all our legal documents, policies, and compliance standards.
            </p>
        </header>

        <!-- Document Grid -->
        <div class="grid grid-cols-1 md:grid-cols-2 gap-px bg-border border border-border overflow-hidden rounded-xl">
            {#each documents as doc}
                <a href={doc.href} class="group relative p-8 bg-background hover:bg-muted/30 transition-all duration-500">
                    <div class="flex justify-between items-start mb-4">
                        <h2 class="text-xl font-bold group-hover:text-primary transition-colors">{doc.title}</h2>
                        <span class="text-[10px] px-2 py-0.5 border border-border rounded-full uppercase tracking-tighter bg-card">
                            {doc.tag}
                        </span>
                    </div>
                    <p class="text-sm text-foreground/60 leading-relaxed mb-8">
                        {doc.description}
                    </p>
                    <div class="flex items-center gap-2 text-xs font-bold text-primary opacity-0 group-hover:opacity-100 transition-all transform translate-x-[-10px] group-hover:translate-x-0">
                        View Document <span class="text-lg">→</span>
                    </div>
                    
                    <!-- Decorative corner -->
                    <div class="absolute top-0 right-0 w-8 h-8 opacity-0 group-hover:opacity-100 transition-opacity">
                        <div class="absolute top-2 right-2 w-1 h-1 bg-primary rounded-full"></div>
                    </div>
                </a>
            {/each}
        </div>

        <!-- Compliance Section -->
        <section class="mt-32 p-12 border border-border rounded-2xl bg-card/30 backdrop-blur-sm relative overflow-hidden">
            <div class="relative z-10">
                <h3 class="text-2xl font-bold mb-4">Regulatory Compliance</h3>
                <p class="text-muted-foreground text-sm max-w-xl leading-relaxed mb-8">
                    Noctua is built to exceed industry standards for financial data privacy. We utilize 256-bit AES encryption and adhere to strict SOC2 Type II guidelines.
                </p>
                <div class="flex flex-wrap gap-8 opacity-40 grayscale group-hover:grayscale-0 transition-all">
                    <!-- Placeholders for compliance logos -->
                    <span class="text-xs border-b border-muted-foreground font-bold tracking-widest">PLAID PARTNER</span>
                    <span class="text-xs border-b border-muted-foreground font-bold tracking-widest">SOC2 COMPLIANT</span>
                    <span class="text-xs border-b border-muted-foreground font-bold tracking-widest">GDPR READY</span>
                </div>
            </div>
            
            <!-- Background detail -->
            <div class="absolute -right-20 -bottom-20 w-64 h-64 border border-primary/10 rounded-full"></div>
        </section>
    </main>
</div>

<style>
    .legal-hub {
        background-image: 
            radial-gradient(circle at 100% 0%, oklch(0.7414 0.0738 84.5946 / 0.03) 0%, transparent 40%),
            linear-gradient(to bottom, transparent, oklch(0 0 0 / 0.2));
    }
</style>
