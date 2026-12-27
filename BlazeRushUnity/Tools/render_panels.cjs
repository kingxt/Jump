// Run from Node with sharp available. Only Parts contains text-free artwork.
const fs = require('node:fs');
const path = require('node:path');
const sharp = require('sharp');
const parts = path.join(__dirname, '../Docs/Hud/PanelConcept/Parts');
const dest = path.join(__dirname, '../Assets/_Game/Resources/Panels');

async function render() {
  fs.mkdirSync(dest, { recursive: true });
  for (const file of fs.readdirSync(parts).filter(f => f.endsWith('.svg'))) {
    const svg = fs.readFileSync(path.join(parts, file));
    if (/<text\b|aria-label=|font-family=/i.test(svg.toString()))
      throw new Error('Panel textures must not contain localized text: ' + file);
    const texture = sharp(svg);
    // Two samples per logical unit for large metal frames, three for small icons.
    if (/^(Frame-|Logo)/.test(file)) texture.resize({ width: 720 });
    await texture.png().toFile(path.join(dest, file.replace(/\.svg$/, '.png')));
  }
}
render().catch(error => { console.error(error); process.exitCode = 1; });
