/**
 * Electron main entry. One instance only; the shell (app.ts) does the rest.
 *
 * Environment:
 *   PAPAGAN_DATA_DIR     data directory (default: app.getPath('userData'))
 *   PAPAGAN_E2E          path of an E2E scenario JSON: the app drives itself and quits
 *   PAPAGAN_E2E_OUT      output directory of the E2E result and screenshots
 *   PAPAGAN_EXPORT_PATH  E2E only: export target instead of the save dialog
 *   PAPAGAN_SEED         E2E only: seed of a new bird
 *   PAPAGAN_HOME_DISPLAY "primary", "secondary" or a display id: display the stand lives on (remembered)
 *   PAPAGAN_MICROPHONE   "on" or "off": whether the bird hears the room (remembered; same as the tray entry)
 *   PAPAGAN_CAMERA       "on" or "off": whether the bird sees the room (remembered; same as the tray entry)
 *   PAPAGAN_CAMERA_NAME  part of the name of the camera that is the bird's eye, e.g. "Desk Cam" (remembered;
 *                        the eye then uses that camera and no other); "any" takes the choice back
 *   PAPAGAN_BIRD_SIZE    drawn length of the bird in DIP (remembered; same as the panel's size field)
 */
import { app } from 'electron';
import path from 'node:path';
import { Shell } from './app';
import { birdSizeFromRequest, cameraFromRequest, cameraNameFromRequest, microphoneFromRequest } from './logic/permissions';
import { E2ERunner } from './e2e';
import { LogFile } from './logfile';
import { registerSchemeEarly } from './security';
import { panelTabFromArgv } from './logic/validate';

const env = process.env;
const e2eScenario = env.PAPAGAN_E2E ? path.resolve(env.PAPAGAN_E2E) : null;
if (env.PAPAGAN_DATA_DIR) app.setPath('userData', path.resolve(env.PAPAGAN_DATA_DIR));
const seedRaw = e2eScenario && env.PAPAGAN_SEED ? Number(env.PAPAGAN_SEED) : Number.NaN;

app.setAppUserModelId('Papagan');
registerSchemeEarly();

if (!app.requestSingleInstanceLock()) {
  app.quit();
} else {
  let shell: Shell | null = null;
  // Started again while it runs: the panel opens, on the tab `--panel=<tab>` names (e.g. izle).
  app.on('second-instance', (_e, argv) => shell?.openPanel(panelTabFromArgv(argv)));
  // The bird lives on without any window being focused; quitting is done from the tray.
  app.on('window-all-closed', () => undefined);
  app
    .whenReady()
    .then(() => {
      shell = new Shell({
        dataDir: app.getPath('userData'),
        distDir: path.resolve(__dirname, '..'),
        e2e: e2eScenario !== null,
        exportPath: e2eScenario && env.PAPAGAN_EXPORT_PATH ? path.resolve(env.PAPAGAN_EXPORT_PATH) : null,
        seed: Number.isSafeInteger(seedRaw) && seedRaw > 0 ? seedRaw : undefined,
        homeDisplay: !e2eScenario && env.PAPAGAN_HOME_DISPLAY ? env.PAPAGAN_HOME_DISPLAY : null,
        microphone: e2eScenario ? null : microphoneFromRequest(env.PAPAGAN_MICROPHONE),
        camera: e2eScenario ? null : cameraFromRequest(env.PAPAGAN_CAMERA),
        cameraName: e2eScenario ? null : cameraNameFromRequest(env.PAPAGAN_CAMERA_NAME),
        birdSize: e2eScenario ? null : birdSizeFromRequest(env.PAPAGAN_BIRD_SIZE),
      });
      shell.start();
      if (e2eScenario) {
        const out = path.resolve(env.PAPAGAN_E2E_OUT ?? path.join(app.getPath('userData'), 'e2e'));
        void new E2ERunner(shell, e2eScenario, out).run();
      }
    })
    .catch((err: unknown) => {
      console.error('[papagan] start failed', err);
      // Started on its own the app has no console: the reason goes to the log file too.
      if (!e2eScenario) new LogFile(path.join(app.getPath('userData'), 'log')).write(`[papagan] start failed: ${err instanceof Error ? (err.stack ?? err.message) : String(err)}`);
      app.exit(1);
    });
}
