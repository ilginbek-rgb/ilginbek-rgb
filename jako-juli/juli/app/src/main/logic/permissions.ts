/**
 * The only permissions the app ever grants: sound capture and picture capture for its own
 * pages, each only while that sense of the bird is switched on. Pure (no Electron import).
 */
import { CAMERA_NAME_MAX } from '../../shared/ipc';

export function allowsSenses(
  permission: string,
  mediaTypes: readonly unknown[] | undefined,
  url: string | undefined,
  appOrigin: string,
  enabled: { microphone: boolean; camera: boolean },
): boolean {
  if (permission !== 'media') return false;
  if (typeof url !== 'string' || !(url === appOrigin || url.startsWith(`${appOrigin}/`))) return false;
  return (
    Array.isArray(mediaTypes) &&
    mediaTypes.length > 0 &&
    mediaTypes.every((t) => (t === 'audio' && enabled.microphone) || (t === 'video' && enabled.camera))
  );
}

/** Sound capture alone (the camera switched off). */
export function allowsMicrophone(
  permission: string,
  mediaTypes: readonly unknown[] | undefined,
  url: string | undefined,
  appOrigin: string,
  enabled: boolean,
): boolean {
  return allowsSenses(permission, mediaTypes, url, appOrigin, { microphone: enabled, camera: false });
}

/** Start-up request for the ear (`PAPAGAN_MICROPHONE`): "on" or "off"; anything else is no request. */
export function microphoneFromRequest(raw: string | undefined): boolean | null {
  return raw === 'on' ? true : raw === 'off' ? false : null;
}

/** Start-up request for the eye (`PAPAGAN_CAMERA`): "on" or "off"; anything else is no request. */
export function cameraFromRequest(raw: string | undefined): boolean | null {
  return raw === 'on' ? true : raw === 'off' ? false : null;
}

/**
 * Start-up request for which camera is the eye (`PAPAGAN_CAMERA_NAME`): part of the camera's
 * name; "any" takes the choice back (the system's own camera first, then any other). Nothing
 * or blanks: no request.
 */
export function cameraNameFromRequest(raw: string | undefined): string | null {
  if (raw === undefined) return null;
  const name = raw.trim();
  if (name === '' || name.length > CAMERA_NAME_MAX) return null;
  return name.toLowerCase() === 'any' ? '' : name;
}

/** Start-up request for the bird's drawn length (`PAPAGAN_BIRD_SIZE`, DIP): a positive number, or no request. */
export function birdSizeFromRequest(raw: string | undefined): number | null {
  if (raw === undefined || raw.trim() === '') return null;
  const n = Number(raw);
  return Number.isFinite(n) && n > 0 ? n : null;
}
