<script lang="ts">
	import { flip } from 'svelte/animate';
	import { cubicOut } from 'svelte/easing';
	import { prefersReducedMotion } from 'svelte/motion';
	import PanelSearch from '#lib/client/components/common/PanelSearch.svelte';
	import ConnectionFilters from '#lib/client/components/common/ConnectionFilters.svelte';
	import { connectionStatus, type ConnectionFilter } from '#lib/client/connection-status.ts';
	import SearchHighlight from '#lib/client/components/common/SearchHighlight.svelte';
	import { orderSearchResults } from '#lib/client/search.ts';
	import WorkspacePage from '#lib/client/special/WorkspacePage.svelte';
	import { getWorkspace, createPageActions } from '#lib/client/workspace.svelte.ts';
	import { date } from '#lib/client/format.ts';
	import ClientActions from '#lib/client/components/common/ClientActions.svelte';
	import Devices from '#lib/client/components/icons/Devices.svelte';
	import InformationSummary from '#lib/client/components/common/InformationSummary.svelte';
	import StatusDot from '#lib/client/components/common/StatusDot.svelte';
	import EmptyState from '#lib/client/components/common/EmptyState.svelte';

	type ClientFilter = ConnectionFilter | 'not_provisioned';
	const workspace = getWorkspace();
	let overview = $derived(workspace.overview);
	let status = $state<ClientFilter>('all');
	let unprovisionedCount = $derived(
		overview.clients.filter((device) => device.credential_status !== 'admin_confirmed').length
	);
	let filteredClients = $derived(
		overview.clients.filter((device) => {
			if (status === 'all') return true;
			if (status === 'not_provisioned') return device.credential_status !== 'admin_confirmed';
			return connectionStatus(device.connection_state) === status;
		})
	);
	let search = $state('');
	let query = $derived(search.trim());
	let results = $derived(
		orderSearchResults(filteredClients, query, (device) => [
			device.name,
			device.pc_id,
			device.hub_code,
			device.username
		])
	);
	const actions = createPageActions(workspace);
	const { action } = actions;
	let testingClient = $state<string | null>(null);

	const label = (value: string) => {
		const text = (value || 'unknown').replaceAll('_', ' ');

		return text.charAt(0).toUpperCase() + text.slice(1);
	};

	async function testConnection(id: string) {
		testingClient = id;

		try {
			await action('clients', { action: 'test_connection', id });
		} finally {
			testingClient = null;
		}
	}
</script>

<WorkspacePage
	title="Clients"
	description="Register workstations and manage their connections, credentials, and security state."
	registration="clients"
	{actions}
>
	{#snippet children(openRegistration)}
		<PanelSearch
			bind:value={search}
			label="Search clients"
			placeholder="Search by name, client ID, hub, or username"
			matches={results.matches.size}
			total={filteredClients.length}
		/>
		<ConnectionFilters
			items={overview.clients}
			label="Filter clients by status"
			extra={[
				{
					value: 'not_provisioned',
					label: 'Not provisioned',
					count: unprovisionedCount,
					color: 'var(--warning)'
				}
			]}
			bind:value={status}
		/>
		<div class="card-grid client-grid">
			{#each results.items as device (device.id)}
				{@const confirmed = device.credential_status === 'admin_confirmed'}
				<section
					class="panel client-card"
					class:matched={results.matches.has(device)}
					class:dimmed={!!query && !results.matches.has(device)}
					aria-label={`${device.name}${results.matches.has(device) ? ', search match' : ''}`}
					animate:flip={{ duration: prefersReducedMotion.current ? 0 : 320, easing: cubicOut }}
				>
					<header class="client-header">
						<div class="client-heading">
							<span class="client-icon" aria-hidden="true"><Devices properties="size-6" /></span>
							<h2 class="client-name" title={device.name}>
								<SearchHighlight text={device.name} {query} />
							</h2>
						</div>
						<span
							class="client-status"
							data-state={device.connection_state}
							role="status"
							aria-label={`Client status: ${label(device.connection_state)}`}
						>
							<StatusDot />
							<span class="client-status-label">{label(device.connection_state)}</span>
						</span>
					</header>
					<details class="client-details">
						<InformationSummary label="Client Information" />
						<div class="client-information">
							<dl>
								<div>
									<dt>Client ID</dt>
									<dd><code><SearchHighlight text={device.pc_id} {query} /></code></dd>
								</div>
								<div>
									<dt>Hub</dt>
									<dd><code><SearchHighlight text={device.hub_code} {query} /></code></dd>
								</div>
								<div>
									<dt>Security state</dt>
									<dd>{label(device.security_state)}</dd>
								</div>
								<div>
									<dt>Last activity</dt>
									<dd>{date(device.last_seen)}</dd>
								</div>
								<div>
									<dt>Credentials</dt>
									<dd>{confirmed ? 'Provisioned' : label(device.credential_status)}</dd>
								</div>
								<div>
									<dt>MQTT username</dt>
									<dd><code><SearchHighlight text={device.username} {query} /></code></dd>
								</div>
								<div>
									<dt>Broker authorization</dt>
									<dd>{confirmed ? 'Administrator confirmed' : 'Not confirmed'}</dd>
								</div>
							</dl>
						</div>
					</details>
					<footer class="client-footer">
						<button
							type="button"
							class:secondary={!confirmed}
							disabled={actions.busy || !confirmed}
							title={confirmed
								? 'Send a test message and wait for a reply from the running KAGE Client.'
								: 'Confirm external provisioning before testing the client connection.'}
							onclick={() => testConnection(device.id)}
						>
							{testingClient === device.id ? 'Testing connection...' : 'Test client connection'}
						</button>
						<ClientActions {device} disabled={actions.busy} onaction={action} />
						{#if !confirmed}
							<button
								type="button"
								class="confirm-provisioning"
								disabled={actions.busy}
								onclick={() => action('clients', { action: 'confirm', id: device.id })}
							>
								Confirm external provisioning
							</button>
						{/if}
					</footer>
				</section>
			{:else}
				<EmptyState
					actionLabel={overview.clients.length ? undefined : 'Register your first client'}
					disabled={actions.busy}
					onAction={overview.clients.length ? undefined : openRegistration}
				>
					{#if overview.clients.length}
						<p>
							{status === 'not_provisioned'
								? 'No unprovisioned clients.'
								: `No clients are ${status}.`}
						</p>
					{:else}
						<p>No clients registered. Register a client to connect your workstation.</p>
					{/if}
				</EmptyState>
			{/each}
		</div>
	{/snippet}
</WorkspacePage>

<style>
	.client-grid {
		grid-template-columns: repeat(4, minmax(0, 1fr));
		margin-top: 32px;
	}
	@media (max-width: 1571px) {
		.client-grid {
			grid-template-columns: repeat(3, minmax(0, 1fr));
		}
	}
	@media (max-width: 1255px) {
		.client-grid {
			grid-template-columns: repeat(2, minmax(0, 1fr));
		}
	}
	@media (max-width: 907px) {
		.client-grid {
			grid-template-columns: minmax(0, 1fr);
		}
	}
	@media (max-width: 800px) {
		.client-grid {
			grid-template-columns: repeat(2, minmax(0, 1fr));
		}
	}
	@media (max-width: 651px) {
		.client-grid {
			grid-template-columns: minmax(0, 1fr);
		}
	}
	.client-card {
		padding: 20px;
		transition:
			opacity 180ms ease,
			border-color 180ms ease,
			background-color 180ms ease,
			box-shadow 180ms ease;
	}
	.client-card.matched {
		border-color: var(--accent-soft);
		background: var(--surface-selected);
		box-shadow: 0 0 0 2px var(--accent-halo);
	}
	.client-card.dimmed {
		opacity: 0.42;
	}
	.client-card.dimmed:hover,
	.client-card.dimmed:focus-within {
		opacity: 1;
	}
	.client-header {
		display: flex;
		align-items: center;
		justify-content: space-between;
		gap: 12px;
		margin-bottom: 16px;
	}
	.client-heading {
		display: flex;
		align-items: center;
		gap: 12px;
		min-width: 0;
	}
	.client-icon {
		display: inline-flex;
		align-items: center;
		justify-content: center;
		flex-shrink: 0;
		width: 40px;
		height: 40px;
		border: 1px solid var(--line);
		border-radius: 12px;
		background: var(--surface-raised);
		color: var(--text-secondary);
	}
	.client-name {
		margin: 0;
		min-width: 0;
		overflow-wrap: anywhere;
	}
	.client-status {
		--status-dot-size: 8px;
		--status-dot-shadow: 0 1px 1px #00000026, 0 0 0 2px #ffffff12;
		display: inline-flex;
		align-items: center;
		flex-shrink: 0;
		gap: 7px;
		max-width: 45%;
		padding: 5px 9px;
		border: 1px solid var(--line-strong);
		border-radius: 999px;
		background: #202029cc;
		color: var(--text);
		box-shadow: inset 0 1px 4px #ffffff08;
		font-size: 11px;
		font-weight: 500;
		line-height: 1.4;
		white-space: nowrap;
	}
	.client-status-label {
		min-width: 0;
		overflow: hidden;
		text-overflow: ellipsis;
		white-space: nowrap;
	}
	.client-status[data-state='online'] {
		--status-dot-color: var(--success);
	}
	.client-status[data-state='offline'] {
		--status-dot-color: var(--accent-soft);
	}
	.client-details {
		margin: 0;
		padding: 0;
		border: 1px solid var(--line);
		border-radius: 10px;
		background: var(--surface-deep);
	}
	.client-information {
		margin: 0 16px;
		padding: 16px 0;
		border-top: 1px solid var(--line);
	}
	dl {
		display: grid;
		gap: 14px;
		margin: 0;
		font-size: 13px;
	}
	dl > div {
		display: grid;
		grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
		align-items: baseline;
		gap: 8px;
	}
	dt {
		color: var(--muted);
	}
	dd {
		margin: 0;
		color: var(--text);
		overflow-wrap: anywhere;
	}
	.client-footer {
		display: grid;
		grid-template-columns: minmax(0, 1fr) auto;
		align-items: center;
		gap: 8px;
		margin-top: 16px;
	}
	.client-footer > button {
		width: 100%;
		min-width: 0;
		min-height: 38px;
		padding: 8px 12px;
		font-size: 12px;
		line-height: 1.25;
		text-align: center;
		white-space: nowrap;
	}
	.client-footer > button.confirm-provisioning {
		grid-column: 1 / -1;
	}
	.client-footer :global(.client-actions > .icon-button) {
		width: 38px;
		min-width: 38px;
		height: 38px;
		min-height: 38px;
		border: 1px solid var(--line);
		border-radius: 8px;
		background: var(--surface-raised);
		color: var(--text-secondary);
	}
	.client-footer :global(.client-actions > .icon-button:hover:not(:disabled)) {
		background: #292934;
		border-color: var(--line-strong);
		color: var(--text);
	}
	@media (max-width: 600px) {
		.client-card {
			padding: 16px;
		}
		dl > div {
			grid-template-columns: minmax(0, 1fr);
			gap: 4px;
		}
	}
</style>
