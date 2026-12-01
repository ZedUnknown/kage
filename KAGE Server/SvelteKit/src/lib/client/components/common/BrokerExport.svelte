<script lang="ts">
	import Input from './Input.svelte';
	import { tick } from 'svelte';
	import { provisioningRequest, saveProvisioningFile } from '#lib/client/provisioning.ts';
	import CheckBox from './CheckBox.svelte';
	import DialogHeader from './DialogHeader.svelte';
	import DropDown from './DropDown.svelte';
	import DownloadSimple from '../icons/DownloadSimple.svelte';
	import Gear from '../icons/Gear.svelte';

	export type ExportDevice = {
		id: string;
		kind: 'hub' | 'client';
		code: string;
		name: string;
		username: string;
		credential_status: string;
		hub_code?: string;
	};

	let {
		brokerId,
		brokerName,
		devices = []
	}: { brokerId: string; brokerName: string; devices?: readonly ExportDevice[] } = $props();

	let dialog: HTMLDialogElement;
	let mappingDialog: HTMLDialogElement;
	let busy = $state(false);
	let error = $state('');

	const formats = {
		authentication: {
			name: 'Authentication',
			description: 'MQTT logins for EMQX authentication.',
			downloadLabel: 'Export authentication',
			adminLabel: 'Include broker admin login',
			fields: ['username', 'password']
		},
		authorization: {
			name: 'Topics',
			description: 'Publish and subscribe rules for EMQX authorization.',
			downloadLabel: 'Export topics',
			adminLabel: 'Include broker admin topic rules',
			fields: ['username', 'topic', 'action', 'access']
		}
	};
	type Format = keyof typeof formats;
	type ExportScope = 'all' | 'unprovisioned' | 'provisioned' | 'selected';
	type FormatOptions = {
		scope: ExportScope;
		includeServer: boolean;
		selectedIds: string[];
	};

	let options = $state<Record<Format, FormatOptions>>({
		authentication: { scope: 'unprovisioned', includeServer: false, selectedIds: [] },
		authorization: { scope: 'all', includeServer: true, selectedIds: [] }
	});
	let mappingKind = $state<Format>('authentication');
	let mappingTitle = $derived(`${formats[mappingKind].name} CSV columns`);
	let mappingFields = $derived(
		formats[mappingKind].fields.map((field) => ({ value: field, label: field }))
	);
	let columns = $state({
		authentication: formats.authentication.fields.map((field) => ({ field, header: field })),
		authorization: formats.authorization.fields.map((field) => ({ field, header: field }))
	});
	let validDeviceIds = $derived(new Set(devices.map((device) => device.id)));
	let unprovisionedIds = $derived(
		devices.filter((device) => device.credential_status === 'generated').map((device) => device.id)
	);
	let provisionedCount = $derived(
		devices.filter((device) => device.credential_status === 'admin_confirmed').length
	);

	function selectedFor(kind: Format) {
		return options[kind].selectedIds.filter((id) => validDeviceIds.has(id));
	}

	function toggleDevice(kind: Format, deviceId: string, checked: boolean) {
		const current = selectedFor(kind);
		options[kind].selectedIds = checked
			? current.includes(deviceId)
				? current
				: [...current, deviceId]
			: current.filter((id) => id !== deviceId);
	}

	function scopeItems(kind: Format) {
		const selectedCount = selectedFor(kind).length;
		return [
			{ value: 'all', label: `All devices (${devices.length})` },
			{ value: 'unprovisioned', label: `Unprovisioned only (${unprovisionedIds.length})` },
			{ value: 'provisioned', label: `Provisioned only (${provisionedCount})` },
			{
				value: 'selected',
				label:
					options[kind].scope === 'selected'
						? `Specific devices (${selectedCount} selected)`
						: 'Specific devices'
			}
		];
	}

	function matchingDeviceCount(kind: Format) {
		const scope = options[kind].scope;
		if (scope === 'all') return devices.length;
		if (scope === 'unprovisioned') return unprovisionedIds.length;
		if (scope === 'provisioned') return provisionedCount;
		return selectedFor(kind).length;
	}

	function exportSummary(kind: Format) {
		const count = matchingDeviceCount(kind);
		const includeServer = options[kind].includeServer;
		const deviceText = count === 1 ? '1 device' : `${count} devices`;
		if (count === 0 && !includeServer) return 'Nothing selected';
		if (count === 0 && includeServer) return 'Admin account only';
		return includeServer ? `${deviceText} + admin` : deviceText;
	}

	async function openMapping(kind: Format) {
		mappingKind = kind;
		await tick();
		mappingDialog.showModal();
	}

	function moveColumn(index: number, field: string) {
		const current = columns[mappingKind];
		const previousIndex = current.findIndex((column) => column.field === field);
		if (previousIndex < 0 || previousIndex === index) return;
		[current[index], current[previousIndex]] = [current[previousIndex], current[index]];
	}

	async function download(kind: Format) {
		busy = true;
		error = '';
		try {
			const selectedIds = selectedFor(kind);
			await saveProvisioningFile(
				await provisioningRequest('/api/admin/provisioning', {
					id: brokerId,
					action: `export_${kind}`,
					columns: columns[kind],
					include_server: options[kind].includeServer,
					scope: options[kind].scope,
					...(options[kind].scope === 'selected' ? { device_ids: selectedIds } : {})
				})
			);
		} catch (failure) {
			error = failure instanceof Error ? failure.message : 'Export failed.';
		} finally {
			busy = false;
		}
	}
</script>

<button
	class="secondary export-trigger"
	type="button"
	aria-label="Export credentials"
	aria-haspopup="dialog"
	onclick={() => {
		error = '';
		dialog.showModal();
	}}
>
	<span class="export-label-full">Export credentials</span>
	<span class="export-label-short" aria-hidden="true">Export</span>
</button>
<dialog
	class="modal-dialog"
	bind:this={dialog}
	aria-label={`Export broker credentials for ${brokerName}`}
	oncancel={(event) => {
		if (busy) event.preventDefault();
	}}
>
	<DialogHeader title="Export broker credentials" onclose={() => dialog.close()} {busy} />
	<p class="export-broker-name">{brokerName}</p>
	<p class="dialog-description">
		Import these files into Authentication and Authorization in EMQX.
	</p>
	{#each Object.entries(formats) as [type, format] (type)}
		{@const kind = type as Format}
		{@const selectedIds = selectedFor(kind)}
		<section class="export-format" aria-label={format.name}>
			<div class="format-heading">
				<div>
					<h3>{format.name}</h3>
					<p>{format.description}</p>
				</div>
				<button
					type="button"
					class="map-trigger"
					aria-haspopup="dialog"
					aria-label={`Map ${format.name.toLowerCase()} CSV columns`}
					disabled={busy}
					onclick={() => openMapping(kind)}
				>
					<span aria-hidden="true"><Gear properties="size-4" /></span>
					Map CSV columns
				</button>
			</div>
			<div class="export-controls">
				<div class="form-field">
					<label for={`export-scope-${brokerId}-${kind}`}>Devices</label>
					<DropDown
						id={`export-scope-${brokerId}-${kind}`}
						label={`Devices for ${format.name.toLowerCase()} export`}
						items={scopeItems(kind)}
						value={options[kind].scope}
						onchange={(value) => {
							options[kind].scope = value as ExportScope;
						}}
						controlled
						disabled={busy}
						required
					/>
				</div>
				{#if options[kind].scope === 'selected'}
					<div class="device-picker" role="group" aria-label={`Select devices for ${format.name}`}>
						{#if devices.length}
							<div class="picker-toolbar">
								<div class="picker-actions">
									<button
										type="button"
										class="picker-action"
										disabled={busy}
										onclick={() => {
											options[kind].selectedIds = devices.map((device) => device.id);
										}}>Select all</button
									>
									{#if unprovisionedIds.length}
										<button
											type="button"
											class="picker-action"
											disabled={busy}
											onclick={() => {
												options[kind].selectedIds = [...unprovisionedIds];
											}}>Unprovisioned</button
										>
									{/if}
									<button
										type="button"
										class="picker-action"
										disabled={busy || !selectedIds.length}
										onclick={() => {
											options[kind].selectedIds = [];
										}}>Clear</button
									>
								</div>
								<span class="picker-count">{selectedIds.length} / {devices.length}</span>
							</div>
							<div class="picker-list">
								{#each devices as device (device.id)}
									{@const checked = selectedIds.includes(device.id)}
									<div class="picker-item">
										<CheckBox
											{checked}
											disabled={busy}
											onchange={(next) => toggleDevice(kind, device.id, next)}
										>
											<span class="picker-device">
												<span class="picker-name">{device.name}</span>
												<code>{device.code}</code>
											</span>
										</CheckBox>
										<span class="picker-meta">
											<span class="picker-kind">
												{device.kind === 'hub' ? 'Hub' : `Client · ${device.hub_code}`}
											</span>
											<span
												class="picker-status"
												class:pending={device.credential_status === 'generated'}
											>
												{device.credential_status === 'generated' ? 'Unprovisioned' : 'Provisioned'}
											</span>
										</span>
									</div>
								{/each}
							</div>
						{:else}
							<p class="picker-empty">No non-revoked devices registered on this broker.</p>
						{/if}
					</div>
				{/if}
				<CheckBox bind:checked={options[kind].includeServer} disabled={busy}>
					<span>{format.adminLabel}</span>
				</CheckBox>
			</div>
			<div class="export-footer">
				<span class="export-summary">{exportSummary(kind)}</span>
				<button
					type="button"
					class="secondary export-download"
					disabled={busy}
					onclick={() => download(kind)}
				>
					<span aria-hidden="true"><DownloadSimple properties="size-4" /></span>
					{format.downloadLabel}
				</button>
			</div>
		</section>
	{/each}
	{#if error}<p class="export-error" role="alert">{error}</p>{/if}
</dialog>

<dialog class="modal-dialog mapping-dialog" bind:this={mappingDialog} aria-label={mappingTitle}>
	<DialogHeader title={mappingTitle} onclose={() => mappingDialog.close()} />
	<div class="mapping-columns">
		<span aria-hidden="true">Data field</span>
		<span aria-hidden="true">CSV header</span>
		{#each columns[mappingKind] as column, index (index)}
			<DropDown
				label={`Data field for column ${index + 1}`}
				items={mappingFields}
				value={column.field}
				onchange={(field) => moveColumn(index, field)}
				controlled
				required
			/>
			<Input
				type="text"
				aria-label={`CSV header for column ${index + 1}`}
				bind:value={column.header}
				maxlength={64}
			/>
		{/each}
	</div>
</dialog>

<style>
	.export-trigger {
		margin-inline-start: auto;
	}
	dialog {
		--dialog-width: 600px;
		max-height: 88dvh;
		border-radius: 12px;
	}
	.format-heading h3 {
		margin: 0;
	}
	.export-broker-name {
		margin: 8px 0;
		font-weight: 600;
		overflow-wrap: anywhere;
	}
	.dialog-description,
	.format-heading p {
		margin: 0;
		color: var(--muted);
	}
	.export-format {
		display: grid;
		gap: 14px;
		margin-top: 20px;
		padding-top: 16px;
		border-top: 1px solid var(--line);
	}
	.format-heading {
		display: flex;
		align-items: flex-start;
		justify-content: space-between;
		gap: 8px 16px;
		flex-wrap: wrap;
		width: 100%;
	}
	.format-heading p {
		font-size: 13px;
	}
	.map-trigger {
		min-height: 28px;
		gap: 6px;
		padding: 4px 6px;
		background: transparent;
		color: var(--text-secondary);
		font-size: 12px;
	}
	.map-trigger:hover:not(:disabled) {
		background: var(--surface-raised);
		color: var(--text);
	}
	.export-controls {
		display: grid;
		gap: 12px;
		width: 100%;
	}
	.device-picker {
		display: grid;
		gap: 10px;
		padding: 12px;
		border: 1px solid var(--line);
		border-radius: 9px;
		background: var(--surface-deep);
	}
	.picker-toolbar {
		display: flex;
		align-items: center;
		justify-content: space-between;
		flex-wrap: wrap;
		gap: 8px;
	}
	.picker-actions {
		display: flex;
		flex-wrap: wrap;
		gap: 6px;
	}
	.picker-action {
		min-height: 26px;
		padding: 3px 9px;
		border-color: var(--line);
		border-radius: 6px;
		background: var(--surface-raised);
		color: var(--text-secondary);
		font-size: 11px;
		font-weight: 500;
	}
	.picker-action:hover:not(:disabled) {
		background: #292934;
		border-color: var(--line-strong);
		color: var(--text);
	}
	.picker-count {
		color: var(--muted);
		font-size: 11px;
		font-variant-numeric: tabular-nums;
	}
	.picker-list {
		display: grid;
		gap: 6px;
		max-height: 184px;
		overflow: auto;
	}
	.picker-item {
		display: flex;
		align-items: center;
		justify-content: space-between;
		gap: 10px;
		padding: 7px 9px;
		border: 1px solid var(--line);
		border-radius: 7px;
		background: var(--field);
	}
	.picker-device {
		display: inline-flex;
		align-items: center;
		flex-wrap: wrap;
		gap: 6px;
		min-width: 0;
	}
	.picker-name {
		color: var(--text);
		font-size: 12px;
		font-weight: 500;
		overflow-wrap: anywhere;
	}
	.picker-device code {
		color: var(--muted);
		font-size: 11px;
	}
	.picker-meta {
		display: inline-flex;
		align-items: center;
		flex-shrink: 0;
		gap: 8px;
	}
	.picker-kind {
		color: var(--muted);
		font-size: 11px;
		white-space: nowrap;
	}
	.picker-status {
		padding: 2px 7px;
		border: 1px solid var(--line);
		border-radius: 999px;
		background: var(--surface-raised);
		color: var(--text-secondary);
		font-size: 10px;
		font-weight: 600;
		white-space: nowrap;
	}
	.picker-status.pending {
		border-color: var(--warning-border);
		background: var(--warning-surface);
		color: var(--warning);
	}
	.picker-empty {
		margin: 0;
		color: var(--muted);
		font-size: 12px;
	}
	.export-footer {
		display: flex;
		align-items: center;
		justify-content: space-between;
		flex-wrap: wrap;
		gap: 10px 16px;
		width: 100%;
	}
	.export-summary {
		color: var(--muted);
		font-size: 12px;
	}
	.export-error {
		margin-top: 12px;
		color: var(--accent-soft);
	}
	.mapping-dialog {
		--dialog-width: 460px;
	}
	.mapping-columns {
		display: grid;
		grid-template-columns: repeat(2, minmax(0, 1fr));
		gap: 8px 12px;
		margin-top: 16px;
	}
	.mapping-columns > span {
		color: var(--muted);
		font-size: 12px;
	}
	.mapping-columns > :global(input) {
		border-color: transparent;
		background: var(--surface-raised);
	}
	.mapping-columns > :global(input):focus {
		border-color: var(--accent);
	}
	@media (max-width: 520px) {
		.picker-item {
			flex-direction: column;
			align-items: flex-start;
		}
	}
</style>
