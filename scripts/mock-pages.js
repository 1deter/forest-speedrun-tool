// Renders the mocks named in tests/rounds/mocks/pages.json at 1920x1080 (the size they are drawn for):
// <page>.png and <page>.tsv, each text with its place in the form Core/TextProbe writes the game's.
//
//   node scripts/mock-pages.js <folder with Montserrat's latin .woff2 files> [page ...]
//
// The font: `npm pack @fontsource/montserrat` in an empty folder, unpacked: package/files. Needs Playwright.
const fs = require('fs'), path = require('path');
const { chromium } = require('playwright');

const root = path.join(__dirname, '..'), out = path.join(root, 'tests', 'rounds', 'mocks');
const [fonts, ...only] = process.argv.slice(2);
if (!fonts) { console.error('name the folder with the font files'); process.exit(2); }
const pages = JSON.parse(fs.readFileSync(path.join(out, 'pages.json'), 'utf8'));
const faces = [400, 500, 600, 700].map(w => {
  const data = fs.readFileSync(path.join(fonts, `montserrat-latin-${w}-normal.woff2`)).toString('base64');
  return `@font-face{font-family:Montserrat;font-weight:${w};src:url(data:font/woff2;base64,${data})}`;
}).join('');

// Runs in the page: every text of the stage that shows, one row each.
function texts() {
  const stage = document.querySelector('.stage').getBoundingClientRect(), rows = [];
  const walk = document.createTreeWalker(document.querySelector('.stage'), NodeFilter.SHOW_TEXT);
  for (let n = walk.nextNode(); n; n = walk.nextNode()) {
    const text = n.nodeValue.replace(/\s+/g, ' ').trim();
    if (!text) continue;
    const s = getComputedStyle(n.parentElement), range = document.createRange();
    range.selectNodeContents(n);
    const r = range.getBoundingClientRect();
    if (!r.width || s.visibility === 'hidden' || s.opacity === '0') continue;
    let clip = { l: stage.left, t: stage.top, r: stage.right, b: stage.bottom };
    for (let e = n.parentElement; e && e !== document.body; e = e.parentElement) {
      const o = getComputedStyle(e);
      if (o.overflowX === 'visible' && o.overflowY === 'visible') continue;
      const b = e.getBoundingClientRect();
      clip = { l: Math.max(clip.l, b.left), t: Math.max(clip.t, b.top), r: Math.min(clip.r, b.right), b: Math.min(clip.b, b.bottom) };
    }
    if (r.bottom <= clip.t || r.top >= clip.b || r.left >= clip.r || r.right <= clip.l) continue;
    const c = s.color.match(/[\d.]+/g).map(Number), at = [r.left - stage.left, r.top - stage.top, r.width, r.height];
    const shown = s.textTransform === 'uppercase' ? text.toUpperCase() : text;
    rows.push(['text', ...at, ...at, clip.l - stage.left, clip.t - stage.top, clip.r - clip.l, clip.b - clip.t].map(v => typeof v === 'number' ? Math.round(v * 10) / 10 : v)
      .concat([parseFloat(s.fontSize), '--l', c[0], c[1], c[2], c.length > 3 ? c[3] : 1, shown]).join('\t'));
  }
  return rows;
}

(async () => {
  const browser = await chromium.launch(), page = await browser.newPage({ viewport: { width: 1920, height: 1400 } });
  for (const [name, p] of Object.entries(pages)) {
    if (!p.mock || only.length && !only.includes(name)) continue;
    const [file, state] = p.mock.split('#');
    await page.goto('about:blank');
    await page.goto('file://' + path.join(root, 'docs', 'mocks', file) + '#' + (state || ''));
    await page.addStyleTag({ content: faces + '.bar,.note{display:none!important}.wrap{height:1080px!important}.stage{transform:none!important}' });
    await page.evaluate(() => document.fonts.ready);
    if (state) await page.evaluate(s => { const b = document.querySelector(`.bar button[data-s="${s}"]`); if (b) b.click(); }, state);
    if (p.line !== undefined) { await page.addStyleTag({ content: '.stage{background:#2a302c!important}' }); await page.locator('#inp').fill(p.line); await page.waitForTimeout(200); }   // the typed line's own mock
    if (p.tab) await page.evaluate(tab => {   // the game's Options: drawn for 1422 x 800, its pages behind tabs
      const f = document.getElementById('frame');
      document.body.appendChild(f);
      for (const e of [...document.body.children]) if (e !== f && e.tagName !== 'SCRIPT') e.style.display = 'none';
      window.eval(`page = ${JSON.stringify(tab)}; open = foc = -1; render();`);
      f.classList.add('stage');
      f.style.cssText += ';position:absolute;left:0;top:0;margin:0;border:0;border-radius:0;box-shadow:none;zoom:' + 1920 / 1422;
    }, p.tab);
    const on = await page.evaluate(() => (document.querySelector('.bar button.on') || { getAttribute() { return null; } }).getAttribute('data-s'));
    if (state && on !== state) throw new Error(`${name}: ${file} has no state ${state} (it shows ${on})`);
    const rows = await page.evaluate(texts);
    fs.writeFileSync(path.join(out, name + '.tsv'), 'screen\t1920\t1080\tclip\n' + rows.join('\n') + '\n');
    await page.locator('.stage').screenshot({ path: path.join(out, name + '.png') });
    console.log(name, rows.length, 'texts');
  }
  await browser.close();
})().catch(e => { console.error(String(e)); process.exit(1); });
