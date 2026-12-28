/**
 * GÖZ-2a (22 December 2026): the eye uses the middle 4:3 of a wider picture, so every grid keeps the
 * geometry of a 4:3 picture; and it writes what the camera says it delivers and could deliver.
 */
import { describe, expect, it } from 'vitest';
import { cameraReport, pictureFrame } from '../../src/renderer/overlay/eye';

describe('the eye: the 4:3 part of the picture', () => {
  it('takes a 4:3 picture whole', () => {
    expect(pictureFrame(640, 480)).toEqual({ x: 0, y: 0, w: 640, h: 480 });
    expect(pictureFrame(960, 720)).toEqual({ x: 0, y: 0, w: 960, h: 720 });
  });
  it('takes the middle 960 x 720 of a 1280 x 720 picture', () => {
    expect(pictureFrame(1280, 720)).toEqual({ x: 160, y: 0, w: 960, h: 720 });
  });
  it('takes the middle rows of a taller picture', () => {
    expect(pictureFrame(640, 640)).toEqual({ x: 0, y: 80, w: 640, h: 480 });
  });
  it('gives nothing for a picture of no size', () => {
    expect(pictureFrame(0, 720).w).toBe(0);
  });
});

describe("the eye: the camera's report", () => {
  it('writes the settings and the capabilities as numbers', () => {
    const line = cameraReport({ width: 1280, height: 720, aspectRatio: 1.7777777, frameRate: 15, resizeMode: 'none' }, { width: { min: 1, max: 1280 }, height: { min: 1, max: 720 }, aspectRatio: { min: 0.001, max: 1280 }, frameRate: { min: 1, max: 30 }, resizeMode: ['none', 'crop-and-scale'] });
    expect(line).toBe('settings 1280x720, aspect 1.778, 15 frames/s, resize none; capabilities width 1-1280, height 1-720, aspect 0.001-1280, frames/s 1-30, resize none/crop-and-scale');
  });
  it('writes ? for what the camera does not say', () => {
    expect(cameraReport(undefined, undefined)).toBe('settings ?x?, aspect ?, ? frames/s, resize ?; capabilities width ?, height ?, aspect ?, frames/s ?, resize ?');
  });
});
