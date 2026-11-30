<script lang="ts">
	import Search from './Search.svelte';

	let {
		value = $bindable(''),
		label,
		placeholder,
		matches,
		total
	}: {
		value?: string;
		label: string;
		placeholder: string;
		matches: number;
		total: number;
	} = $props();

	const id = $props.id();
</script>

<div class="panel-search" class:searching={!!value.trim()}>
	<div class="search-field">
		<Search bind:value {placeholder} aria-label={label} aria-describedby={id} />
	</div>
	<p {id} role="status" aria-atomic="true">
		{#if value.trim()}
			{matches === 0
				? 'No matches'
				: `${matches} ${matches === 1 ? 'match' : 'matches'} · Shown first`}
		{:else}
			{total} {total === 1 ? 'item' : 'items'}
		{/if}
	</p>
</div>

<style>
	.panel-search {
		display: flex;
		align-items: center;
		flex-wrap: wrap;
		gap: 10px 18px;
		margin-bottom: 20px;
	}
	.search-field {
		flex: 1 1 240px;
		max-width: 420px;
		min-width: 0;
	}
	p {
		margin: 0;
		color: var(--muted);
		font-size: 12px;
	}
	.searching p {
		color: var(--accent-soft);
	}
</style>
