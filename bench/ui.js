const { chromium } = require('playwright'); const fs = require('fs');
(async () => {
  const { base } = JSON.parse(fs.readFileSync('/b/ui.json')); const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1280, height: 900 }, locale: 'de-DE' });
  p.on('pageerror', e => console.log('PAGEERROR', e.message));
  p.on('request', r => { if (/Unmatch|\/Refresh/.test(r.url())) console.log('REQ', r.method(), r.url().replace(base, '')); });
  let n = 1; const shot = async () => p.screenshot({ path: `/b/ui${++n}.jpg`, type: 'jpeg', quality: 45 });
  await p.goto(base + '/web/'); await p.waitForTimeout(8000);
  const user = p.locator('#txtManualName'); if (!await user.isVisible()) { const m = p.locator('.btnManual'); if (await m.isVisible()) await m.click(); }
  await user.fill('u'); await p.locator('#txtManualPassword').fill('pw'); await p.locator('.manualLoginForm button[type=submit]').click(); await p.waitForTimeout(6000);
  const ids = await p.evaluate(async () => { const c = window.ApiClient; const r = await c.getItems(c.getCurrentUserId(), { Recursive: true, IncludeItemTypes: 'CollectionFolder' }); return (await c.getUserViews({}, c.getCurrentUserId())).Items.map(x => [x.Name, x.Id, x.CollectionType]); });
  const lib = ids.find(x => x[2] === 'movies')[1];
  const state = () => p.evaluate(async lib => { const c = window.ApiClient; const r = await c.getItems(c.getCurrentUserId(), { Recursive: true, ParentId: lib, IncludeItemTypes: 'Movie', Fields: 'ProviderIds', SortBy: 'SortName' }); return r.Items.map(x => x.Name + ':' + (x.ProviderIds.Tmdb || '-') + (x.IsUnmatched ? '!' : '')).join(' | '); }, lib);
  console.log('VORHER', await state());
  await p.goto(base + '/web/#/movies?topParentId=' + lib + '&collectionType=movies'); await p.waitForTimeout(7000);
  const cards = p.locator('.page:not(.hide) .card[data-id]');
  const select = async () => { await cards.nth(0).click({ button: 'right' }); await p.waitForTimeout(1200); await p.locator('[data-id=multiSelect]').click(); await p.waitForTimeout(1200); await cards.nth(1).click(); await cards.nth(2).click(); await p.waitForTimeout(500); };
  const menu = async () => { await p.locator('.btnSelectionPanelOptions').click(); await p.waitForTimeout(1500); console.log('MENU', (await p.locator('.actionSheetMenuItem').allInnerTexts()).map(x => x.trim()).join(' | ')); };
  await select(); console.log('AUSGEWAEHLT', await p.locator('.itemSelectionCount').innerText()); await menu(); await shot();
  await p.locator('[data-id=refresh]').click(); await p.waitForTimeout(1500); await shot(); await p.locator('.btnSubmit').last().click(); await p.waitForTimeout(6000);
  await p.reload(); await p.waitForTimeout(7000);
  await select(); await menu(); await p.locator('[data-id=unmatch]').click(); await p.waitForTimeout(1500); await shot(); await p.locator('.btnSubmit').last().click(); await p.waitForTimeout(5000); await shot();
  console.log('NACHHER', await state());
  await b.close();
})().catch(e => { console.log('UIFEHLER', e.message); process.exit(1); });
