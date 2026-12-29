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
  const e = p.getByLabel('Mit Edition'); await e.click(); await p.waitForTimeout(3000); console.log('UI Karten mit Edition', await p.locator('.card').count()); await e.click();
  await p.getByRole('searchbox', { name: 'Edition', exact: true }).pressSequentially('lang', { delay: 80 }); await p.waitForTimeout(3500); console.log('UI Karten Edition lang', await p.locator('.card').count(), await p.getByRole('searchbox', { name: 'Edition', exact: true }).inputValue()); await p.screenshot({ path: '/b/ui.jpg', type: 'jpeg', quality: 40 }); await p.getByRole('searchbox', { name: 'Edition', exact: true }).fill(''); await p.waitForTimeout(3500); await cards('ohne Text');
  const o = p.getByRole('searchbox', { name: 'Beschreibung', exact: true }); await o.fill('insel mord'); await p.waitForTimeout(3500); await cards('Beschreibung'); await o.fill(''); await p.waitForTimeout(2500);
  await p.locator('#filtersTags-header').click(); await p.waitForTimeout(1000); await p.getByRole('searchbox', { name: 'Markierungen', exact: true }).fill('noir'); await p.waitForTimeout(3500); await cards('Markierung'); await p.getByRole('searchbox', { name: 'Markierungen', exact: true }).fill(''); await p.waitForTimeout(2500);
  await p.locator('#filtersStudios-header').click(); await p.waitForTimeout(1000); await p.getByRole('searchbox', { name: 'Studios', exact: true }).fill('warner'); await p.waitForTimeout(3500); await cards('Studio'); await p.getByRole('searchbox', { name: 'Studios', exact: true }).fill(''); await p.waitForTimeout(2500);
  const sec = async (id, w) => { await p.locator('#' + id + '-header').click(); await p.waitForTimeout(1500); console.log('UI', w, (await p.locator('#' + id + '-header').innerText()), '|', (await p.locator('[aria-labelledby=' + id + '-header] label').allInnerTexts()).join(' | ')); };
  console.log('UI Abschnitte', (await p.locator('.MuiPopover-paper .MuiAccordionSummary-root').allInnerTexts()).join(' | '));
  await sec('filtersVideoTypes', 'Abschnitt'); await sec('filtersResolutions', 'Abschnitt');
  const t = p.getByLabel('1080', { exact: true }); await t.click(); await p.waitForTimeout(3000); await cards('1080');
  await p.getByLabel('576', { exact: true }).click(); await p.waitForTimeout(3000); await cards('576+1080');
  await p.getByLabel('576', { exact: true }).click(); await p.getByLabel('1080', { exact: true }).click(); await sec('filtersDynamicRanges', 'Abschnitt'); await p.getByLabel('HLG', { exact: true }).click(); await p.waitForTimeout(3000); await cards('HLG'); await p.screenshot({ path: '/b/ui.jpg', type: 'jpeg', quality: 40 });
  await p.evaluate(() => { for (const k of Object.keys(localStorage)) { try { const v = JSON.parse(localStorage[k]); if (v && v.ViewMode) { v.Filters = { VideoBasicFilter: ['IsHD'] }; localStorage[k] = JSON.stringify(v); } } catch { } } });
  await p.reload(); await p.waitForTimeout(9000); await cards('alte Einstellung HD'); console.log('UI Punkt sichtbar', await p.locator('button[title=Filter] .MuiBadge-dot:not(.MuiBadge-invisible)').count());
  await b.close();
})().catch(e => { console.log('UI FEHLER', e.message); process.exit(1); });
