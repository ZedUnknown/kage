<script lang="ts">
	import './layout.css';
	import { Toaster } from 'svelte-sonner';

	let { children } = $props();
</script>

<svelte:head>
	<link rel="icon" href="/assets/kage.ico" />
	<link
		rel="preload"
		href="/assets/fonts/GoogleSans-Latin.woff2"
		as="font"
		type="font/woff2"
		crossorigin="anonymous"
	/>
</svelte:head>

{@render children()}
<Toaster theme="dark" position="top-right" richColors closeButton />
