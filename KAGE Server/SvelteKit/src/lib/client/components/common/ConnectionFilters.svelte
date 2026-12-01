<script lang="ts" generics="Extra extends string = never">
	import { connectionStatus, type ConnectionFilter } from '../../connection-status.ts';
	import StatusDot from './StatusDot.svelte';

	type FilterValue = ConnectionFilter | Extra;
	type ExtraFilter = { value: Extra; label: string; count: number; color?: string };

	let {
		items,
		label,
		extra = [],
		value = $bindable<FilterValue>('all')
	}: {
		items: readonly { connection_state: string }[];
		label: string;
		extra?: readonly ExtraFilter[];
		value?: FilterValue;
	} = $props();

	let filters = $derived([
		{ value: 'all' as FilterValue, label: 'All', count: items.length, color: undefined },
		{
			value: 'online' as FilterValue,
			label: 'Online',
			count: items.filter((item) => connectionStatus(item.connection_state) === 'online').length,
			color: '#79e5bc'
		},
		{
			value: 'offline' as FilterValue,
			label: 'Offline',
			count: items.filter((item) => connectionStatus(item.connection_state) === 'offline').length,
			color: '#ffabb1'
		},
		...extra
	] satisfies { value: FilterValue; label: string; count: number; color?: string }[]);
</script>

<div class="connection-filters" role="group" aria-label={label}>
	{#each filters as filter (filter.value)}
		<button
			type="button"
			class="filter-chip {filter.value}"
			style:--filter-color={filter.color}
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
</style>
