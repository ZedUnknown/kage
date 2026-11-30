<script lang="ts">
	import Input from './Input.svelte';
	import type { HTMLInputAttributes } from 'svelte/elements';
	import Eye from '../icons/Eye.svelte';
	import EyeSlash from '../icons/EyeSlash.svelte';

	const uniqueId = $props.id();
	let {
		id = uniqueId,
		value = $bindable(''),
		type = 'text',
		required = true,
		readOnly = false,
		outerClassName = '',
		inputClassName = '',
		showButtonClassName = '',
		label,
		...inputProps
	}: Omit<HTMLInputAttributes, 'value' | 'type'> & {
		value?: string;
		type?: 'text' | 'password';
		readOnly?: boolean;
		outerClassName?: string;
		inputClassName?: string;
		showButtonClassName?: string;
		label?: string;
	} = $props();

	let show = $state(false);
</script>

<div class="sensitive-input {outerClassName}">
	<Input
		{...inputProps}
		{id}
		class={inputClassName}
		aria-label={label || inputProps['aria-label']}
		type={type === 'password' && !show ? 'password' : 'text'}
		bind:value
		required={required && !readOnly}
		readonly={readOnly || inputProps.readonly}
	/>
	{#if type === 'password'}
		<button
			class="icon-button {showButtonClassName}"
			type="button"
			aria-label={show ? 'Hide password' : 'Show password'}
			aria-pressed={show}
			aria-controls={id}
			disabled={inputProps.disabled}
			onclick={() => (show = !show)}
		>
			{#if show}<EyeSlash />{:else}<Eye />{/if}
		</button>
	{/if}
</div>

<style>
	.sensitive-input {
		position: relative;
		width: 100%;
		min-width: 0;
	}
	.sensitive-input:has(button) :global(input) {
		padding-inline-end: var(--field-height);
	}
	.sensitive-input button.icon-button {
		--toggle-size: calc(var(--field-height) - 4px);
		position: absolute;
		top: 50%;
		inset-inline-end: 2px;
		width: var(--toggle-size);
		min-width: var(--toggle-size);
		height: var(--toggle-size);
		min-height: var(--toggle-size);
		padding: 6px;
		transform: translateY(-50%);
	}
</style>
