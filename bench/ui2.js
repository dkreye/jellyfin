const { chromium } = require('playwright');
(async () => {
  const base = process.argv[2]; const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1280, height: 900 }, locale: 'de-DE' });
  p.on('pageerror', e => console.log('PAGEERROR', e.message)); p.on('console', m => { if (m.type() === 'error') console.log('KONSOLE', m.text().slice(0, 300)); });
  await p.goto(base + '/web/'); await p.waitForTimeout(9000);
  const user = p.locator('#txtManualName'); if (!await user.isVisible()) { const m = p.locator('.btnManual'); if (await m.isVisible()) await m.click(); }
  await user.fill('u'); await p.locator('#txtManualPassword').fill('pw'); await p.locator('.manualLoginForm button[type=submit]').click(); await p.waitForTimeout(6000);
  await p.goto(base + '/web/#/dashboard/plugins/fb7580cf576d49918e560b4520c111d3?name=ThePornDB'); await p.waitForTimeout(5000);
  console.log('PLUGINSEITE', (await p.locator('body').innerText()).replace(/\s+/g, ' ').slice(0, 900)); await p.screenshot({ path: '/b/ui2.jpg', type: 'jpeg', quality: 45 });
  await p.goto(base + '/web/#/configurationpage?name=ThePornDB'); await p.waitForTimeout(6000);
  console.log('FELDER', (await p.locator('#ThePornDBConfigurationPage label').allInnerTexts()).map(x => x.trim()).join(' | '));
  const a = p.locator('#CollectionAliases'); console.log('ALIAS', await a.count(), await a.count() && await a.isVisible());
  if (await a.count()) { await a.scrollIntoViewIfNeeded(); await p.waitForTimeout(500); await p.screenshot({ path: '/b/ui3.jpg', type: 'jpeg', quality: 45 });
    await a.fill('Blacked.*:Blacked\nTushy.*:Tushy'); await p.locator('#ThePornDBConfigForm button[type=submit]').click(); await p.waitForTimeout(3000); await p.reload(); await p.waitForTimeout(7000); console.log('GESPEICHERT', JSON.stringify(await a.inputValue())); await a.scrollIntoViewIfNeeded(); await p.screenshot({ path: '/b/ui4.jpg', type: 'jpeg', quality: 45 }); }
  await b.close();
})().catch(e => { console.log('UIFEHLER', e.message); process.exit(1); });
