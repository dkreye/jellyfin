const { chromium } = require('playwright');
(async () => {
  const base = process.argv[2]; const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1280, height: 1400 }, locale: 'de-DE' });
  p.on('pageerror', e => console.log('UI PAGEERROR', e.message));
  await p.goto(base + '/web/'); await p.waitForTimeout(9000);
  const user = p.locator('#txtManualName'); if (!await user.isVisible()) { const m = p.locator('.btnManual'); if (await m.isVisible()) await m.click(); }
  await user.fill('u'); await p.locator('#txtManualPassword').fill('pw'); await p.locator('.manualLoginForm button[type=submit]').click(); await p.waitForTimeout(6000);
  const open = async () => { await p.goto(base + '/web/#/dashboard'); await p.waitForTimeout(3000); await p.goto(base + '/web/#/configurationpage?name=ThePornDB'); await p.waitForTimeout(6000); console.log('UI Felder', JSON.stringify(await p.locator('#OfficialRating').inputValue()), JSON.stringify(await p.locator('#Genre').inputValue())); };
  await open(); await p.screenshot({ path: '/b/ui.jpg', type: 'jpeg', quality: 40 });
  await p.locator('#OfficialRating').fill('X'); await p.locator('#Genre').fill(''); await p.locator('#ThePornDBConfigForm button[type=submit]').click(); await p.waitForTimeout(3000); await open();
  await b.close();
})().catch(e => { console.log('UI Error', e.message); process.exit(0); });
