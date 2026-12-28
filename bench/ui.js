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
  p.on('request', r => { if (/isMatched/i.test(r.url())) console.log('REQ', r.url().replace(base, '').replace(/.*(isMatched=[a-z]+).*/i, '$1')); });
  const names = async () => (await p.locator('.page:not(.hide) .card[data-id] .cardText-first').allInnerTexts()).map(x => x.trim()).join(' | ');
  // Films start matched, so take the id away from the first one
  await p.evaluate(async lib => { const c = window.ApiClient; const r = await c.getItems(c.getCurrentUserId(), { Recursive: true, ParentId: lib, IncludeItemTypes: 'Movie', SortBy: 'SortName', Limit: 1 }); await c.ajax({ type: 'POST', url: c.getUrl('Items/' + r.Items[0].Id + '/Unmatch') }); }, lib);
  await p.waitForTimeout(4000); console.log('JETZT', await state()); await p.reload(); await p.waitForTimeout(7000);
  console.log('ALLE', await names());
  await p.locator('button[title=Filter]').click(); await p.waitForTimeout(1000); await p.locator('#filtersStatus-header').click(); await p.waitForTimeout(1000); await shot();
  const box = l => p.locator('.MuiPopover-root label').filter({ hasText: new RegExp('^' + l + '$') });
  await box('Nicht zugeordnet').click(); await p.waitForTimeout(4000); console.log('NICHT', await names()); await shot();
  await box('Zugeordnet').click(); await p.waitForTimeout(4000); console.log('ZUGEORDNET', await names(), 'nicht:', await box('Nicht zugeordnet').locator('input').isChecked()); await shot();
  await box('Zugeordnet').click(); await p.waitForTimeout(4000); console.log('OHNE', await names()); await shot();
  await b.close();
})().catch(e => { console.log('UIFEHLER', e.message); process.exit(1); });
