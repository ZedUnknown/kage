import { json } from '@sveltejs/kit';
import type { RequestHandler } from './$types';
import { createSession, login, register, rateLimit } from '#lib/server/auth.ts';
import { pool } from '#lib/server/db/postgres.ts';
import { digest } from '#lib/server/security.ts';
import { readBody, failure } from '#lib/server/http.ts';

export const POST: RequestHandler = async (event) => {
	const { action } = event.params;
	if (!['register', 'login', 'logout'].includes(action)) {
		return json({ error: 'Not found' }, { status: 404 });
	}

	try {
		await rateLimit(`auth-ip:${event.getClientAddress()}`, 30, 900);
		const input = await readBody(event.request);

		if (action === 'logout') {
			await pool.query('DELETE FROM kage_sessions WHERE token_hash=$1', [
				digest(event.cookies.get('kage_session') || '')
			]);
			event.cookies.delete('kage_session', { path: '/' });

			return json({ ok: true });
		}

		const userId = action === 'register' ? await register(input) : await login(input);
		event.cookies.set('kage_session', await createSession(userId), {
			path: '/',
			httpOnly: true,
			sameSite: 'lax',
			maxAge: 7 * 86400,
			secure: event.url.protocol === 'https:' || process.env.NODE_ENV === 'production'
		});

		return json({ ok: true });
	} catch (error) {
		return failure(error);
	}
};
