import { test, expect } from '@playwright/test';

async function enter(page, name) {
  await page.goto('/');
  await expect(page.locator('#connection')).toHaveText('Connected');
  await page.getByLabel('Your name').fill(name);
}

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
  await expect(page.locator('#panel')).not.toContainText('Cursed');
  await page.getByRole('button',{name:'+ Yellow bot'}).click();
  await page.getByRole('button',{name:'+ Blue bot'}).click();
  await expect(page.locator('#members')).toContainText('Bot');
  await expect(page.locator('#members .member')).toHaveCount(3);
  await page.getByRole('button',{name:'Remove'}).first().click();
  await expect(page.locator('#members .member')).toHaveCount(2);
  await page.getByRole('button',{name:'Ready',exact:true}).click();
  await page.getByText('Start match').click();
  await expect(page.locator('#belt')).toContainText('Birch');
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
  await expect(page.locator('#belt')).toContainText('Pack 6/0/0');
  await page.keyboard.down('a');
  await page.waitForTimeout(380);
  await page.keyboard.up('a');
  await expect(page.locator('#prompt')).toContainText('Deposit cargo');
  await page.keyboard.press('e');
  await expect(page.locator('#belt')).toContainText('Hall 6/0/0');
  await page.keyboard.press('m');
  await expect(page.locator('#atlas')).toBeVisible();
  await page.keyboard.press('Escape');
  await page.keyboard.press('b');
  await page.getByText('Wall · 6 wood').click();
  await page.mouse.click(530, 520);
  await expect(page.locator('#belt')).toContainText('Hall 0/0/0');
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
  await expect(page.locator('#dialog')).toContainText('one life');
  await page.getByRole('button',{name:'Become Cursed'}).click();
  await expect(page.locator('#belt')).toContainText('Ember bolt');
  for (const key of ['1','2','3','4']) await page.keyboard.press(key);
  await expect(page.locator('#result')).toContainText('Training complete');
});
