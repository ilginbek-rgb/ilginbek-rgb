/**
 * The `app://papagan/` origin that serves dist/renderer. Pure path resolution (no Electron).
 */
import path from 'node:path';

export const APP_SCHEME = 'app';
export const APP_HOST = 'papagan';
export const APP_ORIGIN = `${APP_SCHEME}://${APP_HOST}`;

/** Resolves `app://papagan/<rel>` to a file strictly inside `root`, or null (traversal, other host, bad encoding). */
export function resolveAppUrl(root: string, url: string): string | null {
  let u: URL;
  try {
    u = new URL(url);
  } catch {
    return null;
  }
  if (u.protocol !== `${APP_SCHEME}:` || u.host !== APP_HOST) return null;
  let rel: string;
  try {
    rel = decodeURIComponent(u.pathname);
  } catch {
    return null;
  }
  if (rel.includes('\0')) return null;
  const base = path.resolve(root);
  const file = path.resolve(base, `.${rel}`);
  return file.startsWith(base + path.sep) ? file : null;
}
