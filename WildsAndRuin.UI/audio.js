import { STEP, stepInfo } from './music.js';

// Adaptive score. music.js is a fixed four minute composition; this file schedules it ahead of time
// and fades stems in and out as the match changes (combat, work, depth, hunt, low health).
const AHEAD = .5;
const HUNT_START = 64 * 8;
let context, bus, music, fx, echo, noise, timer, next = 0, position = 0;
const stems = {};
const mood = {menu: true, layer: 0, combat: 0, work: 0, low: 0, ghost: false, hunt: false, cursed: false, over: false};
const seen = {match: null, hp: 0, swing: 0, cargo: 0, points: 0, hunt: false, halls: new Map()};
let spike = 0, burst = 0, lastMood = 0, wanted = {};

const hz = midi => 440 * 2 ** ((midi - 69) / 12);

export function enableAudio(settings) {
  if (!window.AudioContext) return;
  if (!context) {
    context = new AudioContext();
    const master = context.createDynamicsCompressor();
    master.threshold.value = -16; master.ratio.value = 3;
    master.connect(context.destination);
    bus = context.createBiquadFilter();
    bus.type = 'lowpass'; bus.frequency.value = 9000;
    music = context.createGain();
    fx = context.createGain();
    bus.connect(music).connect(master);
    fx.connect(master);
    echo = context.createGain();
    const delay = context.createDelay(1), feedback = context.createGain(), damp = context.createBiquadFilter(), wet = context.createGain();
    delay.delayTime.value = .375; feedback.gain.value = .34; damp.type = 'lowpass'; damp.frequency.value = 2400; wet.gain.value = .4;
    echo.connect(delay); delay.connect(damp); damp.connect(feedback).connect(delay); damp.connect(wet).connect(bus);
    for (const [name, send] of [['pad', .5], ['bass', 0], ['arp', .35], ['melody', .45], ['bell', .7], ['drums', 0], ['drone', .2], ['work', 0], ['heart', 0]]) {
      const gain = context.createGain(), amount = context.createGain();
      gain.gain.value = 0; amount.gain.value = send;
      gain.connect(bus); gain.connect(amount).connect(echo);
      stems[name] = gain;
    }
    noise = context.createBuffer(1, context.sampleRate, context.sampleRate);
    const data = noise.getChannelData(0);
    for (let i = 0; i < data.length; i++) data[i] = Math.random() * 2 - 1;
    timer = setInterval(pump, 100);
  }
  if (context.state === 'suspended') context.resume();
  music.gain.value = settings.music / 100;
  fx.gain.value = settings.fx / 100;
}

function voice(out, freq, at, length, wave, peak, attack = .01, glide = freq) {
  const osc = context.createOscillator(), env = context.createGain();
  osc.type = wave;
  osc.frequency.setValueAtTime(freq, at);
  if (glide !== freq) osc.frequency.exponentialRampToValueAtTime(glide, at + length);
  env.gain.setValueAtTime(.0001, at);
  env.gain.exponentialRampToValueAtTime(peak, at + attack);
  env.gain.exponentialRampToValueAtTime(.0001, at + length);
  osc.connect(env).connect(out);
  osc.start(at);
  osc.stop(at + length + .03);
}

function hiss(out, at, length, type, freq, peak, q = 1) {
  const source = context.createBufferSource(), filter = context.createBiquadFilter(), env = context.createGain();
  source.buffer = noise;
  filter.type = type; filter.frequency.value = freq; filter.Q.value = q;
  env.gain.setValueAtTime(peak, at);
  env.gain.exponentialRampToValueAtTime(.0001, at + length);
  source.connect(filter).connect(env).connect(out);
  source.start(at, Math.random() * .5);
  source.stop(at + length + .02);
}

function drone(out, midi, at, length) {
  const filter = context.createBiquadFilter();
  filter.type = 'lowpass'; filter.frequency.value = 260;
  filter.connect(out);
  voice(filter, hz(midi), at, length, 'sawtooth', .5, .9);
  voice(filter, hz(midi) * 1.006, at, length, 'sawtooth', .35, 1.1);
}

function targets() {
  const {menu, layer, combat, work, low, ghost, hunt, cursed, over} = mood;
  const under = layer < 0, high = layer > 0, dark = under || hunt || cursed, idle = menu || ghost || over;
  return {
    pad: over ? .1 : (ghost ? .24 : .17) * (1 - combat * .35),
    bass: idle ? 0 : .3 * (1 - low * .4),
    arp: over || ghost ? 0 : menu ? .05 : (under ? .06 : .08) + combat * .06,
    melody: over ? 0 : ghost ? .05 : menu ? .09 : (.12 - combat * .03 - (dark ? .02 : 0)) * (1 - low * .4),
    bell: ghost ? .1 : under ? .08 : high ? .1 : menu ? .04 : .015,
    drums: idle ? 0 : combat * .26 + (hunt ? .1 : 0),
    drone: idle ? 0 : under ? .14 : cursed ? .2 : hunt ? .16 : 0,
    work: idle ? 0 : work * .12 * (1 - combat),
    heart: idle ? 0 : low * .5,
    cutoff: over ? 900 : ghost ? 2600 : under ? 2200 : high ? 11000 : 9000 - low * 6500
  };
}

function apply() {
  wanted = targets();
  const at = context.currentTime;
  for (const name of Object.keys(stems)) stems[name].gain.setTargetAtTime(wanted[name], at, .9);
  bus.frequency.setTargetAtTime(wanted.cutoff, at, .9);
}

function play(info, at) {
  const length = STEP * 8, shift = mood.layer < 0 ? -12 : 0, {combat, hunt} = mood;
  if (info.pad && wanted.pad > .01) for (const midi of info.pad) {
    voice(stems.pad, hz(midi), at, length * 1.05, 'triangle', .5, .7);
    voice(stems.pad, hz(midi) * 1.004, at, length * 1.05, 'sine', .5, .9);
  }
  if (wanted.bass > .01) {
    const midi = combat > .45 ? info.drive : info.bass;
    if (midi != null) voice(stems.bass, hz(midi), at, STEP * (combat > .45 ? 1.4 : 3), 'triangle', .8, .02);
  }
  if (wanted.arp > .01) voice(stems.arp, hz(info.arp + shift), at, STEP * 2.2, shift ? 'sine' : 'triangle', .55, .008);
  if (wanted.melody > .01 && info.melody != null) {
    const freq = hz(info.melody + shift);
    voice(stems.melody, freq, at, STEP * 2.4, 'sine', .6, .05);
    voice(stems.melody, freq * 2, at, STEP * 1.4, 'triangle', .12, .05);
  }
  if (wanted.bell > .01 && info.bell != null) {
    const freq = hz(info.bell);
    voice(stems.bell, freq, at, 2.4, 'sine', .5, .004);
    voice(stems.bell, freq * 2.76, at, .9, 'sine', .15, .004);
  }
  if (wanted.drone > .01 && info.drone != null) drone(stems.drone, info.drone, at, length * 2);
  if (wanted.drums > .01) {
    if (combat > .2) {
      if (info.kick) voice(stems.drums, 130, at, .24, 'sine', 1, .004, 42);
      if (info.snare) hiss(stems.drums, at, .16, 'bandpass', 1900, .6, .8);
      if (info.step % 2) hiss(stems.drums, at, .05, 'highpass', 7000, .22);
    }
    if ((hunt || combat > .6) && info.taiko) voice(stems.drums, 95, at, .5, 'sine', 1, .006, 48);
  }
  if (wanted.work > .01 && (info.step === 2 || info.step === 6)) hiss(stems.work, at, .06, 'bandpass', 1500, .7, 3);
  if (wanted.heart > .01 && (info.step === 0 || info.step === 4)) {
    voice(stems.heart, 75, at, .2, 'sine', 1, .004, 45);
    voice(stems.heart, 65, at + .2, .22, 'sine', .7, .004, 40);
  }
}

function pump() {
  if (!context || context.state !== 'running') return;
  const now = context.currentTime;
  if (!next) { next = now + .1; apply(); }
  while (next < now) { next += STEP; position++; }
  while (next < now + AHEAD) { play(stepInfo(position), next); next += STEP; position++; }
}

function tone(freq, length, wave, peak, glide = freq, delay = 0) {
  if (!context || context.state !== 'running') return;
  voice(fx, freq, context.currentTime + delay, length, wave, peak, .024, glide);
}

export function sound(type) {
  if (type === 'hurt') tone(158, .33, 'triangle', .5, 42);
  else if (type === 'hit') tone(390, .16, 'triangle', .25, 68);
  else if (type === 'gain') tone(392, .45, 'sine', .28, 784);
  else if (type === 'win') [293.7, 349.2, 440, 587.3, 698.5].forEach((f, i) => { tone(f, 1.4 - i * .1, 'triangle', .3, f, i * .14); tone(f / 2, 1.6, 'sine', .2, f / 2, i * .14); });
  else if (type === 'lose') [293.7, 261.6, 233.1, 220, 146.8].forEach((f, i) => tone(f, 1.8, 'sine', .32, f * .99, i * .38));
  else tone(560, .12, 'sine', .16, 430);
}

export function score(data, id) {
  if (!context) return;
  const now = performance.now(), dt = Math.min(1, (now - lastMood) / 1000);
  if (dt < .15) return;
  lastMood = now;
  const me = data?.heroes?.find(h => h.id === id);
  if (!me) {
    Object.assign(mood, {menu: true, layer: 0, combat: 0, work: 0, low: 0, ghost: false, hunt: false, cursed: false, over: false});
    seen.match = null;
    spike = burst = 0;
    if (context.state === 'running' && next) apply();
    return;
  }
  const hunt = data.phase === 'hunt';
  if (seen.match !== data.common.id) {
    Object.assign(seen, {match: data.common.id, hp: me.hp, swing: me.swing, hunt: false,
      cargo: data.cargo.reduce((a, b) => a + b, 0), points: data.points, halls: new Map()});
    spike = burst = 0;
    position = 0;
  }
  if (hunt && !seen.hunt) position = HUNT_START;
  seen.hunt = hunt;
  if (me.hp < seen.hp) spike = 1;
  else if (me.swing > seen.swing) spike = Math.max(spike, .85);
  seen.hp = me.hp; seen.swing = me.swing;
  const cargo = data.cargo.reduce((a, b) => a + b, 0);
  if (cargo > seen.cargo || data.points > seen.points) burst = 1;
  seen.cargo = cargo; seen.points = data.points;
  for (const hall of data.halls) {
    const was = seen.halls.get(hall.id);
    if (was != null && hall.hp < was && hall.team === data.home) spike = Math.max(spike, .8);
    seen.halls.set(hall.id, hall.hp);
  }
  let threat = 0;
  if (!data.ghost) {
    for (const h of data.heroes) {
      if (h.id === id || h.team === data.team || h.hp <= 0 || h.layer !== data.layer) continue;
      const d = Math.hypot(h.x - me.x, h.y - me.y);
      threat = Math.max(threat, d < 6 ? 1 : d < 13 ? .55 : 0);
    }
    for (const e of data.things) {
      if (e.kind !== 'Demon' && e.kind !== 'Den') continue;
      const d = Math.hypot(e.x - me.x, e.y - me.y);
      threat = Math.max(threat, d < 9 ? .75 : 0);
    }
  }
  spike = Math.max(0, spike - dt / 7);
  burst = Math.max(0, burst - dt / 8);
  const fraction = me.max ? me.hp / me.max : 1;
  Object.assign(mood, {
    menu: false, layer: data.layer, combat: Math.max(threat, spike), work: burst,
    low: data.ghost || fraction >= .35 ? 0 : 1 - fraction / .35,
    ghost: data.ghost, hunt, cursed: data.team === 2, over: data.phase === 'end'
  });
  if (context.state === 'running' && next) apply();
}
