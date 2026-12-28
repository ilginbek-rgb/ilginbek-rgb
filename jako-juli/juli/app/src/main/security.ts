/**
 * Process-wide hardening: the `app://papagan/` protocol that serves only dist/renderer, a strict
 * CSP, no navigation, no new windows, every permission denied and every outbound request from a
 * renderer cancelled, so nothing can leave the machine.
 */
import { app, protocol, session } from 'electron';
import type { WebContents } from 'electron';
import { readFile } from 'node:fs/promises';
import path from 'node:path';
import { APP_ORIGIN, APP_SCHEME, resolveAppUrl } from './logic/appUrl';
import { allowsSenses } from './logic/permissions';

export { APP_ORIGIN };

const CSP = [
  "default-src 'self'",
  "script-src 'self'",
  "style-src 'self'",
  "img-src 'self' data:",
  "connect-src 'none'",
  "font-src 'none'",
  "object-src 'none'",
  "media-src 'none'",
  "base-uri 'none'",
  "form-action 'none'",
  "frame-ancestors 'none'",
].join('; ');

const MIME: Record<string, string> = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.map': 'application/json; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.png': 'image/png',
  '.svg': 'image/svg+xml',
};

/** Counters the E2E harness reports. */
export const securityStats = { blockedRequests: 0, deniedPermissions: 0, blockedNavigations: 0, blockedWindows: 0 };

/** Must run before `app.whenReady()`. */
export function registerSchemeEarly(): void {
  protocol.registerSchemesAsPrivileged([{ scheme: APP_SCHEME, privileges: { standard: true, secure: true, supportFetchAPI: true } }]);
}

export function installAppProtocol(rendererRoot: string): void {
  const root = path.resolve(rendererRoot);
  protocol.handle(APP_SCHEME, async (req) => {
    const file = resolveAppUrl(root, req.url);
    const mime = file ? MIME[path.extname(file).toLowerCase()] : undefined;
    if (!file || !mime) return new Response('Bulunamadı', { status: 404 });
    try {
      const body = await readFile(file);
      return new Response(body, { status: 200, headers: { 'content-type': mime, 'content-security-policy': CSP, 'x-content-type-options': 'nosniff' } });
    } catch {
      return new Response('Bulunamadı', { status: 404 });
    }
  });
}

function allowedRequest(url: string): boolean {
  return url.startsWith(`${APP_ORIGIN}/`) || url.startsWith('data:') || url.startsWith('blob:') || url.startsWith('devtools:');
}

/**
 * Session-level rules: deny every permission except sound capture for our own pages while
 * `micAllowed()` says the bird may hear and picture capture while `cameraAllowed()` says it may
 * see, and cancel every non-app request.
 */
export function hardenSession(micAllowed: () => boolean, cameraAllowed: () => boolean): void {
  const ses = session.defaultSession;
  ses.setPermissionRequestHandler((wc, permission, callback, details) => {
    const d = details as { mediaTypes?: unknown[]; requestingUrl?: string };
    const ok = allowsSenses(permission, d.mediaTypes, d.requestingUrl ?? wc?.getURL(), APP_ORIGIN, { microphone: micAllowed(), camera: cameraAllowed() });
    if (!ok) securityStats.deniedPermissions++;
    callback(ok);
  });
  ses.setPermissionCheckHandler((_wc, permission, requestingOrigin, details) => {
    const d = details as { mediaType?: unknown };
    return allowsSenses(permission, [d.mediaType], requestingOrigin.replace(/\/$/, ''), APP_ORIGIN, { microphone: micAllowed(), camera: cameraAllowed() });
  });
  ses.setDevicePermissionHandler(() => false);
  ses.webRequest.onBeforeRequest((details, callback) => {
    const ok = allowedRequest(details.url);
    if (!ok) securityStats.blockedRequests++;
    callback({ cancel: !ok });
  });
  app.on('web-contents-created', (_e, contents: WebContents) => {
    contents.on('will-navigate', (e) => {
      securityStats.blockedNavigations++;
      e.preventDefault();
    });
    contents.on('will-redirect', (e) => e.preventDefault());
    contents.on('will-attach-webview', (e) => e.preventDefault());
    contents.setWindowOpenHandler(() => {
      securityStats.blockedWindows++;
      return { action: 'deny' };
    });
  });
}

/** Common, locked-down web preferences of every window. */
export function securePrefs(preload: string): Electron.WebPreferences {
  return {
    preload,
    contextIsolation: true,
    sandbox: true,
    nodeIntegration: false,
    nodeIntegrationInWorker: false,
    webSecurity: true,
    allowRunningInsecureContent: false,
    experimentalFeatures: false,
    spellcheck: false,
    navigateOnDragDrop: false,
    safeDialogs: true,
  };
}

/** true when an IPC message comes from our own page (not from an injected frame). */
export function fromAppPage(url: string | undefined): boolean {
  return typeof url === 'string' && url.startsWith(`${APP_ORIGIN}/`);
}
