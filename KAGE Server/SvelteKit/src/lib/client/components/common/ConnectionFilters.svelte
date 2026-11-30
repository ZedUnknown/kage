<script lang="ts">
	import { connectionStatus, type ConnectionFilter } from '../../connection-status.ts';
	import StatusDot from './StatusDot.svelte';

	let {
		items,
		label,
		value = $bindable<ConnectionFilter>('all')
	}: {
		items: readonly { connection_state: string }[];
		label: string;
		value?: ConnectionFilter;
	} = $props();

	let filters = $derived([
		{ value: 'all', label: 'All', count: items.length },
		{
			value: 'online',
			label: 'Online',
			count: items.filter((item) => connectionStatus(item.connection_state) === 'online').length
		},
		{
			value: 'offline',
			label: 'Offline',
			count: items.filter((item) => connectionStatus(item.connection_state) === 'offline').length
		}
	] satisfies { value: ConnectionFilter; label: string; count: number }[]);
</script>

<div class="connection-filters" role="group" aria-label={label}>
	{#each filters as filter (filter.value)}
		<button
			type="button"
			class="filter-chip {filter.value}"
			aria-pressed={value === filter.value}
			onclick={() => (value = filter.value)}
		>
			{#if filter.value !== 'all'}<StatusDot />{/if}
			{filter.label} <span class="filter-count">{filter.count}</span>
		</button>
	{/each}
</div>

<style>
	.connection-filters {
		display: flex;
		flex-wrap: wrap;
		gap: 8px;
		margin: -6px 0 20px;
	}
	button.online {
		--filter-color: #79e5bc;
	}
	button.offline {
		--filter-color: #ffabb1;
	}
</style>
