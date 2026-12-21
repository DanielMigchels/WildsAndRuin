import { test, expect } from '@playwright/test';

async function enter(page, name) {
  await page.goto('/');
  await expect(page.locator('#connection')).toHaveText('Connected');
  await page.getByLabel('Your name').fill(name);
}

test('the entry page, fallback and assets use the current uncached build', async ({request}) => {
  const manifest = await request.get('/version.json');
  expect(manifest.headers()['cache-control']).toBe('no-store');
  const {version} = await manifest.json();
  expect(version).toMatch(/^[a-f0-9]{64}$/);
  for (const path of ['/', '/index.html', '/lobby']) {
    const page = await request.get(path);
    expect(page.headers()['cache-control']).toBe('no-store');
    const html = await page.text();
    expect(html).toContain(`data-version="${version}"`);
    expect(html).toContain(`game.js?v=${version}`);
    expect(html).toContain(`game.css?v=${version}`);
  }
  for (const path of ['game.js', 'game.css']) {
    const asset = await request.get(`/${path}?v=${version}`);
    expect(asset.ok()).toBe(true);
    expect(asset.headers()['cache-control']).toBe('no-store');
  }
});

test('a new build reloads an active match but a failed update check does not', async ({page}) => {
  const initial = page.waitForResponse('**/version.json');
  await enter(page, 'Rowan');
  await initial;
  await page.getByText('Tutorial').click();
  await page.getByText('1. Gather & build').click();
  await expect(page.locator('#hud')).toBeVisible();
  await page.route('**/version.json', route => route.fulfill({status:503}), {times:1});
  const retry = page.waitForEvent('console', msg => msg.text().includes('Game update check failed'));
  await page.evaluate(() => window.dispatchEvent(new Event('online')));
  await retry;
  await expect(page.locator('#hud')).toBeVisible();
  await page.route('**/version.json', route => route.fulfill({json:{version:'a'.repeat(64)}}), {times:1});
  await page.evaluate(() => window.dispatchEvent(new Event('online')));
  await expect(page.locator('#menu')).toBeVisible();
  await expect(page.locator('#connection')).toHaveText('Connected');
  await expect(page.getByLabel('Your name')).toHaveValue('Rowan');
});

test('two players chat, ready up, start together and handle a departure', async ({ browser }) => {
  const host = await browser.newPage(), guest = await browser.newPage();
  const errors = [];
  for (const p of [host,guest]) p.on('pageerror', e => errors.push(e.message));
  await enter(host,'Juniper');
  await host.getByText('Start playing').click();
  await host.getByText('Create lobby').click();
  await expect(host.locator('#members')).toContainText('Juniper');
  await enter(guest,'Larch');
  await guest.getByText('Start playing').click();
  await expect(guest.locator('#rooms')).toContainText('Juniper');
  await guest.getByRole('button',{name:'Join',exact:true}).click();
  await expect(host.locator('#members')).toContainText('Larch');
  await guest.locator('#say').fill('Meet at the forge');
  await guest.locator('#say').press('Enter');
  await expect(host.locator('#messages')).toContainText('Meet at the forge');
  await host.getByText('Start match').click();
  await expect(host.locator('#toast')).toContainText('ready');
  for (const p of [host,guest]) await p.getByRole('button',{name:'Ready',exact:true}).click();
  await expect(host.locator('#members')).not.toContainText('Waiting');
  await host.getByText('Start match').click();
  await expect(host.locator('#belt')).toContainText('Juniper');
  await expect(guest.locator('#belt')).toContainText('Larch');
  await host.keyboard.press('Enter');
  await host.locator('#line').fill('The hunt is on');
  await host.locator('#line').press('Enter');
  await expect(guest.locator('#log')).toContainText('The hunt is on');
  await guest.getByRole('button',{name:'Menu',exact:true}).click();
  await guest.getByText('Leave match').click();
  await expect(host.locator('#result')).toContainText('Match abandoned');
  await expect(guest.locator('#menu')).toBeVisible();
  expect(errors).toEqual([]);
  await host.close(); await guest.close();
});

test('a solo host starts against bots from an empty build and keeps unspent points', async ({page}) => {
  const errors = [];
  page.on('pageerror', e => errors.push(e.message));
  await enter(page,'Birch');
  await page.getByText('Start playing').click();
  await page.getByText('Create lobby').click();
  await expect(page.locator('#allocation')).toContainText('20 points left');
  await expect(page.locator('#weapon')).toHaveCount(0);
  await page.getByLabel('Build preset').selectOption('Scout');
  await expect(page.locator('#allocation')).toContainText('0 points left');
  await page.getByRole('button',{name:'Decrease Scouting'}).click();
  await expect(page.locator('#allocation')).toContainText('1 point left');
  await page.getByRole('button',{name:'Reset',exact:true}).click();
  await expect(page.locator('#allocation')).toContainText('20 points left');
  await expect(page.locator('#panel')).not.toContainText('Cursed');
  await page.getByRole('button',{name:'+ Yellow bot'}).click();
  await page.getByRole('button',{name:'+ Blue bot'}).click();
  await expect(page.locator('#members')).toContainText('(bot)');
  await expect(page.locator('#members .member')).toHaveCount(3);
  await page.getByRole('button',{name:'Remove'}).first().click();
  await expect(page.locator('#members .member')).toHaveCount(2);
  await page.getByRole('button',{name:'Ready',exact:true}).click();
  await page.getByText('Start match').click();
  await expect(page.locator('#belt')).toContainText('Birch');
  await expect(page.locator('#belt')).toContainText('Knife');
  await page.keyboard.down('Shift');
  await page.keyboard.down('d');
  await expect(page.locator('.stamina')).not.toHaveAttribute('aria-valuenow','100');
  await page.keyboard.up('d');
  await page.keyboard.up('Shift');
  await page.keyboard.press('k');
  await page.getByRole('button',{name:'Increase Combat'}).click();
  await expect(page.locator('#skillList')).toContainText('19 points available');
  await page.keyboard.press('Escape');
  await expect(page.locator('#dialog')).not.toBeVisible();
  await page.keyboard.press('Escape');
  await expect(page.getByRole('button',{name:'Leave match'})).toBeVisible();
  await page.keyboard.press('Escape');
  await expect(page.locator('#dialog')).not.toBeVisible();
  await expect(page.locator('#hud')).not.toContainText('Cursed');
  await page.waitForTimeout(1500);
  expect(errors).toEqual([]);
});

test('practice: gather, deposit, build and inspect the atlas', async ({page}) => {
  await enter(page,'Ash');
  await page.getByText('Tutorial').click();
  await page.getByText('1. Gather & build').click();
  await expect(page.locator('#prompt')).toContainText('Chop wood');
  await page.keyboard.press('e');
  await expect(page.locator('#pack')).toContainText('5/50 · 10%');
  await page.keyboard.down('a');
  await page.waitForTimeout(380);
  await page.keyboard.up('a');
  await expect(page.locator('#prompt')).toContainText('Deposit cargo');
  await page.keyboard.press('e');
  await expect(page.locator('#storage')).toContainText('5/200');
  await page.keyboard.press('m');
  await expect(page.locator('#atlas')).toBeVisible();
  await page.keyboard.press('Escape');
  await page.keyboard.press('b');
  await expect(page.locator('[data-n="Workshop"]')).toBeDisabled();
  await expect(page.locator('[data-n="House"]')).toBeDisabled();
  await expect(page.locator('[data-n="House"]')).toContainText('Requires a finished Farm');
  await expect(page.locator('[data-n="House"]')).not.toContainText('Limit');
  await expect(page.locator('[data-n="Ballista"]')).toContainText('Requires a finished Workshop');
  await expect(page.locator('[data-n="Barracks"]')).toContainText('Requires a finished House');
  await page.locator('[data-n="Wall"]').click();
  await page.mouse.dblclick(530, 520);
  await expect(page.locator('#storage')).toContainText('0/200');
  await expect(page.locator('#result')).toContainText('Training complete');
  await page.getByText('Next chapter').click();
  await expect(page.locator('#top')).toContainText('Fight & explore');
});

test('the book warns before conversion and all four Cursed abilities work', async ({page}) => {
  await enter(page,'Thorn');
  await page.getByText('Tutorial').click();
  await page.getByText('3. The betrayal').click();
  await expect(page.locator('#top')).toContainText('The betrayal');
  await page.keyboard.down('d');
  await page.keyboard.down('s');
  await expect(page.locator('#place')).toContainText('Underworld', {timeout:10000});
  await expect(page.locator('#prompt')).toContainText('Read the forbidden book', {timeout:6000});
  await page.keyboard.up('d');
  await page.keyboard.up('s');
  await page.keyboard.press('e');
  await expect(page.locator('#dialog')).toContainText('book closes for everyone this match');
  await page.getByRole('button',{name:'Become Cursed'}).click();
  await expect(page.locator('#belt')).toContainText('Ember bolt');
  for (const key of ['1','2','3','4']) await page.keyboard.press(key);
  await expect(page.locator('#result')).toContainText('Training complete');
});
