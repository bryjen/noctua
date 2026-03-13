import adapter from '@sveltejs/adapter-static';

/** @type {import('@sveltejs/kit').Config} */
const config = {
	kit: {
		adapter: adapter({
			// GitHub Pages serves from the repo root or a /docs folder,
			// but we use the Actions deploy-pages flow so the build dir is fine.
			fallback: '404.html'
		}),
		alias: {
			"@/*": "./src/lib/*",
		},
	}
};

export default config;
