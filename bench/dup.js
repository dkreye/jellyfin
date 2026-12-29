const { chromium } = require('playwright'); const fs = require('fs');
(async () => {
  const base = process.argv[2]; const lib = fs.readFileSync('/b/lib', 'utf8'); const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1280, height: 900 }, locale: 'de-DE' });
  p.on('pageerror', e => console.log('UI PAGEERROR', e.message));
  await p.goto(base + '/web/'); await p.waitForTimeout(9000);
  const user = p.locator('#txtManualName'); if (!await user.isVisible()) { const m = p.locator('.btnManual'); if (await m.isVisible()) await m.click(); }
  await user.fill('u'); await p.locator('#txtManualPassword').fill('pw'); await p.locator('.manualLoginForm button[type=submit]').click(); await p.waitForTimeout(6000);
  await p.goto(base + '/web/#/movies?topParentId=' + lib + '&collectionType=movies'); await p.waitForTimeout(7000);
  const cards = async w => console.log('UI', w, JSON.stringify([...new Set(await p.locator('.card .cardText-first').allInnerTexts())]));
  await cards('alle'); await p.locator('button[title=Filter]').click(); await p.waitForTimeout(1000); await p.locator('#filtersStatus-header').click(); await p.waitForTimeout(1000);
  console.log('UI Filter', (await p.locator('.MuiPopover-paper label').allInnerTexts()).join(' | '));
  const box = p.getByLabel('Duplikate'); await box.click(); await p.waitForTimeout(3000); await cards('Duplikate'); await box.click(); await p.waitForTimeout(3000); await cards('wieder aus');
  await b.close();
})().catch(e => { console.log('UI FEHLER', e.message); process.exit(1); });
