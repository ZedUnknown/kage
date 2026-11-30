<script lang="ts" generics="Value extends string | number = string">
	import type { HTMLInputAttributes } from 'svelte/elements';

	let {
		value = $bindable(),
		element = $bindable<HTMLInputElement>(),
		...attributes
	}: Omit<HTMLInputAttributes, 'value'> & {
		value?: Value;
		element?: HTMLInputElement;
	} = $props();
</script>

<input {...attributes} bind:this={element} bind:value />

<style>
	input {
		min-height: var(--field-height);
	}
</style>
