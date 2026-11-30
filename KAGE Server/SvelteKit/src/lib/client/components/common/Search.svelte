<script lang="ts" generics="Item">
	import Input from './Input.svelte';
	import { untrack } from 'svelte';
	import type { HTMLInputAttributes } from 'svelte/elements';
	import MagnifyingGlass from '../icons/MagnifyingGlass.svelte';

	let {
		placeholder = 'Search',
		value = $bindable(''),
		objectToBeSearched = [],
		searchKeys = [],
		fncReturnObject,
		preventOnMountTrigger = true,
		__class__ = '',
		...inputProps
	}: Omit<HTMLInputAttributes, 'value'> & {
		value?: string;
		objectToBeSearched?: Item[];
		searchKeys?: string[];
		fncReturnObject?: (results: Item[]) => void;
		preventOnMountTrigger?: boolean;
		__class__?: string;
	} = $props();

	const results = $derived.by(() => {
		const query = value.trim().toLowerCase();

		if (!query) return objectToBeSearched;

		return objectToBeSearched.filter((item) =>
			searchKeys.some((key) => {
				const field = key.split('.').reduce<unknown>(
					(current, part) => current && typeof current === 'object'
						? (current as Record<string, unknown>)[part]
						: undefined,
					item
				);

				return String(field ?? '').toLowerCase().includes(query);
			})
		);
	});
	let firstRun = untrack(() => preventOnMountTrigger);

	$effect(() => {
		const filtered = results;

		if (firstRun) {
			firstRun = false;

			return;
		}

		untrack(() => fncReturnObject?.(filtered));
	});
</script>

<div class="search-control">
	<span class="search-icon" aria-hidden="true"><MagnifyingGlass properties="size-4" /></span>
	<Input
		{...inputProps}
		type="search"
		bind:value
		class={__class__}
		{placeholder}
		aria-label={inputProps['aria-label'] || placeholder}
	/>
</div>

<style>
	.search-control {
		position: relative;
		min-width: 0;
	}
	.search-icon {
		position: absolute;
		inset-inline-start: var(--field-padding-inline);
		top: 50%;
		display: flex;
		transform: translateY(-50%);
		color: var(--muted);
		pointer-events: none;
	}
	.search-control:focus-within .search-icon {
		color: var(--text);
	}
	.search-control :global(input) {
		padding-inline-start: calc(var(--field-padding-inline) + 24px);
		border-color: var(--control-border);
		border-radius: 999px;
		background: var(--control-surface);
	}
	.search-control :global(input):hover:not(:focus) {
		border-color: var(--control-border-hover);
		background: var(--control-hover);
	}
	.search-control :global(input):focus {
		border-color: var(--accent);
	}
</style>
