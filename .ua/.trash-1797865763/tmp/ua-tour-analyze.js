// Graph topology analysis for tour design.
const fs = require('fs');
const path = require('path');
try {
  const [inPath, outPath] = process.argv.slice(2);
  if (!inPath || !outPath) throw new Error('usage: node ua-tour-analyze.js <input> <output>');
  const { nodes = [], edges = [], layers = [] } = JSON.parse(fs.readFileSync(inPath, 'utf8'));
  const byId = new Map(nodes.map(n => [n.id, n]));
  const fanIn = new Map(), fanOut = new Map(), inSet = new Map(), outSet = new Map();
  for (const n of nodes) { inSet.set(n.id, new Set()); outSet.set(n.id, new Set()); }
  for (const e of edges) {
    if (!byId.has(e.source) || !byId.has(e.target) || e.source === e.target) continue;
    outSet.get(e.source).add(e.target); inSet.get(e.target).add(e.source);
  }
  for (const n of nodes) { fanIn.set(n.id, inSet.get(n.id).size); fanOut.set(n.id, outSet.get(n.id).size); }
  const rank = (m, key) => nodes.map(n => ({ id: n.id, [key]: m.get(n.id), name: n.name }))
    .sort((a, b) => b[key] - a[key]).slice(0, 20);

  // Entry points
  const ENTRY = new Set(['index.ts','index.js','main.ts','main.js','app.ts','app.js','server.ts','server.js','mod.rs','main.go','main.py','main.rs','manage.py','app.py','wsgi.py','asgi.py','run.py','__main__.py','Application.java','Main.java','Program.cs','config.ru','index.php','App.swift','Application.kt','main.cpp','main.c']);
  const pct = (arr, p) => { const s = [...arr].sort((a, b) => a - b); return s[Math.min(s.length - 1, Math.floor(p * s.length))]; };
  const code = nodes.filter(n => n.type === 'file');
  const outTop10 = pct(code.map(n => fanOut.get(n.id)), 0.9);
  const inBot25 = pct(code.map(n => fanIn.get(n.id)), 0.25);
  const scored = nodes.map(n => {
    const fp = (n.filePath || '').replace(/\\/g, '/'); const depth = fp.split('/').length - 1; let s = 0;
    if (n.type === 'document') { if (fp === 'README.md') s += 5; else if (depth === 0 && fp.endsWith('.md')) s += 2; }
    else if (n.type === 'file') {
      if (ENTRY.has(n.name)) s += 3;
      if (depth <= 1) s += 1;
      if (fanOut.get(n.id) >= outTop10 && fanOut.get(n.id) > 0) s += 1;
      if (fanIn.get(n.id) <= inBot25) s += 1;
    }
    return { id: n.id, score: s, name: n.name, type: n.type, summary: n.summary };
  }).filter(x => x.score > 0).sort((a, b) => b.score - a.score);
  const entryPointCandidates = scored.slice(0, 5);

  // BFS from top code entry (imports/calls; depends_on added since C# has no import edges)
  const startNode = (process.argv[4]) || (scored.find(x => x.type === 'file') || {}).id;
  const FOLLOW = new Set(['imports', 'calls', 'depends_on']);
  const adj = new Map();
  for (const e of edges) if (FOLLOW.has(e.type) && byId.has(e.target)) {
    if (!adj.has(e.source)) adj.set(e.source, []); adj.get(e.source).push(e.target);
  }
  const order = [], depthMap = {}, byDepth = {};
  if (startNode) {
    const q = [startNode]; depthMap[startNode] = 0;
    while (q.length) { const c = q.shift(); order.push(c); (byDepth[depthMap[c]] ||= []).push(c);
      for (const t of adj.get(c) || []) if (!(t in depthMap)) { depthMap[t] = depthMap[c] + 1; q.push(t); } }
  }

  // Non-code inventory
  const cat = { documentation: ['document'], infrastructure: ['service','pipeline','resource'], data: ['table','schema','endpoint'], config: ['config'] };
  const nonCodeFiles = {};
  for (const [k, types] of Object.entries(cat))
    nonCodeFiles[k] = nodes.filter(n => types.includes(n.type)).map(n => ({ id: n.id, name: n.name, type: n.type, summary: n.summary }));

  // Clusters: bidirectional pairs, expand with nodes linked to 2+ members
  const und = (a, b) => outSet.get(a).has(b) || outSet.get(b).has(a);
  const seen = new Set(), clusters = [];
  for (const a of nodes) for (const b of outSet.get(a.id)) {
    if (!outSet.get(b).has(a.id)) continue; const key = [a.id, b].sort().join('|'); if (seen.has(key)) continue; seen.add(key);
    const members = [a.id, b];
    for (const c of nodes) { if (members.length >= 5) break; if (members.includes(c.id)) continue;
      if (members.filter(m => und(m, c.id)).length >= 2) members.push(c.id); }
    let ec = 0; for (const e of edges) if (members.includes(e.source) && members.includes(e.target)) ec++;
    clusters.push({ nodes: members, edgeCount: ec });
  }
  const uniq = []; const sig = new Set();
  for (const c of clusters.sort((x, y) => y.edgeCount - x.edgeCount)) { const s = [...c.nodes].sort().join('|'); if (!sig.has(s)) { sig.add(s); uniq.push(c); } }

  const nodeSummaryIndex = {};
  for (const n of nodes) nodeSummaryIndex[n.id] = { name: n.name, type: n.type, summary: n.summary };
  fs.writeFileSync(outPath, JSON.stringify({
    scriptCompleted: true, entryPointCandidates,
    fanInRanking: rank(fanIn, 'fanIn'), fanOutRanking: rank(fanOut, 'fanOut'),
    bfsTraversal: { startNode, order, depthMap, byDepth }, nonCodeFiles, clusters: uniq.slice(0, 10),
    layers: { count: layers.length, list: layers.map(({ id, name, description }) => ({ id, name, description })) },
    nodeSummaryIndex, totalNodes: nodes.length, totalEdges: edges.length,
  }, null, 2));
} catch (err) { console.error(err.stack || String(err)); process.exit(1); }
