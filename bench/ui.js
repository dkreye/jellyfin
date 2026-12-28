const { chromium } = require('playwright'); const fs = require('fs');
(async () => {
  const { base, id } = JSON.parse(fs.readFileSync('/b/ui.json')); const b = await chromium.launch(); const p = await b.newPage({ viewport: { width: 1280, height: 900 }, locale: 'de-DE' });
  p.on('pageerror', e => console.log('PAGEERROR', e.message));
  await p.goto(base + '/web/'); await p.waitForTimeout(8000);
  const user = p.locator('#txtManualName'); if (!await user.isVisible()) { const m = p.locator('.btnManual'); if (await m.isVisible()) await m.click(); }
  await p.screenshot({ path: '/b/ui0.jpg', type: 'jpeg', quality: 45 });
  await user.fill('u'); await p.locator('#txtManualPassword').fill('pw'); await p.locator('.manualLoginForm button[type=submit]').click(); await p.waitForTimeout(6000);
  await p.goto(base + '/web/#/details?id=' + id); await p.waitForTimeout(6000); await p.screenshot({ path: '/b/ui1.jpg', type: 'jpeg', quality: 45 });
  await p.locator('.page:not(.hide) .btnMoreCommands').first().click(); await p.waitForTimeout(1500); await p.screenshot({ path: '/b/ui2.jpg', type: 'jpeg', quality: 45 });
  console.log('MENU', (await p.locator('.actionSheetMenuItem').allInnerTexts()).map(x => x.trim()).join(' | '));
  await p.locator('[data-id=unmatch]').click(); await p.waitForTimeout(2000); await p.screenshot({ path: '/b/ui3.jpg', type: 'jpeg', quality: 45 });
  await p.locator('.btnSubmit').last().click(); await p.waitForTimeout(1500); await p.screenshot({ path: '/b/ui4.jpg', type: 'jpeg', quality: 45 }); await p.waitForTimeout(6000); await p.screenshot({ path: '/b/ui5.jpg', type: 'jpeg', quality: 45 });
  await p.locator('.page:not(.hide) .btnMoreCommands').first().click(); await p.waitForTimeout(1500); console.log('MENU danach', (await p.locator('.actionSheetMenuItem').allInnerTexts()).map(x => x.trim()).join(' | '));
  await b.close();
})().catch(e => { console.log('UIFEHLER', e.message); process.exit(1); });
