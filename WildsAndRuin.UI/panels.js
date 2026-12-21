export const presets = {
  Warrior: [7,0,0,0,9,2,2], Lumberjack: [5,3,9,0,2,1,0], Miner: [5,1,2,9,2,1,0],
  Scout: [3,3,0,0,3,7,4], Hunter: [4,4,0,0,5,3,4], Balanced: [4,3,3,3,3,2,2]
};
const skills = ['Health','Foraging','Woodcutting','Mining','Combat','Scouting','Taming'];
function effect(i, n) {
  const bonus = Math.floor(n/2);
  return [
    `${150 + 15*n} HP`, `${4 + bonus} berries${n >= 2 ? ' + mushrooms' : ''}${n >= 4 ? ' + blooms' : ''}`,
    `${5 + bonus} wood`, `${4 + bonus} ore${n >= 4 ? ' + crystals' : ''}`,
    `+${n*5}% damage`, `${10+n} sight`, `${Math.ceil(8/(1+n))} taming action${n>=7?'':'s'}`
  ][i];
}
export function skillRows(levels, left, lobby) {
  return skills.map((s,i) => {
    const n = levels[i], now = effect(i,n);
    let next = n+1;
    while (next <= 10 && effect(i,next) === now) next++;
    const change = (op, label, disabled) =>
      `<button data-action="${op}" data-n="${i}" aria-label="${op === 'minus' ? 'Decrease' : 'Increase'} ${s}" ${disabled ? 'disabled' : ''}>${label}</button>`;
    return `<div class="skill">
      <div><div class="skillName">${s}<span>${n} / 10</span></div>
      <div class="pips">${Array.from({length:10},(_,k)=>`<i class="${k<n?'on':''}"></i>`).join('')}</div>
      <small>${now}${next <= 10 ? ` → ${effect(i,next)} at ${next}` : ' · Maximum effect'}</small></div>
      <div class="adjust">${lobby ? change('minus','−',!n) : ''}${change(lobby?'plus':'spend','+',!left || n===10)}</div></div>`;
  }).join('');
}

export function meter(value, max, style = '') {
  const width = max ? Math.min(100, Math.max(0, 100*value/max)) : 0;
  return `<div class="meter ${style}" role="meter" aria-label="${style || 'Progress'}" aria-valuenow="${Math.round(width)}" aria-valuemin="0" aria-valuemax="100"><i style="width:${width}%"></i></div>`;
}
const icons = [
  '<path d="M12 1 5 10h3L3 17h7v5h4v-5h7l-5-7h3Z"/>',
  '<path d="m3 8 7-6 9 3 3 11-9 6-11-5Zm3 1 5 2 5-5-6-1Zm7 5v5l6-4-1-6Z" fill-rule="evenodd"/>',
  '<path d="M12 7Q13 0 20 2q-1 5-8 5ZM4 9q3-3 8 0 5-3 8 0 4 6-4 13l-4-1-4 1Q0 15 4 9Z"/>',
  '<path d="M6 3h12l4 6-10 13L2 9Zm1.5 6L12 18l4.5-9Z" fill-rule="evenodd"/>'
];
const names = ['Wood','Ore','Food','Crystal'];
function material(i, text) {
  return `<span class="mat mat${i}"><svg viewBox="0 0 24 24" aria-hidden="true">${icons[i]}</svg>${names[i]} <b>${text}</b></span>`;
}
export function inventory(title, stock, max) {
  const used = stock.reduce((a,b)=>a+b,0), percent = max ? Math.round(100*used/max) : 0;
  const status = !max ? 'Lost' : used >= max ? 'Full' : `${percent}%`;
  return `<div class="row"><b>${title}</b><small>${used}/${max} · ${status}</small></div>
    ${meter(used,max,used>=max?'full':percent>=80?'warning':'capacity')}
    <div class="materials">${stock.map((n,i)=>material(i,n)).join('')}</div>`;
}

const details = {
  Wall:'Click two endpoints · 180 HP per segment', 'Stone wall':'Connected stonework · 450 HP per segment',
  Gate:'Friendly passage · can replace a wall', Barricade:'Quick cover',
  Store:'Warehouse · +150 shared capacity', Lookout:'Reveals 22 units for your team',
  Farm:'Harvest up to 12 food · grows 3 every 15s', Turret:'Archer tower · 14 damage/s',
  Workshop:'Craft siege machines here', Ram:'120 damage every 2s · melee',
  Catapult:'150 damage every 5s · stop to fire at range 5–14',
  House:'Grunt gathers wood and ore across the map · joins the warband when none is reachable',
  Ballista:'Shoots enemy siege machines · range 17 · 70 vs catapults, 35 vs rams',
  Barracks:'Each House trains a warrior every 30s · up to 50 fighters march on the enemy Hall each minute',
  Sword:'24 damage · 0.55s swing', Bow:'22 damage · 8 range', 'Long axe':'48 damage · 1.15s swing'
};
export function recipeCards(recipes, stock, action, built = {}) {
  return Object.entries(recipes).map(([name,r])=>{
    const cost = [r.wood,r.ore,0,r.crystal], missing = [];
    const have = built[r.needs] || 0, unmet = !!r.needs && have < r.needCount;
    const bars = cost.map((n,i)=>{
      if (!n) return '';
      if (stock[i] < n) missing.push(`${n-stock[i]} ${names[i].toLowerCase()}`);
      return `<div>${material(i,`${stock[i]}/${n}`)}${meter(stock[i],n,stock[i] >= n ? 'enough':'warning')}</div>`;
    }).join('');
    const needs = !r.needs ? '' : `<small class="${unmet ? 'short' : 'met'}">Requires ${r.needCount > 1 ?
      `${r.needCount} finished ${r.needs}s · ${Math.min(have,r.needCount)}/${r.needCount}` : `a finished ${r.needs}`}</small>`;
    return `<button class="recipe" data-action="${action}" data-n="${name}" ${missing.length || unmet ? 'disabled' : ''}>
      <strong>${name}</strong><small>${details[name]}${r.seconds ? ` · ${r.seconds}s` : ''}${r.limit ? ` · Limit ${r.limit}` : ''}</small>
      <div class="costs">${bars}</div>${needs}${missing.length ? `<small class="short">Need ${missing.join(' and ')}</small>` : ''}</button>`;
  }).join('');
}
