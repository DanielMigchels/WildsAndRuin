import './game.css';
import { createScene } from './scene.js';
import { enableAudio, sound, score } from './audio.js';

const $ = id => document.getElementById(id);
const safe = value => String(value).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
const button = (action, text, cls = '', n = '') =>
  `<button type="button" class="${cls}" data-action="${action}" data-n="${safe(n)}">${safe(text)}</button>`;
const teams = ['Blue', 'Yellow'];
// The third faction stays unnamed until the tutorial teaches it; matches never print its name.
const teamName = team => team === 2 ? (state?.common?.tutorial === 3 ? 'Cursed' : 'Betrayer') : teams[team];
const skills = ['Health', 'Foraging', 'Woodcutting', 'Mining', 'Combat', 'Scouting', 'Taming'];
const effects = ['+15 maximum HP', 'Mushrooms at 2, blooms at 4', 'Chop faster', 'Crystal at 4', '+5% base damage', '+1 vision range', 'Befriend horses faster'];
const moves = {
  'Heavy strike':'Blacksmith or forge · 45 melee damage · 8s',
  'Sweeping blow':'Demon · 30 to nearby enemies · 10s',
  Dash:"Beast's den · move 4 units · 8s",
  'Second wind':'Grove · heal 45 · 18s',
  Sanctuary:'Shrine · heal allies 8/s for 4s · 24s',
  Fireball:'55 damage in a 2-unit blast · 7s',
  Inferno:'Hold to aim 1–8 units, release to burn trees and deal 10/s for 5s · 16s',
  'Ashen ward':'Shield 100 damage for 5s · 18s',
  Flight:'Fly 4s; take off under highland paths to ascend · 20s'
};
const chapters = [
  ['Gather & build', 'Move with WASD. Stand beside a tree, press E to chop and return to the blue Hall. Each chop shrinks the tree and the last one fells it. Deposit wood with E, then use Build to place a wall. Press K to spend skill points.'],
  ['Fight & explore', 'Face the dummy to the east with the arrow keys. Hold Space to attack. Visit the blacksmith at the center, learn Heavy strike with E, then try 1.'],
  ['The betrayal', 'The Cursed are a secret: matches never mention them. Walk southeast through the cave arch at the foot of the mountain. Find the red book just beyond the entrance, press E and accept to become Cursed. Use all four spells. In a match, destroy both Halls and survive the final hunt.']
];
const defaults = {
  up:'KeyW', left:'KeyA', down:'KeyS', right:'KeyD', north:'ArrowUp', west:'ArrowLeft', south:'ArrowDown',
  east:'ArrowRight', attack:'Space', interact:'KeyE', chat:'Enter', slot1:'Digit1', slot2:'Digit2', slot3:'Digit3',
  slot4:'Digit4', scoreboard:'Tab', map:'KeyM', skills:'KeyK', build:'KeyB', gear:'KeyG'
};
const preferences = { name:'', quality:1.5, music:25, fx:55, help:true, keys:{...defaults}, kills:0, deaths:0, wins:0,
  ...JSON.parse(localStorage.getItem('wilds') || '{}') };
preferences.keys = {...defaults,...preferences.keys};
const save = () => localStorage.setItem('wilds', JSON.stringify(preferences));
const key = action => preferences.keys[action].replace(/^(Key|Digit|Arrow)/, '');
const held = new Set();
let state, id, me, socket, scene, phase = '', panel = '', binding, draft, selectedWeapon;
let building, pointer, aiming, toastTimer, roundHelp, nextInput = 0, prevRoster = '', chosen, near, feedText = '', oldView;
const dialog = $('dialog');
const isGame = () => ['play','hunt','end'].includes(phase);
function toast(message) {
  clearTimeout(toastTimer);
  $('toast').hidden = false;
  $('toast').textContent = message;
  toastTimer = setTimeout(() => $('toast').hidden = true, 3600);
}
function send(op, args = {}) {
  if (socket?.readyState !== WebSocket.OPEN) { toast('No connection to the game server.'); return; }
  socket.send(JSON.stringify({op, ...args}));
}
function connect() {
  socket = new WebSocket(`${location.protocol === 'https:' ? 'wss' : 'ws'}://${location.host}/play`);
  socket.onclose = () => {
    $('connection').textContent = 'Disconnected'; $('connection').className = '';
    held.clear();
    show('lost', 'Connection lost', `<p>This session has ended. Reload to join a new lobby.</p>${button('reload','Reconnect','primary')}`);
  };
  socket.onmessage = event => {
    const msg = JSON.parse(event.data);
    if (!phase) {
      $('connection').textContent = 'Connected';
      $('connection').className = 'online';
      $('menu').inert = false;
    }
    id = msg.id;
    if (msg.error) toast(msg.error);
    const previous = phase;
    state = msg.data; phase = state.phase;
    if (phase !== previous) {
      if (dialog.open) dialog.close();
      aiming = building = null;
      held.clear();
      $('front').hidden = isGame();
      $('hud').hidden = !isGame();
      $('result').hidden = phase !== 'end';
      $('board').hidden = true;
      if (phase === 'menu' && previous) home();
      if (phase === 'lobby') lobby();
      if (phase === 'play') { roundHelp = preferences.help; oldView = null; feedText = ''; }
    }
    if (phase === 'menu' && panel === 'browse') rooms();
    else if (phase === 'lobby') updateLobby();
    else if (isGame()) {
      me = state.heroes.find(h => h.id === id);
      if (oldView) {
        if (me.hp < oldView.hp) sound('hurt');
        if (me.swing > oldView.swing) sound('hit');
        if (state.points > oldView.points) sound('gain');
      }
      oldView = {...me, points:state.points};
      scene.update(state, id);
      hud();
      if (phase === 'end' && previous !== 'end') result();
    }
  };
}
function home() {
  panel = 'home'; $('panel').hidden = true; $('menu').hidden = false;
  $('name').value = preferences.name;
  $('stats').innerHTML = `<span>Victories &nbsp; ${preferences.wins}</span><span>K/D &nbsp; ${(preferences.kills / Math.max(1, preferences.deaths)).toFixed(2)}</span>`;
}
function identify() {
  const text = $('name').value.trim();
  if (!text) { $('name').focus(); toast('Choose a name to enter the wildlands.'); return false; }
  preferences.name = text; save(); send('name', {text}); return true;
}
function page(name, title, html) {
  panel = name; $('menu').hidden = true; $('panel').hidden = false;
  $('panel').classList.toggle('wide', name === 'lobby');
  $('panel').innerHTML = `<div class="row"><h2>${title}</h2>${button(name === 'lobby' ? 'leave' : 'back', name === 'lobby' ? 'Leave' : 'Back')}</div>${html}`;
}
function show(name, title, html) {
  dialog.dataset.view = name;
  aiming = building = null;
  held.clear();
  dialog.innerHTML = `<div class="row"><h2>${title}</h2>${button('close','Close','small')}</div><div class="stack">${html}</div>`;
  if (!dialog.open) dialog.showModal();
}
dialog.onclose = () => {
  // The close event can arrive after another keyboard shortcut reopened the dialog.
  if (dialog.open) return;
  binding = '';
  dialog.replaceChildren();
};
function rooms() {
  const html = state.rooms.map(r => `<div class="row entry"><b>${safe(r.name)}'s game</b><small>${r.count}/12</small>${button('join','Join','',r.id)}</div>`).join('');
  const content = html || '<p>No open lobbies yet. Create one and have friends open this same site.</p>';
  if ($('rooms').dataset.content !== content) {
    $('rooms').innerHTML = content;
    $('rooms').dataset.content = content;
  }
}
function lobby() {
  prevRoster = feedText = '';
  page('lobby','War council', `<div class="grid"><div><div id="members"></div>
    <div id="host"></div><div id="messages"></div><form id="chat" class="row"><input id="say" placeholder="Talk to the lobby" maxlength="160"><button>Send</button></form></div>
    <div><div class="eyebrow">Starting build</div><div id="allocation"></div>
    <select id="weapon" aria-label="Starting weapon">${['Knife','Sword','Long axe','Bow'].map(w=>`<option>${w}</option>`).join('')}</select>
    <div class="row wrap">${button('ready','Ready','primary')}<div id="start"></div></div></div></div>`);
  draft = [...state.skills]; selectedWeapon = state.weapon;
  $('weapon').value = selectedWeapon;
  $('weapon').onchange = () => { selectedWeapon = $('weapon').value; };
  allocation();
  $('chat').onsubmit = e => { e.preventDefault(); send('chat', {text:$('say').value}); $('say').value = ''; };
}
function allocation() {
  const left = 20 - draft.reduce((a,b) => a+b);
  $('allocation').innerHTML = `<p>${left} points left · 10 per skill · unspent points stay with you in the match</p>` + skills.map((s,i) =>
    `<div class="row entry skill"><div>${s}<small>${effects[i]}</small></div><div class="row">${button('minus','−','',i)}
    <b>${draft[i]}</b>${button('plus','+','',i)}</div></div>`).join('');
}
function updateLobby() {
  const c = state.common, host = c.host === id, signature = JSON.stringify([c.roster,c.seed]);
  if (signature !== prevRoster) {
    prevRoster = signature;
    const self = c.roster.find(h => h.id === id);
    $('members').innerHTML = `<div class="eyebrow">Players · ${c.roster.length}/12</div>` + c.roster.map(h =>
      `<div class="member"><b class="team${h.team}">${safe(h.name)} ${c.host === h.id ? '♛' : ''}</b>
      <small>${h.bot ? 'Bot' : h.ready ? 'Ready' : 'Waiting'} · ${teamName(h.team)}</small>
      <span class="row">${host ? button('team','Switch','',h.id) : ''}${host && h.bot ? button('unbot','Remove','',h.id) : ''}</span></div>`).join('');
    $('host').innerHTML = host ? `<h3>World rules</h3><div class="row"><label>Seed<input type="number" id="seed" min="-2147483648" max="2147483647" value="${c.seed}"></label>${button('settings-save','Apply')}</div>
      <h3>Practice opponents</h3><div class="row wrap">${button('bot','+ Blue bot','',0)}${button('bot','+ Yellow bot','',1)}</div>
      <small>Bots gather, build, fight and raid. Start any roster, even alone or against bots only.</small>` :
      `<p>Seed ${c.seed}</p>`;
    $('start').innerHTML = host ? button('start','Start match') : '<small>Host starts the match</small>';
    $('panel').querySelector('[data-action=ready]').textContent = self.ready ? 'Not ready' : 'Ready';
    $('weapon').disabled = self.ready;
    $('allocation').inert = self.ready;
  }
  if (feedText !== c.feed.join('\n')) {
    feedText = c.feed.join('\n');
    $('messages').innerHTML = c.feed.map(line => `<div>${safe(line)}</div>`).join('');
    $('messages').scrollTop = $('messages').scrollHeight;
  }
}
function settings() {
  show('settings','Settings',`<label>Rendering quality<select id="quality">${[.75,1,1.5,2].map((v,i) =>
    `<option value="${v}" ${preferences.quality === v ? 'selected' : ''}>${['Low','Balanced','High','Ultra'][i]}</option>`).join('')}</select></label>
    ${['music','fx'].map(k => `<label>${k === 'fx' ? 'Sound effects' : 'Music'}<input type="range" id="${k}" value="${preferences[k]}"></label>`).join('')}
    <label><input id="help" type="checkbox" ${preferences.help ? 'checked' : ''}> Guidance by default</label>
    ${isGame() ? `<label><input id="round" type="checkbox" ${roundHelp ? 'checked' : ''}> Guidance this round</label>` : ''}
    ${button('keys','Keyboard controls')}${isGame() ? button('leave','Leave match','danger') : ''}`);
  for (const field of ['quality','music','fx','help','round']) {
    const input = $(field);
    if (input) input.oninput = () => {
      if (field === 'round') roundHelp = input.checked;
      else preferences[field] = field === 'help' ? input.checked : Number(input.value);
      enableAudio(preferences); save();
    };
  }
}
function keymap() {
  show('keys','Keyboard', `<p>Choose a binding, then press a key. Conflicts swap bindings.</p>` +
    Object.keys(defaults).map(k => `<div class="row">${k}${button('bind',binding === k ? 'Press key...' : key(k),'small',k)}</div>`).join('') +
    button('reset','Reset to defaults'));
}
function gear() {
  const cursed = state.team === 2;
  show('gear','Arsenal', (cursed ? '<p>Ember bolt · 30 damage, 8 range</p>' : `<div class="row wrap">${state.weapons.map(w =>
    button('weapon', w, w === state.weapon ? 'primary' : '', w)).join('')}</div>`) +
    Object.entries(moves).filter(([m])=> cursed === ['Fireball','Inferno','Ashen ward','Flight'].includes(m)).map(([m, info]) => {
      const index = state.moves.indexOf(m);
      return `<div class="entry"><b>${index < 0 ? 'Locked' : index < 4 ? key('slot'+(index+1)) : 'Reserve'} · ${m}</b>
      <p>${info}</p>${index >= 4 ? [0,1,2,3].map(n => button('equip',`Replace ${n+1}`,'small',`${n},${index}`)).join('') : ''}</div>`;
    }).join(''));
}
function skillList() {
  return `<p>${state.points} points available</p>` + skills.map((s,i) =>
    `<div class="row entry skill"><div>${s}<small>${effects[i]}</small></div><b>${state.skills[i]}/10</b>
    ${state.points && state.skills[i] < 10 ? button('spend','+','',i) : ''}</div>`).join('');
}
function board() {
  return `<h3>Scoreboard</h3>` + state.common.roster.map(h => `<div class="member"><b class="team${h.team}">${safe(h.name)}</b>
    ${h.ghost ? 'Ghost' : teamName(h.team)} <span>${h.kills} K &nbsp; ${h.deaths} D</span></div>`).join('');
}
function result() {
  const c = state.common, self = c.roster.find(h => h.id === id);
  if (!c.tutorial && c.result !== 'Match abandoned') {
    preferences.kills += self.kills; preferences.deaths += self.deaths;
    if (!self.ghost && (c.winner === 3 ? self.team < 2 : c.winner === self.team)) preferences.wins++;
    save();
  }
  sound(c.tutorial || !self.ghost && (c.winner === 3 ? self.team < 2 : c.winner === self.team) ? 'win' : 'lose');
  $('result').innerHTML = `<div class="eyebrow">${c.tutorial ? 'Field training' : 'Match over'} · ${clock(c.time)}</div>
    <h2>${c.result}</h2>${board()}<br><div class="row">${button('leave','Return to menu','primary')}
    ${c.tutorial && c.tutorial < chapters.length ? button('next','Next chapter','',c.tutorial+1) : ''}</div>`;
}
function action(op, value) {
  const n = Number(value);
  switch (op) {
    case 'reload': location.reload(); break;
    case 'close': dialog.close(); break;
    case 'settings': settings(); break;
    case 'keys': keymap(); break;
    case 'bind': binding = value; keymap(); break;
    case 'reset': preferences.keys = {...defaults}; save(); keymap(); break;
    case 'back': home(); break;
    case 'browse':
      if (!identify()) return;
      page('browse','Join a game',`<div class="stack"><div id="rooms"></div>${button('create','Create lobby','primary')}</div>`);
      rooms(); break;
    case 'tutorial':
      if (!identify()) return;
      page('tutorial','Field training',`<div class="stack">${chapters.map(([title, text],i) =>
        `<div class="entry">${button('chapter',`${i+1}. ${title}`,'',i+1)}<p>${text}</p></div>`).join('')}
        <small>Solo practice · leave any time via Menu. Progress does not affect your record.</small></div>`); break;
    case 'chapter': send('tutorial', {n}); break;
    case 'next': send('leave'); send('tutorial', {n}); break;
    case 'create': case 'start': send(op); break;
    case 'leave': if (dialog.open) dialog.close(); send('leave'); break;
    case 'join': case 'team': case 'bless': case 'unbot': send(op, {id:n}); break;
    case 'bot': send('bot', {n}); break;
    case 'settings-save':
      if ($('seed').reportValidity()) send('settings',{seed:Number($('seed').value)});
      break;
    case 'plus': case 'minus':
      if (op === 'plus' && draft.reduce((a,b)=>a+b) < 20 && draft[n] < 10) draft[n]++;
      if (op === 'minus' && draft[n] > 0) draft[n]--;
      allocation(); break;
    case 'ready':
      if (!state.common.roster.find(h=>h.id === id).ready) send('build', {skills:draft,text:selectedWeapon});
      send('ready'); break;
    case 'build':
      show('build','Construction',`<p>Place on clear ground within 6 units. Use wood from your Hall.</p>` +
        button('place','Wall · 6 wood','','Wall') + button('place','Warehouse · 16 wood · +40 storage','','Store') +
        button('place','Turret · 25 wood','','Turret')); break;
    case 'place': building = value; pointer = null; dialog.close(); break;
    case 'gear': gear(); break;
    case 'skills': show('skills','Skills',`<div id="skillList">${skillList()}</div>`); break;
    case 'spend': send('skill',{n}); break;
    case 'weapon': send('weapon',{text:value}); dialog.close(); break;
    case 'equip': {
      const [slot,index] = value.split(',').map(Number);
      send('equip',{n:slot,id:index}); dialog.close(); break;
    }
    case 'chart':
      show('chart','Atlas',`<canvas id="atlas" width="700" height="700"></canvas><p>Current layer · gold diamonds mark sites. Find a cave or incline to change layers.</p>`);
      drawMap($('atlas'),true); break;
    case 'use': send('use',{id:chosen,text:value}); dialog.close(); break;
  }
}
document.addEventListener('click', e => {
  enableAudio(preferences);
  const btn = e.target.closest('button[data-action]');
  if (btn) { sound('click'); action(btn.dataset.action, btn.dataset.n); }
  else if (e.target === $('world') && building && isGame()) {
    const p = scene.point(e.clientX,e.clientY);
    send('place',{text:building,x:p.x,y:p.z}); building = null;
  }
});
addEventListener('pointermove', e => { if (building) pointer = [e.clientX,e.clientY]; });

const clock = ticks => `${Math.floor(ticks / 1200)}:${String(Math.floor(ticks / 20) % 60).padStart(2,'0')}`;
const seconds = until => Math.max(0, Math.ceil((until - state.common.time) / 20));
const teamColor = ['#78beff','#ffda6c','#ff735c'];
const actions = {
  Tree:'Chop wood', Ore:'Mine ore', Crystal:'Mine crystal', Bloom:'Forage', Mushroom:'Forage', Berry:'Forage',
  Loot:'Pick up loot', Sawmill:'Take lumber', Book:'Read the forbidden book', Blacksmith:'Learn Heavy strike',
  Forge:'Forge sword · 4 carried ore', Shrine:'Learn Sanctuary', Grove:'Choose a grove reward',
  Spring:'Bless your horse', Watchtower:'Reveal the area', Collapse:'Clear rubble', Hall:'Deposit cargo'
};
function nearby() {
  if (state.team === 2 || me.wet || !me.hp) return null;
  if (me.mounted) return {id:0, text:'Dismount'};
  return state.things.map(e => {
    let text = actions[e.kind];
    if (e.kind === 'Hall' && (e.team !== me.team || !e.hp)) return null;
    if (e.kind === 'Hall' && !state.cargo.some(Boolean) && state.bank[2]) text = 'Eat provisions';
    if (e.kind === 'Horse') text = e.team === -1 ? 'Tame horse' : e.team === me.team ? 'Mount horse' : '';
    const distance = Math.hypot(e.x - me.x, e.y - me.y) - (e.kind === 'Hall' ? 1.9 : .5);
    if (!text || distance > 2) return null;
    return {...e, distance, text};
  }).filter(Boolean).sort((a,b) => a.distance - b.distance)[0];
}
function interact() {
  if (!near) return;
  chosen = near.id;
  if (near.kind === 'Book') {
    const named = state.common.tutorial === 3;
    show('book','Break your oath?', `<p>You abandon ${teamName(me.team)}, drop your pack and gain fire magic, flight and sight of every hero.
      ${named ? 'You become Cursed. ' : ''}Destroy both Halls and survive the final hunt. You have one life. After death you can only bless former allies.</p>
      ${button('use', named ? 'Become Cursed' : 'Break the oath','danger','accept')}`);
  } else if (near.kind === 'Grove') {
    show('grove','One harvest',`<p>The other harvest will be lost.</p>${button('use','Grove bow & Second wind','','power')}${button('use','Fill pack with wood','','wood')}`);
  } else send('use',{id:chosen,text:near.text === 'Eat provisions' ? 'heal' : ''});
}
function input() {
  if (!isGame() || phase === 'end' || !me?.hp || state.ghost) return;
  const down = name => Number(held.has(preferences.keys[name]));
  send('input',{x:down('right')-down('left'), y:down('down')-down('up'), ax:down('east')-down('west'),
    ay:down('south')-down('north'), attack:!!down('attack')});
  nextInput = performance.now() + 150;
}
addEventListener('keydown', e => {
  if (binding) {
    e.preventDefault();
    if (e.code !== 'Escape' && /^[A-Za-z0-9]+$/.test(e.code)) {
      const other = Object.keys(defaults).find(k => preferences.keys[k] === e.code);
      if (other) preferences.keys[other] = preferences.keys[binding];
      preferences.keys[binding] = e.code; save();
    }
    binding = ''; keymap(); return;
  }
  if (!isGame() || phase === 'end' || dialog.open) return;
  if (e.code === 'Escape') { if (building) building = null; else settings(); return; }
  const op = Object.keys(defaults).find(k => preferences.keys[k] === e.code);
  if (!op) return;
  e.preventDefault();
  if (e.repeat) return;
  held.add(e.code);
  input();
  if (op === 'scoreboard') { $('board').hidden = false; $('board').innerHTML = board(); }
  if (op === 'chat' && !state.ghost) {
    show('chat','Match chat',`<div id="history"></div><form class="row" id="matchChat"><input id="line" placeholder="Message everyone" maxlength="160"><button>Send</button></form>`);
    $('line').focus();
    $('matchChat').onsubmit = event => {
      event.preventDefault();
      send('chat',{text:$('line').value}); dialog.close();
    };
  }
  if (op === 'interact') interact();
  if (op === 'slot2' && me.team === 2) aiming = performance.now();
  else if (op.startsWith('slot')) send('cast',{n:Number(op.at(-1))});
  if (['gear','build','skills','map'].includes(op) && !state.ghost) action(op === 'map' ? 'chart' : op);
});
addEventListener('keyup', e => {
  if (e.code === preferences.keys.scoreboard) $('board').hidden = true;
  if (aiming && e.code === preferences.keys.slot2) {
    send('cast',{n:2,x:infernoRange()});
    aiming = null;
  }
  if (held.delete(e.code)) input();
});
const infernoRange = () => Math.min(8, 1 + (performance.now() - aiming) / 160);
addEventListener('blur', () => { aiming = null; held.clear(); $('board').hidden = true; input(); });

const atlas = document.createElement('canvas');
atlas.width = atlas.height = 96;
function drawMap(el, large) {
  const ctx = el.getContext('2d'), size = el.width, unit = size/96;
  if (state.map) {
    const g = atlas.getContext('2d');
    state.map.forEach((row,y) => [...row].forEach((cell,x) => {
      g.fillStyle = cell === '#' ? (state.layer === 0 ? '#848a90' : '#0f2025') : cell === '~' ? '#4586a2' : state.layer === -1 ? '#625267' : '#405b42';
      g.fillRect(x,y,1,1);
    }));
  }
  ctx.imageSmoothingEnabled = false;
  ctx.drawImage(atlas,0,0,size,size);
  ctx.font = 'bold 16px system-ui'; ctx.textAlign = 'center';
  for (const e of [...state.sites, ...(state.layer === 0 ? state.halls : [])]) {
    ctx.fillStyle = e.kind === 'Hall' ? teamColor[e.team] : e.kind === 'Book' ? '#ff5951' : '#f3cf7b';
    const x = e.x*unit, y = e.y*unit, r = e.kind === 'Hall' ? 11 : 6;
    ctx.fillRect(x-r,y-r,r*2,r*2);
    if (large) {
      ctx.strokeStyle = '#0c1818'; ctx.lineWidth = 4;
      ctx.strokeText(e.kind,x,y+25); ctx.fillText(e.kind,x,y+25);
    }
  }
  for (const h of state.heroes) {
    if (!h.hp) continue;
    ctx.beginPath(); ctx.arc(h.x*unit,h.y*unit,8,0,Math.PI*2);
    ctx.strokeStyle = h.id === id ? 'white' : '#11201d'; ctx.lineWidth = 4; ctx.stroke();
    ctx.fillStyle = teamColor[h.team];
    if (h.layer === state.layer) ctx.fill();
    else { ctx.strokeStyle = ctx.fillStyle; ctx.stroke(); }
  }
}
function hud() {
  const c = state.common, cursed = me.team === 2, alive = me.hp > 0;
  $('hud').classList.toggle('cursed',cursed);
  $('tools').querySelector('[data-action=build]').hidden = cursed;
  $('tools').querySelector('[data-action=skills]').textContent = `Skills (${state.points})`;
  $('top').innerHTML = `<div class="row"><b class="team0">Blue ${Math.ceil(state.halls[0].hp)}</b><strong>${clock(c.time)}</strong>
    <b class="team1">${Math.ceil(state.halls[1].hp)} Yellow</b></div>` +
    (phase === 'hunt' ? `<b class="team2">FINAL HUNT · ${clock(c.deadline-c.time)}</b>` :
      c.tutorial ? `Field training · ${chapters[c.tutorial-1][0]}` : 'Destroy the enemy Town Hall');
  $('place').textContent = ['Underworld','Wildlands','Highlands'][state.layer+1] + ` · ${key('map')}`;
  drawMap($('map'),false);
  if ($('atlas')) drawMap($('atlas'),true);
  if ($('skillList') && $('skillList').dataset.stamp !== `${state.points}`) {
    $('skillList').innerHTML = skillList();
    $('skillList').dataset.stamp = state.points;
  }
  const objective = phase === 'hunt' ? cursed ? 'Survive until time runs out!' : 'Both teams: defeat the remaining betrayers!' :
    state.ghost ? 'Bless your former allies.' : cursed ? `Burn both Halls. Hold ${key('slot2')} to aim Inferno.` :
    state.cargo.some(Boolean) ? 'Return cargo to your Hall before you fall.' : 'Chop trees for wood. Spend stored wood on defenses.';
  $('guide').innerHTML = roundHelp ? `<strong>${objective}</strong><br>` +
    (c.tutorial ? safe(chapters[c.tutorial-1][1]) : `Move ${['up','left','down','right'].map(key).join('')} · Aim ${key('north')}/${key('south')}/${key('west')}/${key('east')}<br>Attack ${key('attack')} · Interact ${key('interact')} · Scores ${key('scoreboard')} · Chat ${key('chat')}`) : '';
  $('log').innerHTML = c.feed.slice(-4).map(line=>`<div>${safe(line)}</div>`).join('');
  if ($('history')) $('history').innerHTML = c.feed.map(line=>`<div>${safe(line)}</div>`).join('');
  near = nearby();
  const hint = building ? `Click to place ${building} · Esc to cancel` : state.ghost ? 'Ghost · bless your former allies' :
    !alive ? `Respawn in ${seconds(state.respawn)}s` : me.wet ? 'Swimming · cannot attack' :
      near && state.nextUse > c.time ? 'Working...' : near ? `${key('interact')} · ${near.text}` : state.watching ? 'Overlook · your location is exposed' :
      state.charge >= 40 ? 'Mounted charge ready' : '';
  $('prompt').textContent = [state.notice,hint].filter(Boolean).join('   /   ');
  const slots = [me.weapon,...state.moves.slice(0,4)].map((move,i) =>
    `<div class="slot"><kbd>${key(i ? `slot${i}` : 'attack')}</kbd>${move}${seconds(state.cool[i]) ? ` ${seconds(state.cool[i])}s` : ''}</div>`).join('');
  const html = state.ghost ? (seconds(state.bless) ? `Blessing · ${seconds(state.bless)}s` :
    c.roster.filter(h=>h.team === state.home && h.alive).map(h=>button('bless',`Bless ${h.name}`,'',h.id)).join('') || 'No living allies') :
    `<div class="row"><b class="team${me.team}">${safe(me.name)}</b><b>${Math.ceil(me.hp)} / ${me.max} HP ${me.shield ? `+${Math.ceil(me.shield)}` : ''}</b></div>
    <div class="health"><div style="width:${me.hp / me.max * 100}%"></div></div><div class="row">${slots}</div>` +
    (cursed ? 'One life · all heroes revealed' : `<small>Wood / ore / food · Pack ${state.cargo.join('/')} · Hall ${state.bank.join('/')} (${state.capacity} cap)</small>`);
  if ($('belt').dataset.html !== html) { $('belt').innerHTML = html; $('belt').dataset.html = html; }
}

const labels = $('labels'), ctx = labels.getContext('2d');
function drawLabels() {
  if (labels.width !== innerWidth || labels.height !== innerHeight) { labels.width = innerWidth; labels.height = innerHeight; }
  ctx.clearRect(0,0,innerWidth,innerHeight);
  function zone(x, y, r, color) {
    const [cx,cy] = scene.project(x,y,0);
    ctx.beginPath();
    ctx.ellipse(cx,cy,scene.project(x+r,y,0)[0]-cx,scene.project(x,y+r,0)[1]-cy,0,0,Math.PI*2);
    ctx.lineWidth = 2; ctx.strokeStyle = color; ctx.stroke();
    ctx.fillStyle = color+'22'; ctx.fill();
  }
  if (building) {
    zone(me.x,me.y,6,'#ffeebb');
    if (pointer) {
      const pos = scene.point(...pointer);
      const inRange = Math.hypot(me.x-pos.x,me.y-pos.z) <= 6;
      zone(pos.x,pos.z,1,inRange ? '#cdff9a' : '#ff5252');
    }
  }
  if (aiming) zone(me.x + me.ax*infernoRange(),me.y + me.ay*infernoRange(),3,'#ff7337');
  ctx.textAlign = 'center'; ctx.font = 'bold 13px system-ui'; ctx.lineWidth = 3;
  const sites = new Set(state.sites.map(e=>e.id));
  for (const e of [...state.things,...state.heroes]) {
    if (e.layer != null && e.layer !== state.layer || e.kind && !sites.has(e.id) && !e.max || !e.kind && !e.hp) continue;
    const [x,y] = scene.project(e.x,e.y,e.kind === 'Hall' ? 5 : e.mounted || e.flying ? 3.4 : 2.3);
    if (x < 0 || y < 0 || x > innerWidth || y > innerHeight) continue;
    const label = e.name || e.kind;
    ctx.strokeStyle = '#132120'; ctx.strokeText(label,x,y);
    ctx.fillStyle = teamColor[e.team] || '#ffe4a4'; ctx.fillText(label,x,y);
    if (e.max) {
      ctx.fillStyle = '#142225'; ctx.fillRect(x-22,y+4,44,5);
      ctx.fillStyle = teamColor[e.team] || '#e18555'; ctx.fillRect(x-21,y+5,42*e.hp/e.max,3);
    }
  }
}
function animate(now) {
  scene.draw(now / 1000,isGame(),preferences.quality);
  if (isGame()) {
    drawLabels();
    if (now >= nextInput && held.size) input();
  } else ctx.clearRect(0,0,innerWidth,innerHeight);
  score(isGame() ? state : null, id);
  requestAnimationFrame(animate);
}
try {
  scene = createScene($('world'));
  $('menu').inert = true;
  home(); connect(); requestAnimationFrame(animate);
} catch (error) {
  console.error(error);
  show('error','Could not start',`<p>Check that WebGL 2 and hardware acceleration are enabled.</p><p>${safe(error.message)}</p>`);
}
