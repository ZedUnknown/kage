<script lang="ts">
	import { provisioningRequest, saveProvisioningFile } from '#lib/client/provisioning.ts';
	import Check from '../icons/Check.svelte';
	import Copy from '../icons/Copy.svelte';
	import DialogHeader from './DialogHeader.svelte';
	import DropDown from './DropDown.svelte';
	import StatusDot from './StatusDot.svelte';

	let { hubId }: { hubId: string } = $props();
	const deviceId = $props.id();
	type FileItem = { id: string; client_id: string | null; name: string; code: string };
	type ActivePortal = {
		id?: string;
		title: string;
		url: string;
		username: string;
		password?: string;
		expires_at: string;
		file_count: number;
	};
	type CopyField = 'url' | 'username' | 'password' | 'all' | 'provisioning_password' | '';

	let dialog: HTMLDialogElement;
	let copyFallback = $state<HTMLTextAreaElement>();
	let files = $state<FileItem[]>([]);
	let selectedId = $state('');
	let selected = $derived(files.find((file) => file.id === selectedId));
	let busy = $state(false);
	let error = $state('');
	let password = $state('');
	let shared = $state<ActivePortal>();
	let copied = $state<CopyField>('');
	let copyTimer: ReturnType<typeof setTimeout> | undefined;

	function formatExpiry(value: string) {
		const parsed = new Date(value);
		if (Number.isNaN(parsed.getTime())) return 'in 30 minutes';
		return parsed.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
	}

	function activeFromList(active: {
		id: string;
		url: string;
		username: string;
		expires_at: string;
		file_count: number;
		codes?: string[];
	}): ActivePortal {
		const title =
			active.file_count === 1 && active.codes?.length === 1
				? `Active link - ${active.codes[0]}`
				: 'Installer link';
		return {
			id: active.id,
			title,
			url: active.url,
			username: active.username,
			expires_at: active.expires_at,
			file_count: active.file_count
		};
	}

	async function copyValue(field: Exclude<CopyField, ''>, value: string) {
		try {
			if (navigator.clipboard?.writeText) {
				await navigator.clipboard.writeText(value);
			} else if (copyFallback) {
				copyFallback.value = value;
				copyFallback.select();
				if (!document.execCommand('copy')) throw new Error('Copy unavailable');
			} else {
				throw new Error('Copy unavailable');
			}
			copied = field;
			clearTimeout(copyTimer);
			copyTimer = setTimeout(() => {
				if (copied === field) copied = '';
			}, 1800);
		} catch {
			error = 'Could not copy automatically. Select the value and copy it manually.';
		}
	}

	async function syncPortalState() {
		const response = await provisioningRequest('/api/admin/provisioning', {
			action: 'portal_list',
			id: hubId
		});
		const body = await response.json();
		files = body.files;
		if (!files.some((file) => file.id === selectedId)) {
			selectedId = files[0]?.id ?? '';
		}
		shared = body.active ? activeFromList(body.active) : undefined;
	}

	async function run(
		action: 'portal_list' | 'portal_revoke' | 'download' | 'share_hub' | 'share_device' | 'password'
	) {
		const file = selected;
		if (
			busy ||
			(['download', 'share_device', 'password'].includes(action) && !file) ||
			((action === 'share_hub' || action === 'share_device') && shared) ||
			(action === 'portal_revoke' && !shared)
		) {
			return;
		}
		busy = true;
		error = '';
		try {
			if (action === 'portal_list') {
				await syncPortalState();
				return;
			}
			const data =
				action === 'portal_revoke'
					? { action, id: hubId }
					: action === 'share_hub' || action === 'share_device'
						? {
								action: 'portal_share',
								id: hubId,
								...(action === 'share_device' ? { file: file?.id } : {})
							}
						: { action, id: file?.client_id ?? hubId, kind: file?.client_id ? 'client' : 'hub' };
			const result = await provisioningRequest('/api/admin/provisioning', data);
			if (action === 'download') {
				await saveProvisioningFile(result);
			} else if (action === 'portal_revoke') {
				clearTimeout(copyTimer);
				copied = '';
				await syncPortalState();
			} else if (action === 'share_hub' || action === 'share_device') {
				const created = await result.json();
				clearTimeout(copyTimer);
				copied = '';
				shared = {
					id: created.id,
					title: action === 'share_hub' ? 'Installer link' : `Device link · ${file?.code}`,
					url: created.url,
					username: created.username,
					password: created.password,
					expires_at: created.expires_at,
					file_count: created.file_count
				};
			} else {
				password = (await result.json()).password;
			}
		} catch (failure) {
			error = failure instanceof Error ? failure.message : 'Provisioning request failed.';
			if (action === 'share_hub' || action === 'share_device') {
				await syncPortalState().catch(() => {});
			}
		} finally {
			busy = false;
		}
	}
</script>

<button
	class="secondary"
	type="button"
	aria-haspopup="dialog"
	onclick={() => {
		dialog.showModal();
		void run('portal_list');
	}}
>
	Open provisioning portal
</button>
<dialog
	class="modal-dialog"
	bind:this={dialog}
	aria-label="Provisioning portal"
	aria-busy={busy}
	oncancel={(event) => {
		if (busy) event.preventDefault();
	}}
	onclose={() => {
		clearTimeout(copyTimer);
		copied = '';
		files = [];
		selectedId = '';
		shared = undefined;
		password = '';
		error = '';
	}}
>
	<DialogHeader
		title="Provisioning portal"
		closeLabel="Close provisioning portal"
		{busy}
		onclose={() => dialog.close()}
	/>
	<div class="portal-content">
		{#if files.length}
			<section class="installer">
				<p>
					Grant an installer access to all {files.length} setup {files.length === 1
						? 'file'
						: 'files'}.
				</p>
				<button type="button" disabled={busy || Boolean(shared)} onclick={() => run('share_hub')}
					>Create installer link</button
				>
			</section>
			<section class="device">
				<div class="form-field">
					<label for={deviceId}>Device</label>
					<DropDown
						id={deviceId}
						label="Device"
						items={files.map((file) => ({ value: file.id, label: `${file.name} (${file.code})` }))}
						bind:value={selectedId}
						disabled={busy}
						required
						onchange={() => {
							password = '';
						}}
					/>
				</div>
				<div class="portal-actions">
					<button
						type="button"
						class="secondary"
						disabled={busy || Boolean(shared)}
						onclick={() => run('share_device')}>Create device link</button
					>
					<button type="button" class="secondary" disabled={busy} onclick={() => run('download')}
						>Download setup file</button
					>
					{#if selected?.client_id}
						<button type="button" class="secondary" disabled={busy} onclick={() => run('password')}
							>Show provisioning password</button
						>
					{/if}
				</div>
				{#if shared}
					<p class="link-lock-note">
						An active link exists for this Hub. Revoke it below before creating a new link.
					</p>
				{/if}
				{#if password}
					<div class="password-card" role="status">
						<span class="field-label">Force provisioning password</span>
						<div class="credential-value">
							<code>{password}</code>
							<button
								type="button"
								class="icon-button copy-button"
								aria-label="Copy provisioning password"
								title={copied === 'provisioning_password' ? 'Copied' : 'Copy provisioning password'}
								onclick={() => copyValue('provisioning_password', password)}
							>
								{#if copied === 'provisioning_password'}
									<Check properties="size-4" />
								{:else}
									<Copy properties="size-4" />
								{/if}
							</button>
						</div>
					</div>
				{/if}
			</section>
		{:else if busy}
			<p role="status">Loading setup files…</p>
		{:else if !error}
			<p>No eligible setup files for this Hub.</p>
		{/if}
		{#if shared}
			<section class="credentials" aria-label={shared.title}>
				<header class="credentials-header">
					<div class="credentials-heading">
						<div class="credentials-title-row">
							<h3>{shared.title}</h3>
							<span class="portal-badge"><StatusDot />Active</span>
						</div>
						<p class="credentials-meta">
							Expires at {formatExpiry(shared.expires_at)} /
							{shared.file_count === 1 ? 'downloadable once' : `each downloadable once`}
						</p>
					</div>
					<div class="credentials-header-actions">
						{#if shared.password}
							<button
								type="button"
								class="secondary compact-button"
								disabled={busy}
								onclick={() =>
									copyValue(
										'all',
										`Download URL: ${shared!.url}\nTemporary username: ${shared!.username}\nTemporary password: ${shared!.password}`
									)}
							>
								{copied === 'all' ? 'Copied all' : 'Copy all'}
							</button>
						{/if}
						<button
							type="button"
							class="secondary danger compact-button"
							disabled={busy}
							onclick={() => run('portal_revoke')}
						>
							Revoke link
						</button>
					</div>
				</header>
				<dl class="credential-list">
					<div class="credential-row">
						<dt>Download URL</dt>
						<dd class="credential-value">
							<!-- eslint-disable-next-line svelte/no-navigation-without-resolve -->
							<a class="credential-url" href={shared.url} target="_blank" rel="external noreferrer"
								>{shared.url}</a
							>
							<button
								type="button"
								class="icon-button copy-button"
								aria-label="Copy download URL"
								title={copied === 'url' ? 'Copied' : 'Copy download URL'}
								onclick={() => copyValue('url', shared!.url)}
							>
								{#if copied === 'url'}
									<Check properties="size-4" />
								{:else}
									<Copy properties="size-4" />
								{/if}
							</button>
						</dd>
					</div>
					<div class="credential-row">
						<dt>Temporary username</dt>
						<dd class="credential-value">
							<code>{shared.username}</code>
							<button
								type="button"
								class="icon-button copy-button"
								aria-label="Copy temporary username"
								title={copied === 'username' ? 'Copied' : 'Copy temporary username'}
								onclick={() => copyValue('username', shared!.username)}
							>
								{#if copied === 'username'}
									<Check properties="size-4" />
								{:else}
									<Copy properties="size-4" />
								{/if}
							</button>
						</dd>
					</div>
					<div class="credential-row">
						<dt>Temporary password</dt>
						{#if shared.password}
							<dd class="credential-value">
								<code>{shared.password}</code>
								<button
									type="button"
									class="icon-button copy-button"
									aria-label="Copy temporary password"
									title={copied === 'password' ? 'Copied' : 'Copy temporary password'}
									onclick={() => copyValue('password', shared!.password!)}
								>
									{#if copied === 'password'}
										<Check properties="size-4" />
									{:else}
										<Copy properties="size-4" />
									{/if}
								</button>
							</dd>
						{:else}
							<dd class="credential-unavailable">
								Shown only when the link was created. Revoke this link to generate new credentials.
							</dd>
						{/if}
					</div>
				</dl>
			</section>
		{/if}
		{#if error}<p role="alert">{error}</p>{/if}
	</div>
	<textarea bind:this={copyFallback} class="sr-only" readonly tabindex="-1" aria-hidden="true"
	></textarea>
</dialog>

<style>
	dialog {
		--dialog-width: 680px;
		--text: #f5f5f8;
		--text-secondary: #c9c9d4;
		--muted: #a3a3b3;
		color: var(--text);
		padding: clamp(16px, 4vw, 24px);
	}
	.portal-content {
		display: grid;
		gap: 16px;
		margin-top: 18px;
	}
	.installer {
		display: flex;
		align-items: center;
		justify-content: space-between;
		flex-wrap: wrap;
		gap: 10px 16px;
	}
	.device {
		display: grid;
		gap: 12px;
		padding-top: 16px;
		border-top: 1px solid var(--line);
	}
	.portal-actions {
		display: flex;
		flex-wrap: wrap;
		gap: 8px;
	}
	p {
		margin: 0;
		color: var(--text-secondary);
		overflow-wrap: anywhere;
	}
	.link-lock-note {
		color: var(--muted);
		font-size: 12px;
		line-height: 1.5;
	}
	.password-card {
		display: grid;
		gap: 6px;
		padding: 12px;
		border: 1px solid var(--line);
		border-radius: 10px;
		background: var(--surface-deep);
	}
	.credentials {
		display: grid;
		gap: 14px;
		padding: 16px;
		border: 1px solid var(--line);
		border-radius: 10px;
		background: var(--surface-deep);
	}
	.credentials-header {
		display: flex;
		align-items: flex-start;
		justify-content: space-between;
		flex-wrap: wrap;
		gap: 12px 16px;
		padding-bottom: 12px;
		border-bottom: 1px solid var(--line);
	}
	.credentials-heading {
		display: grid;
		gap: 4px;
		min-width: 0;
	}
	.credentials-title-row {
		display: flex;
		align-items: center;
		flex-wrap: wrap;
		gap: 8px;
	}
	h3 {
		margin: 0;
		color: var(--text);
	}
	.portal-badge {
		--status-dot-color: var(--success);
		--status-dot-size: 6px;
		display: inline-flex;
		align-items: center;
		gap: 6px;
		padding: 2px 8px;
		border: 1px solid var(--success-border);
		border-radius: 999px;
		background: var(--success-surface);
		color: var(--success);
		font-size: 11px;
		font-weight: 600;
		line-height: 1.4;
	}
	.credentials-meta {
		color: var(--muted);
		font-size: 12px;
		line-height: 1.5;
	}
	.credentials-header-actions {
		display: flex;
		align-items: center;
		flex-wrap: wrap;
		gap: 8px;
		flex-shrink: 0;
	}
	.compact-button {
		min-height: 32px;
		padding: 6px 12px;
		font-size: 12px;
	}
	.credential-list {
		display: grid;
		gap: 12px;
		margin: 0;
	}
	.credential-row {
		display: grid;
		gap: 5px;
		min-width: 0;
	}
	dt,
	.field-label {
		color: var(--muted);
		font-size: 12px;
		font-weight: 500;
		line-height: 1.4;
	}
	.credential-value {
		display: flex;
		align-items: center;
		justify-content: space-between;
		gap: 10px;
		min-width: 0;
		margin: 0;
		padding: 7px 8px 7px 12px;
		border: 1px solid var(--line);
		border-radius: 8px;
		background: var(--field);
	}
	.credential-value code,
	.credential-url {
		min-width: 0;
		font-family: var(--font-tech);
		font-size: 12px;
		line-height: 1.5;
		color: var(--text);
		overflow-wrap: anywhere;
		user-select: all;
	}
	.credential-url {
		text-decoration: underline;
		text-decoration-color: var(--line-strong);
		text-underline-offset: 3px;
	}
	.credential-url:hover {
		color: var(--accent-soft);
		text-decoration-color: var(--accent-soft);
	}
	.copy-button {
		width: 28px;
		min-width: 28px;
		height: 28px;
		min-height: 28px;
		padding: 6px;
		flex-shrink: 0;
		border-radius: 6px;
	}
	.credential-unavailable {
		margin: 0;
		padding: 9px 12px;
		border: 1px dashed var(--line);
		border-radius: 8px;
		color: var(--muted);
		font-size: 12px;
		line-height: 1.5;
	}
	[role='alert'] {
		color: var(--accent-soft);
	}
	@media (max-width: 480px) {
		.portal-actions > button,
		.installer > button,
		.credentials-header-actions {
			width: 100%;
		}
		.credentials-header-actions > button {
			flex: 1 1 0;
		}
	}
</style>
