<script lang="ts">
    import PolicyTemplate from '$lib/components/PolicyTemplate.svelte';
    import { marked } from 'marked';
    import { base } from '$app/paths';
    import rawMarkdown from '$lib/content/legal/privacy-policy.md?raw';

    // Custom renderer to add IDs to headings for the TOC
    const renderer = new marked.Renderer();
    renderer.heading = ({ text, depth, raw }) => {
        if (depth === 2) {
            // Standardizing the ID generation to match the extraction logic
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
        { label: 'Privacy' }
    ];
</script>

<PolicyTemplate 
    title="Privacy Policy"
    updatedDate="March 15, 2026"
    version="1.0"
    {htmlContent}
    {breadcrumbs}
/>
