import './game.css';
import { createScene } from './scene.js';
import { enableAudio, sound, score } from './audio.js';
import { presets, skillRows, meter, inventory, recipeCards } from './panels.js';

const $ = id => document.getElementById(id);
const safe = value => String(value).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
const button = (action, text, cls = '', n = '') =>
  `<button type="button" class="${cls}" data-action="${action}" data-n="${safe(n)}">${safe(text)}</button>`;
const teams = ['Blue', 'Yellow'];
// The third faction stays unnamed until the tutorial teaches it; matches never print its name.
const teamName = team => team === 2 ? (state?.common?.tutorial === 3 ? 'Cursed' : 'Betrayer') : teams[team];
const moves = {
  'Heavy strike':'Blacksmith or forge · 45 melee damage · 8s',
  'Sweeping blow':'Demon · 30 to nearby enemies · 10s',
  Dash:"Beast's den · move 4 units · 8s",
  'Second wind':'Grove · heal 45 · 18s',
  Sanctuary:'Shrine · heal allies 8/s for 4s · 24s',
  Fireball:'180 damage in a 2.5-unit blast · 4s',
  Inferno:'Hold to aim 1–8 units, release to burn trees and deal 60/s in a 4-unit circle for 5s · 10s',
  'Ashen ward':'Shield 400 damage for 6s · 12s',
  Flight:'Fly 5s; take off under highland paths to ascend · 12s'
};
const chapters = [
  ['Gather & build', 'Move with WASD and sprint with Shift. Press E to fell a tree. Return to the blue Hall and deposit wood with E. Press B, select Wall and click twice on the same clear spot for one segment. Press K for skills.'],
  ['Fight & explore', 'Approach the dummy to the east. Aim with the arrows and hold Space to attack. Visit the blacksmith at the center, press E, choose Heavy strike, then try 1.'],
  ['The betrayal', 'The Cursed are a secret: matches never mention them. Walk southeast through the cave arch at the foot of the mountain. Find the red book just beyond the entrance, press E and accept to become Cursed. Use all four spells. In a match, destroy both Halls and survive the final hunt; if you fall, your team takes you back and the book closes for good.']
];
const defaults = {
  up:'KeyW', left:'KeyA', down:'KeyS', right:'KeyD', north:'ArrowUp', west:'ArrowLeft', south:'ArrowDown',
  east:'ArrowRight', attack:'Space', interact:'KeyE', chat:'Enter', slot1:'Digit1', slot2:'Digit2', slot3:'Digit3',
  slot4:'Digit4', scoreboard:'Tab', map:'KeyM', skills:'KeyK', build:'KeyB', gear:'KeyG', sprint:'ShiftLeft'
};
const preferences = { name:'', quality:1.5, music:25, fx:55, help:true, keys:{...defaults}, kills:0, deaths:0, wins:0,
  ...JSON.parse(localStorage.getItem('wilds') || '{}') };
preferences.keys = {...defaults,...preferences.keys};
const save = () => localStorage.setItem('wilds', JSON.stringify(preferences));
const key = action => preferences.keys[action].replace(/^(Key|Digit|Arrow)/, '').replace(/^ShiftLeft$/, 'Shift');
const held = new Set();
let state, id, me, socket, scene, phase = '', panel = '', binding, draft, recipes, wallStart, surveyLayer, surveyMaps;
let building, pointer, aiming, toastTimer, roundHelp, nextInput = 0, prevRoster = '', chosen, near, feedText = '', oldView;
const dialog = $('dialog');
const isGame = () => ['play','hunt','end'].includes(phase);
let checkingVersion = false;
async function checkVersion() {
  if (checkingVersion) return;
  checkingVersion = true;
  try {
    const response = await fetch('/version.json', {cache:'no-store', signal:AbortSignal.timeout(8000)});
    if (!response.ok) throw new Error(`HTTP ${response.status}`);
    const {version} = await response.json();
    if (!/^[a-f0-9]{64}$/.test(version)) throw new Error('Invalid game version');
    if (version !== document.documentElement.dataset.version) location.reload();
  } catch (error) {
    console.warn('Game update check failed; will retry.', error);
  } finally {
    checkingVersion = false;
  }
}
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
  checkVersion();
  setInterval(checkVersion, 15000);
  addEventListener('online', checkVersion);
  document.addEventListener('visibilitychange', () => { if (!document.hidden) checkVersion(); });
  socket.onclose = () => {
    checkVersion();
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
      aiming = building = wallStart = null;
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
      if (state.recipes) recipes = state.recipes;
      if (state.survey) surveyMaps = state.survey;
      if (!state.watching) surveyMaps = null;
      if (state.watching && !oldView?.watching && phase !== 'end') openSurvey();
      if (!state.watching && dialog.open && dialog.dataset.view === 'survey') dialog.close();
      if (!me.hp) building = wallStart = aiming = null;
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
  aiming = building = wallStart = null;
  held.clear();
  input();
  dialog.innerHTML = `<div class="row"><h2>${title}</h2>${button('close','Close','small')}</div><div class="stack">${html}</div>`;
  if (!dialog.open) dialog.showModal();
}
dialog.onclose = () => {
  // The close event can arrive after another keyboard shortcut reopened the dialog.
  if (dialog.open) return;
  if (dialog.dataset.view === 'survey' && state.watching) send('survey-end');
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
  page('lobby','War council', `<div class="council"><div class="company"><div id="members"></div>
    <div id="host"></div><div class="chatbox"><div class="eyebrow">Council chat</div><div id="messages" role="log"></div>
    <form id="chat" class="row"><input id="say" placeholder="Talk to the lobby" maxlength="160"><button>Send</button></form></div></div>
    <div id="editor"><div class="eyebrow">Starting build</div>
    <div class="row"><select aria-label="Build preset" id="preset"><option value="">Custom build</option>${Object.keys(presets).map(name=>`<option>${name}</option>`).join('')}</select>
    ${button('clear-build','Reset','small')}</div><div id="allocation"></div>
    <small>Unspent points carry over. Find weapons in the wilds.</small></div></div>
    <div class="councilFoot"><span id="readyCount"></span>${button('ready','Ready','primary')}<div id="start"></div></div>`);
  draft = [...state.skills];
  $('preset').onchange = () => {
    if ($('preset').value) draft = [...presets[$('preset').value]];
    allocation();
  };
  allocation();
  $('chat').onsubmit = e => { e.preventDefault(); send('chat', {text:$('say').value}); $('say').value = ''; };
}
function allocation() {
  const left = 20 - draft.reduce((a,b) => a+b);
  $('allocation').innerHTML = `<strong>${left} point${left === 1 ? '' : 's'} left</strong>` + skillRows(draft,left,true);
}
function updateLobby() {
  const c = state.common, host = c.host === id, signature = JSON.stringify([c.roster,c.seed]);
  if (signature !== prevRoster) {
    prevRoster = signature;
    const self = c.roster.find(h => h.id === id);
    $('members').innerHTML = teams.map((team,i)=>{
      const party = c.roster.filter(h => h.team === i);
      return `<section class="party team${i}"><div class="row"><h3>${team}</h3><small>${party.length} / 6</small></div>` +
        party.map(h=>`<div class="member"><div><b>${safe(h.name)} ${c.host === h.id ? '♛' : ''}</b>
          <small class="${h.ready?'ready':''}">${h.ready ? 'Ready' : 'Waiting'}</small></div>
          <span>${host ? button('team','Switch','',h.id) : ''}${host && h.bot ? button('unbot','Remove','',h.id) : ''}</span></div>`).join('') +
        (party.length < 6 && host ? button('bot',`+ ${team} bot`,'addBot',i) : '') + '</section>';
    }).join('');
    $('readyCount').textContent = `${c.roster.filter(h=>h.ready).length} / ${c.roster.length} ready`;
    $('host').innerHTML = host ? `<details><summary>World settings · seed ${c.seed}</summary><div class="row"><label>Seed<input type="number" id="seed" min="-2147483648" max="2147483647" value="${c.seed}"></label>${button('settings-save','Apply')}</div></details>` :
      `<p>Seed ${c.seed}</p>`;
    $('start').innerHTML = host ? button('start','Start match') : '<small>Host starts the match</small>';
    $('panel').querySelector('[data-action=ready]').textContent = self.ready ? 'Not ready' : 'Ready';
    $('editor').inert = self.ready;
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
  show('gear','Arsenal', (cursed ? '<p>Ember bolt · 70 damage, 11 range · 0.4s</p><p>Your magic heals you for 30% of the damage it deals to heroes and grunts. Structures take a quarter.</p>' : `<div class="row wrap">${state.weapons.map(w =>
    button('weapon', w, w === state.weapon ? 'primary' : '', w)).join('')}</div>`) +
    Object.entries(moves).filter(([m])=> cursed === ['Fireball','Inferno','Ashen ward','Flight'].includes(m)).map(([m, info]) => {
      const index = state.moves.indexOf(m);
      return `<div class="entry"><b>${index < 0 ? 'Locked' : index < 4 ? key('slot'+(index+1)) : 'Reserve'} · ${m}</b>
      <p>${info}</p>${index >= 4 ? [0,1,2,3].map(n => button('equip',`Replace ${n+1}`,'small',`${n},${index}`)).join('') : ''}</div>`;
    }).join(''));
}
function skillList() {
  return `<strong>${state.points} point${state.points === 1 ? '' : 's'} available</strong>` + skillRows(state.skills,state.points,false);
}
function board() {
  return `<h3>Scoreboard</h3>` + state.common.roster.map(h => `<div class="member"><b class="team${h.team}">${safe(h.name)}</b>
    ${teamName(h.team)} <span>${h.kills} K &nbsp; ${h.deaths} D</span></div>`).join('');
}
function result() {
  const c = state.common, self = c.roster.find(h => h.id === id);
  if (!c.tutorial && c.result !== 'Match abandoned') {
    preferences.kills += self.kills; preferences.deaths += self.deaths;
    if (c.winner === 3 ? self.team < 2 : c.winner === self.team) preferences.wins++;
    save();
  }
  sound(c.tutorial || (c.winner === 3 ? self.team < 2 : c.winner === self.team) ? 'win' : 'lose');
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
    case 'join': case 'team': case 'unbot': send(op, {id:n}); break;
    case 'bot': send('bot', {n}); break;
    case 'settings-save':
      if ($('seed').reportValidity()) send('settings',{seed:Number($('seed').value)});
      break;
    case 'clear-build':
      draft.fill(0); $('preset').value = ''; allocation(); break;
    case 'plus': case 'minus':
      $('preset').value = '';
      if (op === 'plus' && draft.reduce((a,b)=>a+b) < 20 && draft[n] < 10) draft[n]++;
      if (op === 'minus' && draft[n] > 0) draft[n]--;
      allocation(); break;
    case 'ready':
      if (!state.common.roster.find(h=>h.id === id).ready) send('build', {skills:draft});
      send('ready'); break;
    case 'build':
      if (!state.bank || !me.hp || me.mounted || me.machine || state.layer !== 0) { toast('Build on foot on the surface.'); break; }
      show('build','Construction',`<p>From Town Hall storage · place within 6 units on clear ground.</p><div id="catalog" class="catalog"></div>`);
      updateCatalog(); break;
    case 'place': building = value; pointer = wallStart = null; dialog.close(); break;
    case 'gear': gear(); break;
    case 'skills': show('skills','Skills',`<div id="skillList">${skillList()}</div>`); break;
    case 'spend': send('skill',{n}); break;
    case 'weapon': send('weapon',{text:value}); dialog.close(); break;
    case 'equip': {
      const [slot,index] = value.split(',').map(Number);
      send('equip',{n:slot,id:index}); dialog.close(); break;
    }
    case 'chart':
      show('chart','Atlas',`<canvas id="atlas" width="700" height="700"></canvas><p>Gold markers are team discoveries. Dim terrain is explored; dark terrain is unknown.</p>`);
      drawMap($('atlas'),true); break;
    case 'layer': surveyLayer = n; drawMap($('atlas'),true); break;
    case 'use': send('use',{id:chosen,text:value}); dialog.close(); break;
  }
}
function updateCatalog() {
  const el = $('catalog');
  if (!el || !dialog.open) return;
  const view = dialog.dataset.view;
  const site = state.things.find(e=>e.id===chosen);
  if (!me.hp || view !== 'build' && (!site || Math.hypot(site.x-me.x,site.y-me.y)>3)) { dialog.close(); return; }
  const smith = view === 'smith';
  const available = smith ? Object.fromEntries(Object.entries(recipes.smith).filter(([w])=>!state.weapons.includes(w))) :
    view === 'build' ? recipes.buildings : recipes.machines;
  const html = view === 'workshop' && site.order ?
    `<div>${site.order} · ${Math.floor(100*site.work/site.duration)}%${meter(site.work,site.duration)}
      <small>${site.work===site.duration ? 'Clear the exit to deploy.' : 'Stand together nearby to speed up production.'}</small></div>` :
    recipeCards(available,smith ? state.cargo : state.bank,view === 'build' ? 'place':'use',state.built);
  if (el.dataset.content !== html) { el.innerHTML = html; el.dataset.content = html; }
}
function openSurvey() {
  surveyLayer = 0;
  show('survey','Overlook',`<div class="row">${['Underworld','Wildlands','Highlands'].map((s,i)=>button('layer',s,'small',i-1)).join('')}</div>
    <canvas id="atlas" width="800" height="800"></canvas><p>Click to ping your team. You are exposed. Moving or taking damage ends the survey.</p>`);
  $('atlas').onclick = e => {
    const r = e.currentTarget.getBoundingClientRect();
    send('ping',{n:surveyLayer,x:96*(e.clientX-r.left)/r.width,y:96*(e.clientY-r.top)/r.height});
  };
}
const isWall = () => building === 'Wall' || building === 'Stone wall';
function placement(x,y) {
  const p = scene.point(x,y);
  if (isWall() && wallStart && Math.hypot(p.x-wallStart.x,p.z-wallStart.z) < .45) return wallStart;
  if (isWall()) {
    const join = state.things.find(e=>e.team===me.team && ['Wall','Stone wall','Gate'].includes(e.kind) && Math.hypot(e.x-p.x,e.y-p.z)<.7);
    if (join) return {x:join.x,z:join.y,existing:true};
  }
  return p;
}
document.addEventListener('click', e => {
  enableAudio(preferences);
  const btn = e.target.closest('button[data-action]');
  if (btn) { sound('click'); action(btn.dataset.action, btn.dataset.n); }
  else if (e.target === $('world') && building && isGame()) {
    const p = placement(e.clientX,e.clientY);
    if (isWall() && !wallStart) { wallStart = p; return; }
    send('place',{text:building,x:p.x,y:p.z,n:wallStart ? 1:0,ax:wallStart?.x,ay:wallStart?.z});
    building = wallStart = null;
  }
});
addEventListener('pointermove', e => { if (building) pointer = [e.clientX,e.clientY]; });

const clock = ticks => `${Math.floor(ticks / 1200)}:${String(Math.floor(ticks / 20) % 60).padStart(2,'0')}`;
const seconds = until => Math.max(0, Math.ceil((until - state.common.time) / 20));
const teamColor = ['#78beff','#ffda6c','#ff735c'];
const actions = {
  Tree:'Chop wood', Ore:'Mine ore', Crystal:'Mine crystal', Bloom:'Forage', Mushroom:'Forage', Berry:'Forage',
  Loot:'Pick up loot', Sawmill:'Take lumber', Book:'Read the forbidden book', Blacksmith:'Visit Blacksmith',
  Workshop:'Open Workshop', Ram:'Operate ram', Catapult:'Operate catapult', Farm:'Harvest food', Overlook:'Survey the world',
  Forge:'Forge sword · 4 carried ore', Shrine:'Learn Sanctuary', Grove:'Choose a grove reward',
  Spring:'Bless your horse', Watchtower:'Reveal the area', Collapse:'Clear rubble', Hall:'Deposit cargo'
};
function nearby() {
  if (state.team === 2 || me.wet || !me.hp) return null;
  if (me.machine) return {id:0,text:`Leave ${me.machine}`};
  if (me.mounted) return {id:0, text:'Dismount'};
  return state.things.map(e => {
    let text = actions[e.kind];
    if (e.team >= 0 && e.team !== me.team) return null;
    if (e.rider || e.readyAt > state.common.time) return null;
    if (e.kind === 'Farm') text += ` · ${e.food}/12`;
    if (e.kind === 'Hall' && (e.team !== me.team || !e.hp)) return null;
    if (e.kind === 'Hall' && !state.cargo.some(Boolean) && state.bank[2]) text = 'Eat provisions';
    if (e.kind === 'Horse') text = e.team === -1 ? 'Tame horse' : e.team === me.team ? 'Mount horse' : '';
    const distance = Math.hypot(e.x - me.x, e.y - me.y) - (e.kind === 'Hall' ? 1.9 : ['Workshop','Farm'].includes(e.kind) ? 1 : .5);
    if (!text || distance > 2) return null;
    return {...e, distance, text};
  }).filter(Boolean).sort((a,b) => a.distance - b.distance)[0];
}
function interact() {
  if (!near) return;
  chosen = near.id;
  if (near.kind === 'Blacksmith') {
    show('smith','Blacksmith',`<p>Craft with materials in your pack. Weapons stay with you after respawning.</p>
      <div id="catalog" class="catalog"></div>${state.moves.includes('Heavy strike') ? '<p>Heavy strike learned</p>' : button('use','Learn Heavy strike · Free','primary','Heavy strike')}`);
    updateCatalog();
  } else if (near.kind === 'Workshop') {
    show('workshop','Workshop','<p>Spend shared Town Hall resources. Operate a finished machine with E.</p><div id="catalog" class="catalog"></div>');
    updateCatalog();
  } else if (near.kind === 'Book') {
    const named = state.common.tutorial === 3;
    show('book','Break your oath?', `<p>You abandon ${teamName(me.team)}, drop your pack and gain fire magic, flight and sight of every hero.
      ${named ? 'You become Cursed. ' : ''}Destroy both Halls and survive the final hunt. If you fall, your team takes you back, and the book closes for everyone this match.</p>
      ${button('use', named ? 'Become Cursed' : 'Break the oath','danger','accept')}`);
  } else if (near.kind === 'Grove') {
    show('grove','One harvest',`<p>The other harvest will be lost.</p>${button('use','Grove bow & Second wind','','power')}${button('use','Fill pack with wood','','wood')}`);
  } else send('use',{id:chosen,text:near.text === 'Eat provisions' ? 'heal' : ''});
}
function input() {
  if (!isGame() || phase === 'end' || !me?.hp) return;
  const down = name => Number(held.has(preferences.keys[name]) ||
    name === 'sprint' && held.has('ShiftRight') && inputAction('ShiftRight') === 'sprint');
  send('input',{x:down('right')-down('left'), y:down('down')-down('up'), ax:down('east')-down('west'),
    ay:down('south')-down('north'), attack:!!down('attack'), sprint:!!down('sprint')});
  nextInput = performance.now() + 150;
}
function inputAction(code) {
  const action = Object.keys(defaults).find(k => preferences.keys[k] === code);
  if (!action && code === 'ShiftRight' && preferences.keys.sprint === 'ShiftLeft') return 'sprint';
  return action;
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
  if (!isGame() || phase === 'end') return;
  if (e.code === 'Escape') {
    if (dialog.open && !e.repeat) return;
    // Don't let the browser dismiss the menu opened by this same keypress.
    e.preventDefault();
    if (e.repeat) return;
    if (building) building = wallStart = null;
    else settings();
    return;
  }
  const op = inputAction(e.code);
  if (dialog.open) {
    if (dialog.dataset.view !== 'survey' || !['up','down','left','right'].includes(op)) return;
    dialog.close();
  }
  if (!op) return;
  e.preventDefault();
  if (e.repeat) return;
  held.add(e.code);
  input();
  if (op === 'scoreboard') { $('board').hidden = false; $('board').innerHTML = board(); }
  if (op === 'chat') {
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
  if (['gear','build','skills','map'].includes(op)) action(op === 'map' ? 'chart' : op);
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
const surveyed = document.createElement('canvas'), fog = document.createElement('canvas');
surveyed.width = surveyed.height = fog.width = fog.height = 96;
let lastMask;
function drawMap(el, large) {
  const ctx = el.getContext('2d'), size = el.width, unit = size/96;
  const survey = large && dialog.dataset.view === 'survey' && state.watching;
  const level = survey ? surveyLayer : state.layer, terrain = survey ? surveyed : atlas;
  const rows = survey ? surveyMaps[level] : state.map;
  if (rows && (!survey || surveyed.dataset.layer !== `${state.common.id}:${level}`)) {
    const g = terrain.getContext('2d');
    terrain.dataset.layer = `${state.common.id}:${level}`;
    rows.forEach((row,y) => [...row].forEach((cell,x) => {
      g.fillStyle = cell === '#' ? (level === 0 ? '#848a90' : '#0f2025') : cell === '~' ? '#4586a2' : level === -1 ? '#625267' : '#405b42';
      g.fillRect(x,y,1,1);
    }));
  }
  ctx.imageSmoothingEnabled = false;
  ctx.drawImage(terrain,0,0,size,size);
  if (!survey && !state.common.tutorial) {
    if (lastMask !== state.explored) {
      lastMask = state.explored;
      const bytes = atob(lastMask), g = fog.getContext('2d');
      g.fillStyle = '#071414'; g.fillRect(0,0,96,96);
      for (let i=0;i<96*96;i++) if (bytes.charCodeAt(i>>3) & (1<<(i%8))) g.clearRect(i%96,Math.floor(i/96),1,1);
    }
    ctx.fillStyle = '#07141488'; ctx.fillRect(0,0,size,size);
    ctx.drawImage(fog,0,0,size,size);
    ctx.save(); ctx.beginPath();
    for (const s of state.visionSources) {
      ctx.moveTo((s.x+s.radius)*unit,s.y*unit);
      ctx.arc(s.x*unit,s.y*unit,s.radius*unit,0,Math.PI*2);
    }
    ctx.clip(); ctx.drawImage(atlas,0,0,size,size); ctx.restore();
  }
  ctx.font = 'bold 16px system-ui'; ctx.textAlign = 'center';
  for (const e of [...state.sites, ...(level === 0 ? state.halls : [])]) {
    if (e.layer !== level) continue;
    ctx.fillStyle = e.kind === 'Hall' ? teamColor[e.team] : e.kind === 'Book' ? '#ff5951' : '#f3cf7b';
    const x = e.x*unit, y = e.y*unit, r = e.kind === 'Hall' ? 11 : 6;
    ctx.fillRect(x-r,y-r,r*2,r*2);
    if (large) {
      ctx.strokeStyle = '#0c1818'; ctx.lineWidth = 4;
      ctx.strokeText(e.kind,x,y+25); ctx.fillText(e.kind,x,y+25);
    }
  }
  for (const h of state.heroes) {
    if (!h.hp || h.layer !== level && (survey || !h.watching && state.team !== 2)) continue;
    ctx.beginPath(); ctx.arc(h.x*unit,h.y*unit,8,0,Math.PI*2);
    ctx.strokeStyle = h.id === id ? 'white' : '#11201d'; ctx.lineWidth = 4; ctx.stroke();
    ctx.fillStyle = teamColor[h.team];
    if (h.layer === level) ctx.fill();
    else { ctx.strokeStyle = ctx.fillStyle; ctx.stroke(); }
    if (survey) {
      ctx.strokeStyle = '#0a1619';
      ctx.strokeText(h.name,h.x*unit,h.y*unit-12); ctx.fillText(h.name,h.x*unit,h.y*unit-12);
    }
  }
  if (state.ping?.layer === level) {
    const x = state.ping.x*unit, y = state.ping.y*unit;
    ctx.beginPath(); ctx.arc(x,y,12+state.common.time%10,0,2*Math.PI);
    ctx.strokeStyle = '#ff9950'; ctx.lineWidth = 4; ctx.stroke();
  }
  if (survey) {
    for (const b of dialog.querySelectorAll('[data-action=layer]')) b.classList.toggle('primary',Number(b.dataset.n)===level);
  }
}
function hud() {
  const c = state.common, cursed = me.team === 2, alive = me.hp > 0;
  $('hud').classList.toggle('cursed',cursed);
  $('pack').hidden = $('storage').hidden = cursed;
  if (!cursed) {
    $('pack').innerHTML = inventory('Backpack',state.cargo,state.packSize);
    const army = state.warband;
    let storage = inventory('Town Hall',state.bank,state.capacity);
    if (army && (army.count || state.built.Barracks)) {
      const status = !state.capacity ? 'Hall lost' : !state.built.Barracks ? 'no Barracks' :
        !state.built.House ? 'no House' : army.count >= army.cap ? 'full' : 'training';
      storage += `<div class="row warband"><small>Warband ${army.count}/${army.cap} · ${status}</small><small>Marches in ${seconds(army.wave)}s</small></div>`;
    }
    $('storage').innerHTML = storage;
  }
  updateCatalog();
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
  const objective = me.machine ? (me.machine === 'Ram' ? 'Aim at a nearby structure and hold Space.' : 'Stop 5–14 units away. Aim and hold Space.') :
    phase === 'hunt' ? cursed ? 'Survive until time runs out!' : 'Both teams: defeat the remaining betrayers!' :
    cursed ? `Burn both Halls. Hold ${key('slot2')} to aim Inferno.` :
    state.cargo.some(Boolean) ? 'Return cargo to your Hall before you fall.' : 'Chop trees for wood. Spend stored wood on defenses.';
  $('guide').innerHTML = roundHelp ? `<strong>${objective}</strong><br>` +
    (c.tutorial ? safe(chapters[c.tutorial-1][1]) : `Move ${['up','left','down','right'].map(key).join('')} · Sprint ${key('sprint')} · Aim ${key('north')}/${key('south')}/${key('west')}/${key('east')}<br>Attack ${key('attack')} · Interact ${key('interact')} · Scores ${key('scoreboard')} · Chat ${key('chat')}`) : '';
  $('log').innerHTML = c.feed.slice(-4).map(line=>`<div>${safe(line)}</div>`).join('');
  if ($('history')) $('history').innerHTML = c.feed.map(line=>`<div>${safe(line)}</div>`).join('');
  near = nearby();
  const hint = building ? `${isWall() ? wallStart ? 'Click end · same spot for one segment' : 'Click wall start' : `Click to place ${building}`} · Esc to cancel` :
    !alive ? `Respawn in ${seconds(state.respawn)}s` : me.wet ? 'Swimming · cannot attack' :
      near ? `${key('interact')} · ${near.text}` : state.watching ? 'Overlook · your location is exposed' :
      state.charge >= 40 ? 'Mounted charge ready' : '';
  const ping = state.ping ? `${state.ping.name} pinged ${['Underworld','Wildlands','Highlands'][state.ping.layer+1]}` : '';
  $('prompt').textContent = [ping,state.notice,hint].filter(Boolean).join('   /   ');
  if (near?.full > 1 && state.nextUse > c.time) $('prompt').insertAdjacentHTML('beforeend',meter(12+c.time-state.nextUse,12));
  const slots = (me.machine ? [me.machine] : [me.weapon,...state.moves.slice(0,4)]).map((move,i) =>
    `<div class="slot"><kbd>${key(i ? `slot${i}` : 'attack')}</kbd>${move}${i && seconds(state.cool[i]) ? ` ${seconds(state.cool[i])}s` : ''}</div>`).join('');
  const machineRow = me.machine ? `<div class="row"><b>${me.machine}</b><b>${Math.ceil(me.machineHp)} / ${me.machineMax} HP</b></div>
    ${meter(me.machineHp,me.machineMax,me.machineHp > me.machineMax * .5 ? 'health' : me.machineHp > me.machineMax * .25 ? 'warning' : 'full')}` : '';
  const html = `<div class="row"><b class="team${me.team}">${safe(me.name)}</b><b>${Math.ceil(me.hp)} / ${me.max} HP ${me.shield ? `+${Math.ceil(me.shield)}` : ''}</b></div>
    ${meter(me.hp,me.max,'health')}${machineRow}<div class="energy"><small>Stamina</small>${meter(state.stamina,100,'stamina')}<small>${Math.ceil(state.stamina)}</small></div><div class="row wrap">${slots}</div>` +
    (cursed ? 'All heroes revealed' : '');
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
      const pos = placement(...pointer);
      const inRange = Math.hypot(me.x-pos.x,me.y-pos.z) <= 6;
      const a = wallStart || pos, steps = Math.ceil(Math.hypot(a.x-pos.x,a.z-pos.z)/2);
      const units = steps+1-Number(!!a.existing)-Number(steps>0 && !!pos.existing);
      const cost = recipes.buildings[building], wood = cost.wood*units, ore = cost.ore*units, crystal = cost.crystal*units;
      const unmet = cost.needs && (state.built[cost.needs] || 0) < cost.needCount;
      const ok = inRange && !unmet && wood<=state.bank[0] && ore<=state.bank[1] && crystal<=state.bank[3];
      for (let i=0;i<=steps;i++) {
        const t = i/Math.max(1,steps);
        zone(a.x+(pos.x-a.x)*t,a.z+(pos.z-a.z)*t,1,ok ? '#cdff9a' : '#ff5252');
      }
      ctx.font = 'bold 14px system-ui'; ctx.textAlign = 'center';
      ctx.fillStyle = '#071414'; ctx.fillRect(pointer[0]-105,pointer[1]-48,210,26);
      ctx.fillStyle = ok ? '#cdff9a' : '#ff9284';
      ctx.fillText(`${units} × ${building} · ${wood} wood · ${ore} ore${crystal ? ` · ${crystal} crystal` : ''}${unmet ? ` · Need ${cost.needCount} ${cost.needs}` : ''}`,pointer[0],pointer[1]-30);
    }
  }
  if (aiming) zone(me.x + me.ax*infernoRange(),me.y + me.ay*infernoRange(),4,'#ff7337');
  const pulse = 2.4 + .35 * Math.sin(performance.now() / 350);
  for (const s of state.sites)
    if (['Cave','Exit','Incline','Descent'].includes(s.kind) && s.layer === state.layer) zone(s.x,s.y,pulse,'#7ee6ff');
  ctx.textAlign = 'center'; ctx.font = 'bold 13px system-ui'; ctx.lineWidth = 3;
  const sites = new Set(state.sites.map(e=>e.id));
  for (const e of [...state.things,...state.heroes]) {
    if (e.layer != null && e.layer !== state.layer || e.kind && !sites.has(e.id) && !e.max || !e.kind && !e.hp) continue;
    const machine = e.kind === 'Ram' || e.kind === 'Catapult', minion = e.kind === 'Grunt' || e.kind === 'Warrior';
    let [x,y] = scene.project(e.x,e.y,e.kind === 'Hall' ? 5 : minion ? 1.5 : e.mounted || e.flying ? 3.4 : 2.3);
    if (x < 0 || y < 0 || x > innerWidth || y > innerHeight) continue;
    // Warbands get crowded: grunts only show a small health bar once they are hurt.
    if (minion) {
      if (e.hp < e.max) {
        ctx.fillStyle = '#142225'; ctx.fillRect(x-13,y,26,4);
        ctx.fillStyle = teamColor[e.team] || '#e18555'; ctx.fillRect(x-12,y+1,24*e.hp/e.max,2);
      }
      continue;
    }
    if (machine && e.rider) y -= 38;
    const label = e.name || e.order || (machine ? `${e.kind} ${Math.ceil(e.hp)}/${e.max}` : e.kind);
    ctx.strokeStyle = '#132120'; ctx.strokeText(label,x,y);
    ctx.fillStyle = teamColor[e.team] || '#ffe4a4'; ctx.fillText(label,x,y);
    if (e.max) {
      ctx.fillStyle = '#142225'; ctx.fillRect(x-22,y+4,44,5);
      ctx.fillStyle = teamColor[e.team] || '#e18555'; ctx.fillRect(x-21,y+5,42*e.hp/e.max,3);
    }
    if (e.readyAt > state.common.time || e.order) {
      const progress = e.order ? e.work/e.duration : (state.common.time-e.started)/(e.readyAt-e.started);
      ctx.fillStyle = '#142225'; ctx.fillRect(x-32,y+11,64,7);
      ctx.fillStyle = '#ffca75'; ctx.fillRect(x-31,y+12,62*progress,5);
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
