// Screenshots und Textprüfung: je Seite PNG plus sichtbarer Text, Platzhalter, Tooltips und Feldwerte.
const { chromium } = require('playwright');
const fs = require('fs');
const BASE = process.env.BASE || 'http://127.0.0.1:18080';
const [pagesFile, outDir] = process.argv.slice(2);
const pages = JSON.parse(fs.readFileSync(pagesFile, 'utf8'));
(async () => {
  const browser = await chromium.launch();
  const context = await browser.newContext({ viewport: { width: 1440, height: 900 }, locale: 'en-GB' });
  const page = await context.newPage();
  fs.mkdirSync(outDir, { recursive: true });
  for (const p of pages) {
    try {
      await page.goto(BASE + p.url, { waitUntil: 'networkidle', timeout: 60000 });
      await page.waitForTimeout(p.wait || 2500);
      if (p.english) {
        // Textsprache der Belegtexte auf Englisch, damit die Vorschau die englische Fassung zeigt
        await page.locator('.mud-select', { hasText: 'Text language' }).first().click();
        await page.locator('.mud-popover-open .mud-list-item', { hasText: 'English' }).first().click();
        await page.waitForTimeout(3000);
        await page.evaluate(() => window.scrollTo(0, 0));
        await page.waitForTimeout(500);
      }
      await page.screenshot({ path: `${outDir}/${p.name}.png` });
      const extra = await page.evaluate(() => [...document.querySelectorAll('input,textarea,[title],[aria-label]')]
        .flatMap(e => [e.placeholder, e.title, e.getAttribute('aria-label'), e.type !== 'password' ? e.value : null])
        .filter(v => v && v.trim()).join('\n'));
      fs.writeFileSync(`${outDir}/${p.name}.txt`, (await page.innerText('body')) + '\n--- attribute ---\n' + extra);
      console.log('OK', p.name);
    } catch (e) { console.log('FAIL', p.name, e.message.split('\n')[0]); }
  }
  await browser.close();
})();
