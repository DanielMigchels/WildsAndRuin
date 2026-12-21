import { test, expect } from '@playwright/test';
import { BARS, LOOP_SECONDS, STEPS, chordAt, sectionNames, stepInfo } from '../music.js';

test('the score is a four minute loop with six distinct sections', () => {
  expect(LOOP_SECONDS).toBe(240);
  expect(STEPS).toBe(BARS * 8);
  expect(sectionNames).toHaveLength(6);
  const lines = [];
  for (let section = 0; section < 6; section++) {
    let line = '';
    for (let step = 0; step < 16 * 8; step++) line += stepInfo(section * 128 + step).melody ?? '.';
    lines.push(line);
  }
  expect(new Set(lines).size).toBe(6);
  const progressions = new Set();
  for (let section = 0; section < 6; section++) progressions.add([0, 1, 2, 3].map(bar => chordAt(section * 16 + bar).root).join());
  expect(progressions.size).toBe(6);
});

test('every note stays in a musical range and the loop wraps seamlessly', () => {
  let melody = 0;
  for (let p = 0; p < STEPS; p++) {
    const info = stepInfo(p);
    for (const midi of [info.arp, info.melody, info.bell, info.bass, info.drive, ...(info.pad ?? [])].filter(n => n != null)) {
      expect(midi).toBeGreaterThanOrEqual(36);
      expect(midi).toBeLessThanOrEqual(88);
    }
    if (info.melody != null) melody++;
  }
  expect(melody).toBeGreaterThan(STEPS / 6);
  expect(stepInfo(STEPS).bar).toBe(0);
  expect(stepInfo(-1).bar).toBe(BARS - 1);
});
