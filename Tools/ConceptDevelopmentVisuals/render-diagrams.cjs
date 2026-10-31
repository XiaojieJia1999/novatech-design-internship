#!/usr/bin/env node
// Offline diagram authoring only. Runtime content stays in JSON and replaceable PNGs.
const fs = require('node:fs');
const path = require('node:path');
const sharp = require('sharp');
const root = path.resolve(__dirname, '../..');
const sourceRoot = path.join(root, 'DesignReferences/ConceptDevelopmentVisuals');
const resources = path.join(root, 'Assets/Resources');
const inputs = process.argv.slice(2);
const manifests = inputs.length ? inputs.map(p => path.resolve(p)) : [
  path.join(sourceRoot, 'data-flow-diagrams.json'),
  path.join(sourceRoot, 'concept-flow-diagrams.json')
];
const W = 1536;
const colors = {
  input: ['#eef2f6', '#63758b', 'INPUT'],
  process: ['#def3ef', '#197e76', 'PROCESS'],
  store: ['#e6effa', '#486f9f', 'STORE'],
  output: ['#e4f0f5', '#347890', 'OUTPUT'],
  transport: ['#eeebf8', '#756497', 'TRANSFER']
};
const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&apos;'}[c]));
const symbols = new Map();
function symbolSvg(name) {
  if (!/^[a-z][a-z0-9_-]*$/.test(name || '')) throw Error(`A concrete symbol is required: ${name}`);
  if (!symbols.has(name)) {
    const file = path.join(sourceRoot, 'symbols', name + '.svg');
    const source = fs.readFileSync(file, 'utf8');
    const match = source.match(/<svg\b[^>]*>([\s\S]*)<\/svg>/);
    if (!match || !/viewBox="0 0 240 132"/.test(source)) throw Error(`Symbol must use a 240x132 viewBox: ${name}`);
    if (/<script\b|<foreignObject\b|(?:href|url)\s*=\s*["']https?:/i.test(source)) throw Error(`Symbol must be self-contained: ${name}`);
    // Keep the authored concrete pictogram; polish its existing material fills.
    // These gradients are SVG assets only, never scene or runtime layout code.
    symbols.set(name, match[1]
      .replace(/fill="(?:#fff|#ffffff|white)"/gi, 'fill="url(#ceramic)"')
      .replace(/fill="#c9e9e5"/gi, 'fill="url(#teal)"')
      .replace(/fill="#dce8f3"/gi, 'fill="url(#blue)"')
      .replace(/fill="#264b60"/gi, 'fill="url(#navy)"')
      .replace(/#264b60/gi, '#294356')
      .replace(/#2c9d94/gi, '#198e87'));
  }
  return symbols.get(name);
}

// Read advances from the same system font used by the SVG. This keeps wrapping
// independent of character count: "WW" and "ii" do not occupy the same width.
function fontMetrics(file) {
  const b = fs.readFileSync(file), tables = new Map();
  for (let i = 0; i < b.readUInt16BE(4); i++) {
    const p = 12 + i * 16;
    tables.set(b.toString('ascii', p, p + 4), b.readUInt32BE(p + 8));
  }
  const units = b.readUInt16BE(tables.get('head') + 18);
  const metricsCount = b.readUInt16BE(tables.get('hhea') + 34);
  const cmap = tables.get('cmap');
  let map;
  for (let i = 0; i < b.readUInt16BE(cmap + 2); i++) {
    const p = cmap + 4 + i * 8, offset = cmap + b.readUInt32BE(p + 4);
    if (b.readUInt16BE(offset) === 4) map = offset;
  }
  if (!map) throw Error(`A Unicode BMP cmap is required: ${file}`);
  const count = b.readUInt16BE(map + 6) / 2;
  const ends = map + 14, starts = ends + count * 2 + 2;
  const deltas = starts + count * 2, ranges = deltas + count * 2;
  function glyph(code) {
    for (let i = 0; i < count; i++) {
      if (code > b.readUInt16BE(ends + 2 * i)) continue;
      const start = b.readUInt16BE(starts + 2 * i);
      if (code < start) return 0;
      const delta = b.readInt16BE(deltas + 2 * i), range = b.readUInt16BE(ranges + 2 * i);
      if (!range) return (code + delta) & 65535;
      const g = b.readUInt16BE(ranges + 2 * i + range + (code - start) * 2);
      return g ? (g + delta) & 65535 : 0;
    }
    return 0;
  }
  return (text, size) => [...text].reduce((sum, c) => {
    const g = Math.min(glyph(c.codePointAt(0)), metricsCount - 1);
    return sum + b.readUInt16BE(tables.get('hmtx') + 4 * g) * size / units;
  }, 0);
}
const fonts = process.platform === 'win32'
  ? ['C:/Windows/Fonts/arial.ttf', 'C:/Windows/Fonts/arialbd.ttf', 'Arial']
  : ['/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf', '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 'DejaVu Sans'];
const regularWidth = fontMetrics(fonts[0]), boldWidth = fontMetrics(fonts[1]);
const width = (text, size, weight = 400) => (weight >= 600 ? boldWidth : regularWidth)(text, size) + 2;
function wrap(text, maxWidth, size, weight = 400) {
  const lines = []; let line = '';
  const words = String(text ?? '').replace(/([/])/g, '$1 ').split(/\s+/).filter(Boolean);
  for (const word of words) {
    if (width(word, size, weight) > maxWidth) {
      if (line) { lines.push(line); line = ''; }
      let part = '';
      for (const char of word) {
        if (part && width(part + char + '-', size, weight) > maxWidth) {
          lines.push(part + '-'); part = '';
        }
        part += char;
      }
      line = part;
    } else if (line && width(line + ' ' + word, size, weight) > maxWidth) {
      lines.push(line); line = word;
    } else line += (line ? ' ' : '') + word;
  }
  if (line) lines.push(line);
  return lines;
}
function textLines(lines, x, y, size, lineHeight, color, weight=400, anchor='start') {
  return `<text x="${x}" y="${y}" font-size="${size}" font-weight="${weight}" fill="${color}" text-anchor="${anchor}">${lines.map((s,i)=>`<tspan x="${x}" dy="${i ? lineHeight : 0}">${esc(s)}</tspan>`).join('')}</text>`;
}
function intersects(a, b, padding = 0) {
  return a.x < b.x + b.w + padding && a.x + a.w > b.x - padding
    && a.y < b.y + b.h + padding && a.y + a.h > b.y - padding;
}
function edgePoints(a, b, nodes) {
  if (a.row === b.row) {
    const between = [...nodes.values()].some(n => n.row === a.row
      && n.column > Math.min(a.column, b.column) && n.column < Math.max(a.column, b.column));
    if (!between) {
      const right = a.column < b.column;
      return [[a.x + (right ? a.w : 0), a.y + a.h / 2],
        [b.x + (right ? -7 : b.w + 7), b.y + b.h / 2]];
    }
    const y = a.y - 37;
    return [[a.x + a.w / 2, a.y], [a.x + a.w / 2, y],
      [b.x + b.w / 2, y], [b.x + b.w / 2, b.y - 7]];
  }
  const down = b.row > a.row;
  // Separate ports for left, same-column and right connections. A node can
  // receive sensor feedback while emitting a command without shared segments.
  const sx = a.x + a.w * (b.column > a.column ? .75 : b.column < a.column ? .25 : .5);
  const tx = b.x + b.w * (a.column < b.column ? .25 : a.column > b.column ? .75 : .5);
  const sy = a.y + (down ? a.h : 0), ty = b.y + (down ? -7 : b.h + 7);
  if (sx === tx) return [[sx, sy], [tx, ty]];
  const middleY = down ? (a.y + a.h + b.y) / 2 : (b.y + b.h + a.y) / 2;
  return [[sx, sy], [sx, middleY], [tx, middleY], [tx, ty]];
}
function makeSvg(d) {
  if (!d.nodes?.length || d.nodes.length > 12) throw Error(`Invalid node count: ${d.title}`);
  const sourceRows = [...new Set(d.nodes.map(n => n.row))].sort((a,b) => a-b);
  const sourceColumns = [...new Set(d.nodes.map(n => n.column))].sort((a,b) => a-b);
  const linear = sourceRows.length === 1 && d.nodes.length === 4
    && (d.edges || []).length === 3
    && d.edges.every((e,i) => e.from === d.nodes[i].id && e.to === d.nodes[i+1].id);
  const sparse = sourceRows.length === 1 && d.nodes.length === 3;
  const threeColumns = sourceColumns.length <= 3 && !linear && !sparse;
  const boxW = linear ? 420 : sparse || threeColumns ? 400 : 300;
  const boxH = linear ? 248 : sparse ? 272 : threeColumns ? 258 : 232;
  const iconW = linear ? 384 : sparse ? 400 : threeColumns ? 360 : 300;
  const labelSize = linear || sparse ? 28 : threeColumns ? 27 : 25;
  const labelY = linear ? 241 : sparse ? 251 : threeColumns ? 226 : 199;
  const rowStart = sparse ? 164 : linear ? 88 : threeColumns ? 86 : 92;
  const rowPitch = linear ? 322 : threeColumns ? 332 : 320;
  const pitch = linear ? 800 : sparse || threeColumns ? 516 : 396;
  const inset = linear ? 158 : sparse || threeColumns ? 52 : 24;
  const rowCount = linear ? 2 : sourceRows.length;
  const bottomPadding = sparse ? 174 : linear ? 62 : threeColumns ? 84 : 96;
  const height = rowStart + (rowCount - 1) * rowPitch + boxH + bottomPadding;
  const occupied = new Set();
  const nodes = new Map(d.nodes.map((n,i) => {
    if (!colors[n.kind] || !Number.isInteger(n.column) || n.column < 0 || n.column > 3 || !Number.isInteger(n.row) || n.row < 0 || n.row > 2) throw Error(`Invalid node ${n.id}`);
    const cell = `${n.column},${n.row}`;
    if (occupied.has(cell)) throw Error(`Overlapping cell ${cell}: ${d.title}`);
    occupied.add(cell);
    const row = linear ? Math.floor(i / 2) : sourceRows.indexOf(n.row);
    const column = linear ? i % 2 : sparse || threeColumns ? sourceColumns.indexOf(n.column) : n.column;
    return [n.id, {...n, row, column, w:boxW, h:boxH,
      x:inset+column*pitch, y:rowStart+row*rowPitch, step:linear ? i+1 : null}];
  }));
  if (nodes.size !== d.nodes.length) throw Error(`Duplicate node IDs: ${d.title}`);
  for (const n of nodes.values()) if (n.x < 0 || n.x+n.w > W || n.y < 78 || n.y+n.h > height-48)
    throw Error(`Node extends beyond the illustration body: ${d.title}: ${n.id}`);
  let s = `<svg xmlns="http://www.w3.org/2000/svg" width="${W}" height="${height}" viewBox="0 0 ${W} ${height}"><title>${esc(d.title)}</title><desc>${esc(d.caption)}</desc><defs>
    <linearGradient id="paper" x1="0" y1="0" x2="1" y2="1"><stop stop-color="#fbfdff"/><stop offset="1" stop-color="#eaf2f7"/></linearGradient>
    <linearGradient id="ceramic" x1="0" y1="0" x2=".6" y2="1"><stop stop-color="#ffffff"/><stop offset="1" stop-color="#e9f1f6"/></linearGradient>
    <linearGradient id="teal" x1="0" y1="0" x2=".4" y2="1"><stop stop-color="#e4f7f2"/><stop offset="1" stop-color="#98cfc6"/></linearGradient>
    <linearGradient id="blue" x1="0" y1="0" x2=".3" y2="1"><stop stop-color="#edf4fc"/><stop offset="1" stop-color="#b9d0e3"/></linearGradient>
    <linearGradient id="navy" x1="0" y1="0" x2="1" y2="1"><stop stop-color="#385c75"/><stop offset="1" stop-color="#1f3548"/></linearGradient>
    <marker id="arrow" viewBox="0 0 12 12" refX="11" refY="6" markerWidth="12" markerHeight="12" markerUnits="userSpaceOnUse" orient="auto-start-reverse"><path d="M0,0 L12,6 L0,12 Z" fill="#5d7c8e"/></marker></defs><rect width="${W}" height="${height}" fill="url(#paper)"/><g font-family="${fonts[2]}, sans-serif">`;
  s += `<rect x="32" y="27" width="5" height="29" rx="2.5" fill="#198e87"/>`;
  const title = wrap(d.title, 1416, 31, 700);
  if (title.length > 1) throw Error(`Title exceeds header: ${d.title}`);
  s += textLines(title,53,51,31,38,'#193447',700);
  s += `<path d="M32 70H1504" stroke="#cfdee8" stroke-width="1.5"/>`;
  const geometry = [], labels = [];
  for (const e of d.edges || []) {
    const a=nodes.get(e.from), b=nodes.get(e.to);
    if (!a || !b || a===b) throw Error(`Invalid edge: ${e.from} -> ${e.to}`);
    const points = e.via || edgePoints(a, b, nodes);
    if (points.some(p => p[0] < 10 || p[0] > W-10 || p[1] < 76 || p[1] > height-54))
      throw Error(`Edge extends beyond the illustration body: ${d.title}: ${e.from} -> ${e.to}`);
    geometry.push({e, points});
    s += `<path d="${points.map((p,i)=>`${i?'L':'M'}${p[0]} ${p[1]}`).join(' ')}" fill="none" stroke="#5d7c8e" stroke-width="3" stroke-linejoin="round" marker-end="url(#arrow)"/>`;
    if (e.label) {
      const p=points[Math.floor((points.length-1)/2)], q=points[Math.ceil((points.length-1)/2)];
      const horizontal = p[1] === q[1];
      const directAcross = horizontal && points.length === 2;
      const gapWidth = Math.abs(p[0]-q[0]) + (directAcross ? 7 : 0);
      const maxWidth = horizontal ? Math.min(230, gapWidth-14) : 225;
      // Prefer complete words for narrow concept links; adapt only the connector
      // caption, keeping the main node labels at their larger reading size.
      let edgeFont = 17;
      const words = String(e.label).replace(/([/])/g, '$1 ').split(/\s+/).filter(Boolean);
      while (edgeFont > 15 && words.some(word => width(word,edgeFont,600) > maxWidth)) edgeFont -= .5;
      const lines = wrap(e.label,maxWidth,edgeFont,600);
      if (lines.length > (a.row === b.row ? 3 : horizontal ? 1 : 2))
        throw Error(`Edge label does not fit: ${d.title}: ${e.label}`);
      const labelW = Math.max(...lines.map(l=>width(l,edgeFont,600))) + 10;
      const labelH = lines.length*21+4;
      const x = horizontal ? (p[0]+q[0])/2 + (directAcross ? Math.sign(q[0]-p[0])*3.5 : 0)
        : p[0]-labelW-13 >= 55 ? p[0]-labelW/2-13 : p[0]+labelW/2+13;
      const y = horizontal ? p[1]-15-(lines.length-1)*21 : (p[1]+q[1])/2+6-(lines.length-1)*10.5;
      const bounds = {x:x-labelW/2,y:y-19,w:labelW,h:labelH};
      if (bounds.x < 10 || bounds.x+bounds.w > W-10 || bounds.y < 76 || bounds.y+bounds.h > height-54)
        throw Error(`Edge label extends beyond the illustration body: ${d.title}: ${e.label}`);
      labels.push({e,bounds});
      s += `<rect x="${bounds.x}" y="${bounds.y}" width="${labelW}" height="${labelH}" rx="4" fill="#f3f8fb"/>`;
      s += textLines(lines,x,y,edgeFont,21,'#486579',600,'middle');
    }
  }
  for (const {e,bounds} of labels) {
    for (const n of nodes.values()) if (intersects(bounds,{x:n.x,y:n.y,w:boxW,h:boxH},2))
      throw Error(`Edge label intersects ${n.id}: ${d.title}: ${e.label}`);
    for (const other of labels) if (other.e !== e && intersects(bounds,other.bounds,3))
      throw Error(`Edge labels overlap: ${d.title}: ${e.label} / ${other.e.label}`);
  }
  for (const {e,points} of geometry) for (let i=1;i<points.length;i++) {
    const p=points[i-1],q=points[i];
    if (p[0]!==q[0] && p[1]!==q[1]) throw Error(`Only orthogonal edges supported: ${d.title}`);
    const bounds={x:Math.min(p[0],q[0])-2,y:Math.min(p[1],q[1])-2,w:Math.abs(p[0]-q[0])+4,h:Math.abs(p[1]-q[1])+4};
    for(const n of nodes.values()) if(n.id!==e.from && n.id!==e.to && intersects(bounds,{x:n.x,y:n.y,w:boxW,h:boxH},3))
      throw Error(`Edge crosses unrelated node ${n.id}: ${d.title}: ${e.from} -> ${e.to}`);
    for(const other of geometry) if(other.e!==e) for(let j=1;j<other.points.length;j++){
      const r=other.points[j-1],t=other.points[j];
      const horizontal=p[1]===q[1]&&r[1]===t[1]&&p[1]===r[1];
      const vertical=p[0]===q[0]&&r[0]===t[0]&&p[0]===r[0];
      if((horizontal&&Math.min(Math.max(p[0],q[0]),Math.max(r[0],t[0]))-Math.max(Math.min(p[0],q[0]),Math.min(r[0],t[0]))>2)
        ||(vertical&&Math.min(Math.max(p[1],q[1]),Math.max(r[1],t[1]))-Math.max(Math.min(p[1],q[1]),Math.min(r[1],t[1]))>2))
        throw Error(`Edges share a segment: ${d.title}: ${e.from}->${e.to} / ${other.e.from}->${other.e.to}`);
    }
  }
  for (const n of nodes.values()) {
    const labels=wrap(n.label,boxW-32,labelSize,700);
    if(labels.length>2) throw Error(`Symbol label is too long in ${d.title}: ${n.label}`);
    if(n.y+labelY+(labels.length-1)*28+7 > height-52)
      throw Error(`Symbol label reaches the footer in ${d.title}: ${n.label}`);
    // Large, explicitly configured equipment/operation illustrations replace
    // rectangular text cards. The full explanation remains in the game's details.
    s += `<g data-node="${esc(n.id)}" data-symbol="${esc(n.symbol)}"><title>${esc(n.label + ': ' + n.detail)}</title>`;
    const iconScale=iconW/240;
    s += `<g transform="translate(${n.x+(boxW-iconW)/2} ${n.y}) scale(${iconScale})">${symbolSvg(n.symbol)}</g>`;
    if (n.step) {
      s += `<circle cx="${n.x-26}" cy="${n.y+labelY-10}" r="16" fill="#d8eae9"/>`;
      s += textLines([String(n.step)],n.x-26,n.y+labelY-4,17,20,'#24796f',700,'middle');
    }
    s += textLines(labels,n.x+boxW/2,n.y+labelY,labelSize,28,'#193447',700,'middle');
    s += '</g>';
  }
  s += `<path d="M32 ${height-48}H1504" stroke="#cfdee8" stroke-width="1.5"/>`;
  const note = wrap(d.note || 'Arrows show the direction of information or material flow.',1472,19);
  if(note.length>1) throw Error(`Note exceeds footer: ${d.title}`);
  s += textLines(note,32,height-20,19,24,'#526d80');
  return s+'</g></svg>';
}
async function main() {
  let count=0; const paths=new Set();
  for (const manifest of manifests) {
    const data=JSON.parse(fs.readFileSync(manifest,'utf8').replace(/^\uFEFF/,''));
    for (const d of data.diagrams) {
      if (!/^ProductDesign\/ConceptDevelopmentVisuals\/[A-Za-z0-9_\/-]+$/.test(d.resourcePath) || paths.has(d.resourcePath)) throw Error(`Unsafe/duplicate resourcePath: ${d.resourcePath}`);
      paths.add(d.resourcePath);
      const suffix=d.resourcePath.replace('ProductDesign/ConceptDevelopmentVisuals/','');
      const svgPath=path.join(sourceRoot,'svg',suffix+'.svg');
      const pngPath=path.join(resources,d.resourcePath+'.png');
      const svg=makeSvg(d);
      fs.mkdirSync(path.dirname(svgPath),{recursive:true});
      fs.mkdirSync(path.dirname(pngPath),{recursive:true});
      fs.writeFileSync(svgPath,svg,'utf8');
      await sharp(Buffer.from(svg)).png().toFile(pngPath);
      count++;
    }
  }
  console.log(`Rendered ${count} pictorial SVG diagrams and Unity PNGs (${W}px wide; height fits occupied rows).`);
}
main().catch(e=>{console.error(e.message);process.exitCode=1;});
