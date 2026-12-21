import * as T from 'three';
import { mergeGeometries } from 'three/addons/utils/BufferGeometryUtils.js';

const PI = Math.PI;
const colors = ['#278aea', '#ffb826', '#f24436'];
const box = new T.BoxGeometry(), rock = new T.DodecahedronGeometry(1, 0);
const shape = new T.MeshLambertMaterial({ vertexColors: true, flatShading: true });
const models = new Map();
function random(seed) {
  let n = seed | 0;
  return () => ((n = Math.imul(n, 1664525) + 1013904223 | 0) >>> 0) / 4294967296;
}

// Bake the colored parts of each miniature into one reusable draw call.
function model(kind, team = -1, weapon = 'Sword') {
  const key = `${kind}:${team}:${weapon}`;
  if (models.has(key)) return new T.Mesh(models.get(key), shape);
  const parts = [], flag = colors[team] || '#b33e22', timber = '#804932', stone = '#b3a78d';
  function part(base, color, x, y, z, w, h, d, tilt = 0, yaw = 0) {
    const g = base.index ? base.toNonIndexed() : base.clone();
    g.deleteAttribute('uv');
    g.scale(w, h, d).rotateZ(tilt).rotateY(yaw).translate(x, y, z);
    const c = new T.Color(color), data = new Float32Array(g.attributes.position.count * 3);
    for (let i = 0; i < data.length; i += 3) c.toArray(data, i);
    g.setAttribute('color', new T.BufferAttribute(data, 3));
    parts.push(g);
  }
  const cube = (...a) => part(box, ...a);
  const gem = (...a) => part(rock, ...a);
  const cone = (color, x, y, z, r, height, sides = 6) =>
    part(new T.ConeGeometry(1, 1, sides), color, x, y, z, r, height, r);
  const banner = (x, y, z) => {
    cube('#482a21', x, y, z, .055, 1.8, .055);
    cube(flag, x + .48, y + .55, z, 1, .57, .06);
    cube('#ffdd88', x + .28, y + .55, z + .04, .23, .23, .03, PI / 4);
    gem('#ffcc60', x, y + .94, z, .09, .14, .09);
  };
  const roof = team === 0 ? '#265678' : team === 1 ? '#b96926' : '#974631';
  const tower = (x, z, y) => {
    cube(stone, x, y / 2, z, 1, y, 1);
    cube('#706358', x, y, z, 1.18, .28, 1.18);
    cube('#2d2529', x, y - .44, z + .51, .18, .42, .03);
    cone(roof, x, y + .88, z, .99, 1.65, 4);
  };
  switch (kind) {
    case 'Tree': case 'Pine':
      cube(timber, 0, .54, 0, .27, 1.1, .27);
      for (let i = 0; i < 3; i++) cone((kind === 'Tree' ? ['#245543','#40814c','#76a74e'] :
        ['#173e3f','#24594d','#447b58'])[i], 0, 1.15 + i * .59, 0, 1 - .18 * i, 1.65, 7);
      break;
    case 'Hall': case 'Store': case 'Blacksmith': case 'Forge': case 'Workshop':
      cube(timber, 0, .85, 0, 2.8, 1.7, 2.3);
      cube('#bb8956', 0, 1, 0, 2.87, 1.32, 2.35);
      for (const x of [-1.3, -.5, .5, 1.3]) cube('#69412e', x, .88, 1.19, .14, 1.78, .14);
      for (const s of [-1, 1]) {
        cube(roof, s * .86, 2.17, 0, 2.2, .21, 2.9, -s * .58);
        cube('#ffcf68', s * .9, 1, 1.2, .36, .46, .06);
      }
      cube('#40261f', 0, .59, 1.21, .8, 1.2, .1);
      cube(stone, .85, 2.22, -.6, .4, 1.6, .45);
      if (kind === 'Hall') { tower(-1.55, -.55, 2.8); tower(1.55, -.55, 2.8); }
      if (kind === 'Workshop') {
        for (const x of [-1.1,1.1]) gem('#4a3120',x,.54,1.35,.62,.62,.14);
        cube('#e4ad52',0,1.55,1.28,1.25,.2,.16);
      }
      banner(0, 3.08, 0);
      break;
    case 'Lookout': case 'Turret': case 'Watchtower': case 'Overlook':
      tower(0, 0, 2.4); banner(0, 4, 0); break;
    case 'Ballista':
      cube(stone, 0, .9, 0, 1.25, 1.8, 1.25);
      cube('#706358', 0, 1.82, 0, 1.5, .24, 1.5);
      cube(timber, 0, 2.2, .05, .22, .22, 1.7);
      cube(timber, 0, 2.2, .75, 2.1, .13, .15);
      cube('#d8dde0', 0, 2.38, .35, .09, .09, 1.7);
      cone('#ced8dd', 0, 2.38, 1.3, .13, .4, 4);
      cube('#2d2529', 0, 1.1, .64, .26, .6, .04);
      banner(-.5, 2.6, -.4);
      break;
    case 'House':
      cube('#bb8956', 0, .6, 0, 1.9, 1.2, 1.55);
      cube(timber, 0, .08, 0, 2.05, .16, 1.7);
      for (const s of [-1, 1]) cube(roof, s * .55, 1.5, 0, 1.45, .17, 1.95, -s * .62);
      cube('#40261f', 0, .5, .79, .5, .95, .06);
      cube('#ffcf68', .62, .8, .79, .3, .3, .06);
      cube(stone, -.65, 1.75, -.35, .3, .9, .3);
      cube(flag, .88, 1.3, .8, .26, .5, .05);
      break;
    case 'Barracks':
      cube(timber, 0, .08, 0, 2.7, .16, 1.9);
      cube('#a7754a', 0, .75, 0, 2.5, 1.5, 1.7);
      for (const s of [-1, 1]) cube(roof, 0, 1.75, s * .5, 1.15, .18, 2.75, s * .55, PI / 2);
      cube('#40261f', 0, .55, .86, .7, 1.1, .06);
      for (const x of [-.85, .85]) {
        cube('#cfdade', x, 1, .9, .08, .75, .05, x > 0 ? .6 : -.6);
        cube('#cfdade', x, 1, .9, .08, .75, .05, x > 0 ? -.6 : .6);
        gem(flag, x, .95, .93, .24, .3, .05);
      }
      banner(1.15, 1.5, -.6);
      break;
    case 'Grunt': case 'Warrior':
      for (const s of [-1, 1]) cube('#432c22', s * .12, .14, 0, .16, .28, .18);
      cube(flag, 0, .45, 0, .42, .45, .32);
      gem('#d9b98e', 0, .86, 0, .27, .26, .25);
      if (kind === 'Warrior') {
        cone('#8d969b', 0, 1.04, 0, .25, .26, 6);
        cube('#cfdade', .32, .78, .12, .07, .7, .07, -.35);
        cube('#6c4a2d', .26, .48, .1, .2, .05, .07, -.35);
        gem(flag, -.27, .5, .1, .08, .32, .28);
        gem('#e8d9a8', -.31, .5, .1, .03, .1, .1);
        break;
      }
      cone('#c9a46a', 0, 1.06, 0, .22, .22, 6);
      cube(timber, .3, .55, .1, .07, .75, .07, -.25);
      cube('#cfdade', .38, .92, .1, .26, .1, .07, -.25);
      if (weapon === 'load') {
        gem('#a98354', 0, .6, -.28, .3, .3, .22);
        cube('#6c4a2d', 0, .78, -.28, .18, .06, .16);
      }
      break;
    case 'Ram': case 'Catapult':
      cube(timber,0,.42,0,1.35,.28,2.15);
      for (const x of [-.73,.73]) for (const z of [-.75,.75]) {
        gem('#392d29',x,.38,z,.19,.42,.42);
        gem('#cc985e',x*1.16,.38,z,.08,.15,.15);
      }
      for (const x of [-.57,.57]) cube(timber,x,1,0,.17,1.32,.21);
      if (kind === 'Ram') {
        cube('#cc8d4d',0,1,.1,.44,.46,2.65);
        cube('#ced8dd',0,1,1.48,.54,.55,.35);
        cube(flag,0,1.68,0,1.47,.16,1.86);
      } else {
        cube(flag,0,1.47,0,1.35,.2,.26);
        cube(timber,0,1.45,0,.2,2.3,.22,-.43);
        gem('#504844',.51,2.5,0,.41,.39,.4);
      }
      break;
    case 'Farm':
      cube('#693e27',0,.08,0,2,.16,2);
      for (const x of [-.7,0,.7]) for (const z of [-.72,-.24,.24,.72]) {
        cube('#76a849',x,.36,z,.09,.65,.09);
        gem('#eabb4d',x,.7,z,.18,.29,.16);
      }
      banner(-.9,1,-.9);
      break;
    case 'Stone wall':
      cube('#86847d',0,.85,0,2.04,1.7,.68);
      for (const x of [-.78,0,.78]) cube(stone,x,1.8,0,.48,.42,.72);
      cube(flag,0,1,.36,.36,.75,.06);
      break;
    case 'Gate':
      for (const x of [-.9,.9]) cube(timber,x,1,0,.32,2.1,.66);
      cube(flag,0,2.03,0,2.18,.35,.68);
      break;
    case 'Barricade':
      for (const x of [-.68,0,.68]) for (const s of [-1,1]) cube(timber,x,.54,0,.17,1.55,.22,s*.55);
      cube(flag,0,.58,0,2.18,.24,.26);
      break;
    case 'Wall': case 'Sawmill': case 'Collapse':
      for (let i = -2; i <= 2; i++) {
        cube(timber, i * .42, .73, 0, .4, 1.46, .6);
        cone('#d8ae72', i * .42, 1.66, 0, .29, .42, 4);
      }
      cube(flag, 0, .78, .32, 2.18, .19, .1);
      break;
    case 'Hero': case 'Demon': case 'Den': case 'Dummy': {
      const beast = kind !== 'Hero';
      const cloak = beast ? '#802e3f' : flag;
      for (const s of [-1, 1]) {
        cube('#432c22', s * .18, .2, 0, .25, .4, .29);
        gem('#a6b4b9', s * .36, .78, 0, .2, .18, .23);
        if (beast) cone('#ffd89a', s * .24, 1.46, 0, .1, .6);
      }
      cube(cloak, 0, .66, 0, .62, .67, .45);
      cube('#412a28', 0, .5, 0, .65, .13, .48);
      cube(cloak, 0, .6, -.25, .76, .85, .13);
      gem(team === 2 || beast ? '#352433' : '#d4d5ba', 0, 1.15, 0, .45, .44, .41);
      cube('#1b2028', 0, 1.12, .34, .55, .17, .08);
      cube('#ffe174', 0, 1.11, .39, .34, .055, .04);
      cube(cloak, 0, 1.55, -.04, .14, .25, .46);
      cube('#ffce6d', -.53, .62, .36, .46, .58, .12);
      cube(cloak, -.53, .62, .43, .35, .45, .05);
      if (/bow/i.test(weapon)) {
        for (const s of [-1,1]) cube('#c98945', .55, .92 + s * .33, .3, .1, .78, .1, -.4 * s);
        cube('#fff2cb', .69, .92, .3, .018, 1.35, .02);
      } else if (/axe/i.test(weapon)) {
        cube(timber, .67, 1.03, .27, .1, 1.5, .12, -.24);
        cube('#cfdade', .83, 1.57, .27, .68, .36, .18, -.24);
      } else if (team === 2) {
        cube('#422929', .61, .98, .23, .12, 1.52, .12);
        gem('#ff4922', .61, 1.84, .23, .23, .32, .23);
      } else {
        const knife = /knife/i.test(weapon);
        cube('#ebeeef', .62, knife ? .83 : 1.03, .27, .12, knife ? .53 : 1, .12, -.17);
        cube('#da9748', .55, .67, .27, .45, .1, .16);
      }
      break;
    }
    case 'Horse':
      for (const x of [-.21, .21]) for (const z of [-.43, .43]) cube('#543122', x, .44, z, .16, .85, .16);
      gem('#a66039', 0, .89, 0, .47, .48, .93);
      cube('#955330', 0, 1.31, .54, .48, .88, .53);
      cube('#c48047', 0, 1.6, .8, .45, .41, .78);
      cube(flag, 0, 1.11, -.12, .9, .26, .57);
      break;
    case 'Cave': case 'Exit': case 'Incline': case 'Descent':
      for (const x of [-1, 1]) gem('#766c64', x, .8, 0, .65, 1.25, .8);
      // A tall pennant keeps the way up and down visible above the treeline.
      cube('#482a21', -1.3, 2.9, -.6, .09, 5.8, .09);
      cube('#7ee6ff', -.85, 5.35, -.6, .95, .52, .05);
      gem('#fff0a0', -1.3, 5.95, -.6, .14, .18, .14);
      if (kind === 'Cave' || kind === 'Exit') gem('#928379', 0, 1.94, 0, 1.65, .58, .86);
      else for (let i = 0; i < 8; i++) {
        const step = kind === 'Incline' ? i : 7-i;
        cube(i%2 ? '#c4b28d':'#b29e7d',0,.095*step,1.45-.42*i,2.1,.18+.19*step,.45);
        for (const x of [-1.13,1.13]) gem('#726d5d',x,.16*step,1.45-.42*i,.34,.42,.36);
      }
      break;
    case 'Berry': case 'Mushroom': case 'Bloom': case 'Grove':
      gem('#517a37', 0, .33, 0, .68, .52, .7);
      for (const x of [-.35, 0, .35]) gem(kind === 'Berry' ? '#e94835' : '#ecc3fa', x, .73, Math.sin(x * 9), .17, .2, .17);
      break;
    case 'Loot': case 'Book':
      cube('#785037', 0, .28, 0, .86, .57, .69);
      cube(kind === 'Book' ? '#ef2634' : '#f3bd4b', 0, .59, 0, .95, .18, .78);
      cube('#f9cf80', 0, .39, .37, .17, .2, .05);
      break;
    case 'Boulder':
      gem('#85848a', 0, .3, 0, .9, .55, .75);
      gem('#6f6e75', .5, .2, .25, .5, .38, .45);
      gem('#9a9aa0', -.3, .5, -.1, .38, .3, .34);
      break;
    default:
      gem('#757278', 0, .24, 0, .85, .57, .68);
      for (const x of [-.29, .17]) gem(kind === 'Ore' ? '#d69752' : '#73e9fb', x, .52, .1, .23, .64, .28, x);
  }
  const geometry = mergeGeometries(parts);
  models.set(key, geometry);
  return new T.Mesh(geometry, shape);
}

function ground(scene, tiles) {
  const mesh = new T.InstancedMesh(box, new T.MeshLambertMaterial(), tiles.length);
  const mat = new T.Matrix4();
  tiles.forEach(([x, y, z, c, w = 1.01, h = 1, d = 1.01], i) => {
    mesh.setMatrixAt(i, mat.makeScale(w, h, d).setPosition(x, y - h / 2, z));
    mesh.setColorAt(i, new T.Color(c));
  });
  scene.add(mesh);
  return mesh;
}

function place(scene, kind, team, x, y, z, scale = 1, weapon) {
  const obj = model(kind, team, weapon);
  obj.position.set(x, y, z);
  obj.scale.setScalar(scale);
  scene.add(obj);
  return obj;
}

function landscape() {
  const scene = new T.Scene(), rng = random(Date.now());
  const cam = new T.PerspectiveCamera(46, 1, .1, 200);
  scene.fog = new T.FogExp2('#e6b586', .024);
  scene.background = new T.Color('#ffd599');
  const sun = new T.DirectionalLight('#ffdc99', 2.9);
  sun.position.set(8, 10, -6);
  scene.add(new T.HemisphereLight('#ffe9c5', '#bf8874', 1.64), sun);
  const sky = new T.Mesh(new T.SphereGeometry(145, 36, 24), new T.ShaderMaterial({
    side: T.BackSide,
    vertexShader: `varying vec3 v; void main(){v=position;gl_Position=projectionMatrix*modelViewMatrix*vec4(position,1.);}`,
    fragmentShader: `varying vec3 v; void main(){
      vec3 n=normalize(v);float h=smoothstep(-.02,.48,n.y);
      vec3 c=mix(vec3(1.,.66,.30),vec3(.12,.35,.50),h);
      float s=distance(n,normalize(vec3(.25,.12,-1.)));
      gl_FragColor=vec4(c+vec3(1.,.66,.29)*(.5*exp(-s*8.)+1.-smoothstep(.048,.05,s)),1.);
      #include <colorspace_fragment>
    }`
  }));
  scene.add(sky);
  for (let i = 0; i < 48; i++) {
    const mountain = new T.Mesh(new T.ConeGeometry(8 + rng() * 16, 12 + rng() * 32, 6),
      new T.MeshLambertMaterial({color: i % 2 ? '#335865' : '#514959', flatShading: true}));
    mountain.position.set(rng() * 160 - 80, -4, -33 - rng() * 48);
    scene.add(mountain);
  }
  const tiles = [[0, -.35, -4, '#3a8990', 140, 1, 140]];
  for (let x = -34; x < 35; x++) for (let z = -30; z <= 21; z++) {
    const hill = Math.max(4.5 - Math.hypot(x - 8, z + 4) * .48, (z - 10) * .42, (Math.abs(x) - 14) * .45);
    const y = Math.round((hill + rng() * .55) * 3) / 3;
    if (y < -.35) continue;
    tiles.push([x, y, z, y < .3 ? '#b8a36c' : rng() > .5 ? '#627539' : '#7c8c47', 1.02, 8, 1.02]);
    if (y > .1 && rng() < .19 && Math.hypot(x - 8, z + 4) > 5 && (z < 9 || Math.abs(x) > 8))
      place(scene, rng() > .5 ? 'Tree' : 'Pine', -1, x, y, z, .45 + rng() * 1.55);
  }
  ground(scene, tiles);
  place(scene, 'Hall', 0, 8, 4, -4, 1.75);
  place(scene, 'Turret', 0, 12, 2.3, -2, 1.1);
  place(scene, 'Store', 0, 5, 2.6, -1, 1);
  place(scene, 'Hero', 0, 4.1, 2.1, 14, 1.4).rotation.y = 2.85;
  place(scene, 'Pine', -1, 8.4, 1.7, 14, 2.9);
  const sparks = [];
  for (let i = 0; i < 65; i++) {
    const m = new T.Mesh(rock, new T.MeshBasicMaterial({color: '#ffe799'}));
    m.scale.setScalar(.013 + rng() * .025);
    m.position.set(rng() * 28 - 14, rng() * 6 + 1, rng() * 15 + 2);
    sparks.push(m);
    scene.add(m);
  }
  return {scene, cam, animate(t, aspect) {
    cam.aspect = aspect;
    cam.updateProjectionMatrix();
    cam.position.set(Math.sin(t * .08) * 1.4, 6.7 + .16 * Math.sin(t * .19), 23);
    cam.lookAt(aspect < 1.1 ? 6 : -1.6, 4.4, 0);
    sparks.forEach((m, i) => { m.position.y += Math.sin(i + t) * .003; });
  }};
}

export function createScene(canvas) {
  const renderer = new T.WebGLRenderer({canvas, antialias: true, powerPreference: 'high-performance'});
  const menu = landscape();
  const scene = new T.Scene(), camera = new T.OrthographicCamera(-12, 12, 9, -9, .1, 120);
  const light = new T.DirectionalLight('#fff0cb', 2.1), ambient = new T.HemisphereLight('#fffae2', '#8c7799', 1.7);
  light.position.set(-9, 16, 8);
  scene.add(light, ambient);
  const ring = new T.Mesh(new T.RingGeometry(.73, .82, 36), new T.MeshBasicMaterial({color: '#fff4aa', side:T.DoubleSide, depthTest:false}));
  ring.rotation.x = -PI / 2;
  ring.renderOrder = 5;
  scene.add(ring);
  const arrow = new T.Mesh(new T.ConeGeometry(.19, .52, 3), new T.MeshBasicMaterial({color:'#fff4aa', depthTest:false}));
  arrow.renderOrder = 5;
  scene.add(arrow);
  const pieces = new Map(), particles = [], effects = [], fading = [];
  const harvest = new Set(['Tree', 'Ore', 'Crystal', 'Berry', 'Mushroom', 'Bloom']);
  const shadow = new T.Mesh(new T.CircleGeometry(.68, 12), new T.MeshBasicMaterial({color:'#142428', transparent:true, opacity:.3, depthWrite:false}));
  shadow.rotation.x = -PI / 2;
  const spark = new T.Mesh(rock, new T.MeshBasicMaterial({color:'#ffb257'}));
  let floor, layer, width, height, ratio, focus, latest, last = 0;
  function resize(quality) {
    if (width === innerWidth && height === innerHeight && ratio === quality) return;
    width = innerWidth; height = innerHeight; ratio = quality;
    renderer.setPixelRatio(Math.min(devicePixelRatio, quality));
    renderer.setSize(width, height, false);
    const w = Math.min(12, 9 * width / height), h = w / width * height;
    Object.assign(camera, {left:-w, right:w, top:h, bottom:-h});
    camera.updateProjectionMatrix();
  }
  const decor = [];
  const edges = [[1, 0], [-1, 0], [0, 1], [0, -1]];
  function instanced(geometry, spots) {
    const mesh = new T.InstancedMesh(geometry, shape, spots.length), m = new T.Matrix4(), q = new T.Quaternion();
    spots.forEach(([x, y, z, s, yaw], i) => {
      q.setFromAxisAngle(new T.Vector3(0, 1, 0), yaw);
      mesh.setMatrixAt(i, m.compose(new T.Vector3(x, y, z), q, new T.Vector3(s, s, s)));
    });
    scene.add(mesh);
    decor.push(mesh);
  }
  // Distance of every tile from open ground, so mountains rise gradually and never hide a hero beside them.
  function depths(map) {
    const n = map.length, depth = Array.from({length: n}, () => Array(n).fill(-1)), queue = [];
    map.forEach((row, y) => [...row].forEach((v, x) => { if (v !== '#') { depth[y][x] = 0; queue.push([x, y]); } }));
    for (let i = 0; i < queue.length; i++) {
      const [x, y] = queue[i];
      for (const [dx, dy] of edges) {
        const nx = x + dx, ny = y + dy;
        if (nx >= 0 && ny >= 0 && nx < n && ny < n && depth[ny][nx] < 0) { depth[ny][nx] = depth[y][x] + 1; queue.push([nx, ny]); }
      }
    }
    return depth;
  }
  function peak(d, r) {
    let h = .8 + Math.max(0, d - 1) * 1.1 + r * .35;
    if (h > 5.4) h = 5.4 + (h - 5.4) * .5 + r * .9;
    h = Math.min(7.2, h);
    const c = h < 1.6 ? ['#5d6a4a', '#66704f', '#5a6648'] : h < 3.2 ? ['#757168', '#7e7a6f', '#6d6a62'] :
      h < 5.4 ? ['#7f838a', '#898d94', '#767b83'] : h < 6.4 ? ['#a3a9b3', '#b0b6bf'] : ['#e8eef2', '#f2f6f8'];
    return [Math.round(h * 4) / 4, c[Math.floor(r * 7.3) % c.length]];
  }
  function terrain(map, level, seed) {
    if (floor) { scene.remove(floor); floor.dispose(); floor.material.dispose(); }
    for (const mesh of decor) { scene.remove(mesh); mesh.dispose(); }
    decor.length = 0;
    const rng = random(seed), tiles = [], n = map.length, pines = [], rocks = [];
    layer = level;
    scene.background = new T.Color(level === -1 ? '#161421' : level ? '#a3ccdc' : '#7d9aa8');
    ambient.color.set(level === -1 ? '#9791d7' : '#fffae2');
    const palette = level === -1 ? ['#50485b','#595363','#60586a'] : level === 1 ?
      ['#94a667','#a1af72','#919b6c'] : ['#709448','#79a34f','#739b4f','#749948'];
    const lush = ['#5b8540', '#628d44', '#58803f'], dry = ['#8a9a50', '#94a259', '#869650'], sand = '#cdbd8a';
    const depth = level === 0 ? depths(map) : null, wet = (x, y) => map[y]?.[x] === '~';
    map.forEach((row, z) => [...row].forEach((v, x) => {
      if (v === '#') {
        if (!depth) {
          if (level === -1 && edges.some(([dx,dy])=>map[z+dy]?.[x+dx]==='.'))
            tiles.push([x+.5,.85+rng()*.55,z+.5,'#393445',1.02,2,1.02]);
          if (level === 1 && rng() < .12) tiles.push([x+.5,-4-rng()*2,z+.5,'#d2e4eb',4,1.5,3]);
          return;
        }
        const [h, color] = peak(depth[z][x], rng());
        tiles.push([x + .5, h, z + .5, color, 1.02, h, 1.02]);
        return;
      }
      const water = v === '~';
      let color = palette[Math.floor(rng() * palette.length)];
      if (level === 0 && !water) {
        const patch = Math.sin(x * .19 + seed % 7) * Math.cos(z * .15 + seed % 5);
        if (patch > .45) color = lush[Math.floor(rng() * lush.length)];
        else if (patch < -.5) color = dry[Math.floor(rng() * dry.length)];
        if (edges.some(([dx, dy]) => wet(x + dx, z + dy))) color = rng() < .7 ? sand : color;
      }
      tiles.push([x + .5, water ? -.12 : 0, z + .5, water ? (rng() > .5 ? '#2c92a5' : '#349bab') : color]);
      if (level === 1 && edges.some(([dx,dy])=>map[z+dy]?.[x+dx]==='#'))
        tiles.push([x+.5,-.8,z+.5,'#797972',1,5+rng(),1]);
      if (!water && rng() < .23) tiles.push([x + rng(), .055, z + rng(), level < 0 ? '#786d8e' :
        rng() < .15 ? '#f4ce75' : '#587e37', .1, .1, .1]);
      if (level === 0 && !water) {
        let foot = false;
        for (let dy = -2; dy <= 2 && !foot; dy++) for (let dx = -2; dx <= 2; dx++) if (map[z + dy]?.[x + dx] === '#') { foot = true; break; }
        if (foot && rng() < .3) pines.push([x + rng(), 0, z + rng(), .8 + rng() * .9, rng() * 6.28]);
        else if (rng() < .012) rocks.push([x + rng(), .1, z + rng(), .25 + rng() * .5, rng() * 6.28]);
      }
    }));
    if (depth) {
      // Mountain range beyond the edge of the world, so the map is framed by rock rather than void.
      const pad = 8;
      for (let z = -pad; z < n + pad; z++) for (let x = -pad; x < n + pad; x++) {
        if (x >= 0 && z >= 0 && x < n && z < n) continue;
        const cx = Math.min(n - 1, Math.max(0, x)), cz = Math.min(n - 1, Math.max(0, z));
        const [h, color] = peak(depth[cz][cx] + Math.abs(x - cx) + Math.abs(z - cz), rng());
        tiles.push([x + .5, h, z + .5, color, 1.02, h, 1.02]);
      }
    }
    floor = ground(scene, tiles);
    if (pines.length) instanced(model('Pine').geometry, pines);
    if (rocks.length) instanced(model('Boulder').geometry, rocks);
  }
  function burst(pos) {
    for (let i = 0; i < 7; i++) {
      const m = spark.clone();
      m.position.copy(pos); m.position.y += 1;
      m.scale.setScalar(.09);
      m.userData.vel = new T.Vector3(Math.random() - .5, Math.random(), Math.random() - .5);
      scene.add(m); particles.push(m);
    }
  }
  function update(data, id) {
    latest = data;
    if (data.map) {
      terrain(data.map, data.layer, data.common.seed);
      for (const obj of pieces.values()) scene.remove(obj);
      pieces.clear();
      for (const m of particles) scene.remove(m);
      particles.length = 0;
      focus = null;
      for (const f of fading) scene.remove(f.obj);
      fading.length = 0;
    }
    const keep = new Set();
    for (const e of [...data.things, ...data.heroes.filter(h => h.layer === layer)]) {
      const kind = e.kind || 'Hero';
      const key = `${data.common.id}/${e.id}/${kind}/${e.team}/${!!e.mounted}/${e.weapon}/${e.load > 0}`;
      keep.add(key);
      let obj = pieces.get(key);
      if (!obj) {
        obj = new T.Group();
        const scale = kind === 'Demon' || kind === 'Den' ? 1.55 : kind === 'Tree' ? .6 + Math.abs(e.id % 5) / 10 :
          kind === 'Cave' || kind === 'Exit' ? 1.6 : kind === 'Barracks' ? .75 : ['Store','Forge','Blacksmith','Workshop'].includes(kind) ? .65 : 1;
        const body = place(obj, kind, e.team, 0, e.mounted ? .92 : 0, 0, scale, e.weapon ?? (e.load > 0 ? 'load' : undefined));
        if (e.mounted) place(obj, 'Horse', e.team, 0, 0, 0);
        const shade = shadow.clone(); shade.position.y = .024; shade.scale.multiplyScalar(scale);
        obj.add(shade);
        obj.userData.body = body;
        obj.userData.base = scale;
        obj.position.set(e.x, 0, e.y);
        if (kind === 'Tree') obj.rotation.y = e.id * 2.4;
        scene.add(obj); pieces.set(key, obj);
      }
      const info = obj.userData;
      if (e.kind) {
        const walker = e.kind === 'Grunt' || e.kind === 'Warrior';
        if (!walker) obj.position.set(e.x,0,e.y);
        if (walker) obj.rotation.y = PI / 2 - e.angle;
        else if (e.kind !== 'Tree') obj.rotation.y = -e.angle;
        if (e.rider) {
          const operator = data.heroes.find(h=>h.id===e.rider);
          if (operator) obj.rotation.y = Math.atan2(operator.ax,operator.ay);
        }
        if (e.started < e.readyAt) obj.scale.y = Math.min(1,.2+.8*(data.common.time-e.started)/(e.readyAt-e.started));
      }
      if (info.entity?.hp > e.hp || info.entity?.count > e.count || e.swing > info.entity?.swing) burst(obj.position);
      info.entity = e;
      if (e.full > 1 && harvest.has(kind)) info.body.scale.setScalar(info.base * (.5 + .5 * e.count / e.full));
      if (!e.kind) {
        obj.rotation.y = Math.atan2(e.ax, e.ay);
        obj.visible = e.hp > 0;
        if (e.id === id) focus = obj;
      } else if (kind === 'Hall' && !e.hp) obj.scale.y = .12;
    }
    for (const [key, obj] of pieces) {
      if (keep.has(key)) continue;
      const gone = obj.userData.entity;
      if (gone?.kind && harvest.has(gone.kind) && gone.count <= 1 && focus && obj.position.distanceTo(focus.position) < 8) {
        burst(obj.position);
        fading.push({obj, age: 0, dir: gone.id % 2 ? 1 : -1});
      } else scene.remove(obj);
      pieces.delete(key);
    }
    for (const m of effects) { scene.remove(m); m.material.dispose(); }
    effects.length = 0;
    for (const e of data.effects) {
      const area = e.kind === 'Inferno' || e.kind === 'Sanctuary';
      const m = new T.Mesh(area ? shadow.geometry : rock, new T.MeshBasicMaterial({
        color:e.kind === 'Sanctuary' ? '#6afbd1' : e.kind === 'Arrow' ? '#fffada' : '#ff642a',
        transparent:area, opacity:area ? .65 : 1
      }));
      m.position.set(e.x, area ? .04 : 1, e.y);
      if (area) m.rotation.x = -PI / 2;
      m.scale.setScalar(area ? (e.kind === 'Inferno' ? 4 : 2) / .68 : e.kind === 'Fireball' ? .42 : .19);
      scene.add(m); effects.push(m);
    }
  }
  function draw(time, active, quality) {
    resize(quality);
    if (!active || !focus) {
      menu.animate(time, width / height);
      renderer.render(menu.scene, menu.cam);
      return;
    }
    const dt = Math.min(.1, time - last); last = time;
    for (const obj of pieces.values()) {
      const {entity:e, body} = obj.userData;
      if (e.kind === 'Grunt' || e.kind === 'Warrior') {
        const target = new T.Vector3(e.x, 0, e.y), walking = target.distanceTo(obj.position) > .02;
        obj.position.lerp(target, target.distanceTo(obj.position) > 3 ? 1 : 1 - Math.exp(-12 * dt));
        body.position.y = walking ? .07 * Math.abs(Math.sin(time * 12 + e.id)) : 0;
        continue;
      }
      if (e.kind) continue;
      const target = new T.Vector3(e.x, 0, e.y);
      obj.position.lerp(target, target.distanceTo(obj.position) > 3 ? 1 : 1 - Math.exp(-20 * dt));
      body.position.y = (e.machine ? 1.15 : e.mounted ? .92 : e.flying ? 1.55 : e.wet ? -.45 : 0) +
        (e.moving ? .08 * Math.sin(time * (e.sprinting ? 26 : 18)) : 0);
      const swing = e.swing > 0 ? Math.max(0,1-(latest.common.time-e.swing)/e.swingLength) : 0;
      body.rotation.x = swing * .42 + (e.sprinting ? .24 : 0);
      body.rotation.y = Math.sin(swing * PI * 1.4) * 1.1;
    }
    for (let i = particles.length - 1; i >= 0; i--) {
      const m = particles[i];
      m.position.addScaledVector(m.userData.vel, dt * 4);
      m.scale.multiplyScalar(Math.exp(-5 * dt));
      if (m.scale.x < .01) { scene.remove(m); particles.splice(i, 1); }
    }
    for (let i = fading.length - 1; i >= 0; i--) {
      const f = fading[i], t = Math.min(1, (f.age += dt) / .55);
      f.obj.rotation.z = f.dir * t * t * 1.5;
      f.obj.scale.setScalar(1 - t * t * .9);
      if (t >= 1) { scene.remove(f.obj); fading.splice(i, 1); }
    }
    const {x, z} = focus.position, e = focus.userData.entity;
    camera.position.set(x, 31, z + 19);
    camera.lookAt(x, 0, z);
    ring.visible = arrow.visible = focus.visible;
    ring.position.set(x, .04, z);
    arrow.position.set(x + e.ax * 1.25, .25, z + e.ay * 1.25);
    arrow.quaternion.setFromUnitVectors(new T.Vector3(0, 1, 0), new T.Vector3(e.ax, 0, e.ay));
    renderer.render(scene, camera);
  }
  return {update, draw,
    project(x, y, h) {
      const s = new T.Vector3(x, h, y).project(camera);
      return [(s.x + 1) * width / 2, (1 - s.y) * height / 2];
    },
    point(x, y) {
      const ray = new T.Raycaster();
      ray.setFromCamera(new T.Vector2(x / width * 2 - 1, 1 - y / height * 2), camera);
      return ray.ray.intersectPlane(new T.Plane(new T.Vector3(0, 1, 0), 0), new T.Vector3());
    }
  };
}
