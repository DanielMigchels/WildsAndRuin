// Composition for the adaptive score: a 240 second loop of 96 bars at 96 BPM in D minor.
// Six sixteen-bar sections each repeat a four-chord progression with varied arpeggios and a generated melody.
// This module is pure data; audio.js decides which layers to play and how loudly.
export const BPM = 96;
export const STEP = 60 / BPM / 2;
export const BARS = 96;
export const STEPS = BARS * 8;
export const LOOP_SECONDS = STEPS * STEP;

const minor = [0, 3, 7], major = [0, 4, 7];
const sections = [
  [[0, minor], [8, major], [3, major], [10, major]],
  [[0, minor], [5, minor], [8, major], [7, major]],
  [[3, major], [10, major], [0, minor], [8, major]],
  [[5, minor], [0, minor], [1, major], [7, major]],
  [[0, minor], [10, major], [8, major], [10, major]],
  [[8, major], [5, minor], [0, minor], [7, major]]
];
export const sectionNames = ['Dawn', 'Road', 'Rise', 'Shadow', 'Ruin', 'Return'];
const scale = [0, 2, 3, 5, 7, 8, 10];
const rhythms = [
  [1, 0, 0, 1, 0, 1, 0, 0], [1, 0, 1, 0, 0, 1, 0, 1], [1, 0, 0, 0, 1, 0, 1, 0],
  [1, 0, 0, 1, 0, 0, 1, 0], [0, 0, 1, 0, 1, 0, 0, 0], [1, 0, 1, 1, 0, 0, 1, 0]
];
const arps = [[0, 1, 2, 3, 2, 1, 2, 1], [0, 2, 1, 3, 0, 2, 3, 2], [0, 1, 2, 1, 3, 2, 1, 2]];
const calmBass = [[0, null, null, null, 7, null, 0, null], [0, null, 7, null, 0, null, 5, null]];
const driveBass = [0, 0, 12, 0, 0, 12, 0, 7];
const kick = [1, 0, 0, 1, 1, 0, 0, 0], snare = [0, 0, 1, 0, 0, 0, 1, 0], taiko = [1, 0, 0, 0, 0, 1, 0, 0];
const bells = [1, 0, 0, 1, 0, 0, 1, 0];

function random(seed) {
  let a = seed >>> 0;
  return () => {
    a = (a + 0x6D2B79F5) >>> 0;
    let t = Math.imul(a ^ (a >>> 15), a | 1);
    t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export function chordAt(bar) {
  const [root, intervals] = sections[Math.floor(bar / 16) % sections.length][bar % 4];
  return {root, intervals, dominant: root === 7 && intervals === major};
}

function pool(chord) {
  const tones = chord.intervals.map(i => (chord.root + i) % 12);
  const rels = scale.map(s => chord.dominant && s === 10 ? 11 : s);
  const notes = [];
  for (let midi = 62; midi <= 86; midi++) {
    const rel = (midi - 62) % 12;
    if (rels.includes(rel) || tones.includes(rel)) notes.push({midi, chord: tones.includes(rel)});
  }
  return notes;
}

function buildMelody() {
  const line = new Array(STEPS).fill(null);
  let previous = 74;
  for (let bar = 0; bar < BARS; bar++) {
    const sec = Math.floor(bar / 16), local = bar % 16, rep = Math.floor(local / 4);
    if (local % 4 === 3 && rep % 2 === 0 || sec === 3 && local % 2 === 1) continue;
    const roll = random(sec * 977 + local * 131 + 7), rhythm = rhythms[Math.floor(roll() * rhythms.length)];
    const notes = pool(chordAt(bar));
    for (let step = 0; step < 8; step++) {
      if (!rhythm[step]) continue;
      const options = (step === 0 || step === 4 ? notes.filter(n => n.chord) : notes)
        .sort((a, b) => Math.abs(a.midi - previous) - Math.abs(b.midi - previous)).slice(0, 3);
      previous = options[Math.floor(roll() * options.length)].midi;
      line[bar * 8 + step] = previous;
    }
  }
  return line;
}
const melody = buildMelody();

export function stepInfo(position) {
  const p = ((position % STEPS) + STEPS) % STEPS;
  const bar = Math.floor(p / 8), step = p % 8, section = Math.floor(bar / 16);
  const chord = chordAt(bar), third = chord.intervals[1];
  const offsets = [0, third, 7, 12];
  const bass = calmBass[section % 2][step];
  const arp = 62 + chord.root + offsets[arps[section % arps.length][step]];
  const bell = 74 + chord.root + offsets[(bar + step) % 3];
  return {
    bar, step, section, chord,
    pad: step === 0 ? chord.intervals.map(i => 50 + chord.root + i) : null,
    bass: bass == null ? null : 38 + chord.root + bass,
    drive: 38 + chord.root + driveBass[step],
    arp: arp > 79 ? arp - 12 : arp,
    melody: melody[p],
    bell: bells[step] ? (bell > 86 ? bell - 12 : bell) : null,
    kick: kick[step], snare: snare[step], taiko: taiko[step],
    drone: step === 0 && bar % 2 === 0 ? 26 + chord.root : null
  };
}
