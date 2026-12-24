import adapter from '@sveltejs/adapter-static';

/** @type {import('@sveltejs/kit').Config} */
const config = {
	kit: {
		adapter: adapter({
			fallback: '404.html'
		}),
		alias: {
			"@/*": "./src/lib/*",
		},
		paths: {
			// Properly supports routing for https://bryjen.net/noctua/
			base: '/noctua'
		},
		prerender: {
			handleMissingId: 'ignore'
		}
	}
};

export default config;
