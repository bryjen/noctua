<script lang="ts">
    import PolicyTemplate from '$lib/components/PolicyTemplate.svelte';
    import { marked } from 'marked';
    import { base } from '$app/paths';
    import rawMarkdown from '$lib/content/legal/terms-of-service.md?raw';

    const renderer = new marked.Renderer();
    renderer.heading = ({ text, depth, raw }) => {
        if (depth === 2) {
            const id = raw.toLowerCase().trim()
                .replace(/[^\w\s-]/g, '')
                .replace(/[\s_-]+/g, '-')
                .replace(/^-+|-+$/g, '');
            return `<h2 id="${id}">${text}</h2>`;
        }
        return `<h${depth}>${text}</h${depth}>`;
    };

    const htmlContent = marked.parse(rawMarkdown, { renderer }) as string;
    
    const breadcrumbs = [
        { label: 'Legal', href: `${base}/legal` },
        { label: 'Terms of Service' }
    ];
</script>

<PolicyTemplate 
    title="Terms of Service"
    updatedDate="March 15, 2026"
    version="1.0"
    {htmlContent}
    {breadcrumbs}
/>
