// Structural analysis for layer detection. Usage: node ua-arch-analyze.js <input.json> <output.json>
const fs = require("fs");
try {
  const [inp, out] = process.argv.slice(2);
  if (!inp || !out) throw new Error("usage: ua-arch-analyze.js <input> <output>");
  const { fileNodes = [], importEdges = [], allEdges = [] } = JSON.parse(fs.readFileSync(inp, "utf8"));
  const ids = new Set(fileNodes.map(n => n.id));
  const byId = Object.fromEntries(fileNodes.map(n => [n.id, n]));
  const paths = fileNodes.map(n => n.filePath.split("/"));

  // A. directory grouping after common directory prefix
  let prefix = [];
  if (paths.length) {
    const dirs = paths.map(p => p.slice(0, -1));
    for (let i = 0; dirs.every(d => d.length > i && d[i] === dirs[0][i]); i++) prefix.push(dirs[0][i]);
  }
  const groupOf = {};
  const directoryGroups = {};
  for (const n of fileNodes) {
    const rest = n.filePath.split("/").slice(prefix.length);
    const g = rest.length > 1 ? rest[0] : "root";
    groupOf[n.id] = g;
    (directoryGroups[g] ||= []).push(n.id);
  }

  // B. node type grouping
  const nodeTypeGroups = {};
  for (const n of fileNodes) (nodeTypeGroups[n.type] ||= []).push(n.id);

  // C. fan-in / fan-out; imports empty here, so code dependency edges (calls, depends_on) also count
  const depEdges = importEdges.length ? importEdges : allEdges.filter(e => e.type === "calls" || e.type === "depends_on");
  const fileFanIn = {}, fileFanOut = {};
  for (const e of depEdges) {
    if (!ids.has(e.source) || !ids.has(e.target) || e.source === e.target) continue;
    fileFanOut[e.source] = (fileFanOut[e.source] || 0) + 1;
    fileFanIn[e.target] = (fileFanIn[e.target] || 0) + 1;
  }

  // D. cross-category edges
  const cc = {};
  for (const e of allEdges) {
    if (!byId[e.source] || !byId[e.target]) continue;
    const k = `${byId[e.source].type}|${byId[e.target].type}|${e.type}`;
    cc[k] = (cc[k] || 0) + (e.count || 1);
  }
  const crossCategoryEdges = Object.entries(cc).map(([k, count]) => {
    const [fromType, toType, edgeType] = k.split("|"); return { fromType, toType, edgeType, count };
  }).sort((a, b) => b.count - a.count);

  // E/F. inter-group frequency and intra-group density
  const ig = {}, dens = {};
  for (const g of Object.keys(directoryGroups)) dens[g] = { internalEdges: 0, totalEdges: 0, density: 0 };
  for (const e of depEdges) {
    const a = groupOf[e.source], b = groupOf[e.target];
    if (!a || !b) continue;
    dens[a].totalEdges++;
    if (a === b) { dens[a].internalEdges++; continue; }
    dens[b].totalEdges++;
    ig[`${a}|${b}`] = (ig[`${a}|${b}`] || 0) + 1;
  }
  for (const d of Object.values(dens)) d.density = d.totalEdges ? +(d.internalEdges / d.totalEdges).toFixed(2) : 0;
  const interGroupImports = Object.entries(ig).map(([k, count]) => { const [from, to] = k.split("|"); return { from, to, count }; });

  // G. directory and file pattern matching
  const dirPatterns = [
    [["routes","api","controllers","endpoints","handlers","serializers","controller","routers","blueprints"],"api"],
    [["services","core","lib","domain","logic","signals","internal","composables","mailers","jobs","channels","src/main/java"],"service"],
    [["models","db","data","persistence","repository","entities","migrations","entity","sql","database","schema"],"data"],
    [["components","views","pages","ui","layouts","screens"],"ui"],
    [["middleware","plugins","interceptors","guards"],"middleware"],
    [["utils","helpers","common","shared","tools","templatetags","pkg"],"utility"],
    [["config","constants","env","settings","management","commands"],"config"],
    [["__tests__","test","tests","spec","specs","src/test/java"],"test"],
    [["types","interfaces","schemas","contracts","dtos","dto","request","response"],"types"],
    [["hooks"],"hooks"], [["store","state","reducers","actions","slices"],"state"],
    [["assets","static","public"],"assets"], [["cmd","bin"],"entry"],
    [["docs","documentation","wiki"],"documentation"],
    [["deploy","deployment","infra","infrastructure","k8s","kubernetes","helm","charts","terraform","tf","docker","scripts"],"infrastructure"],
    [[".github",".gitlab",".circleci"],"ci-cd"],
  ];
  const dirMap = {}; for (const [names, label] of dirPatterns) for (const n of names) dirMap[n] = label;
  const patternMatches = {};
  for (const g of Object.keys(directoryGroups)) if (dirMap[g]) patternMatches[g] = dirMap[g];
  const filePattern = p => {
    const f = p.split("/").pop();
    if (/\.(test|spec)\.|^test_.*\.py$|_test\.go$|Tests?\.(java|php|cs)$|_spec\.rb$/.test(f)) return "test";
    if (/\.d\.ts$|\.(graphql|gql|proto)$/.test(f)) return "types";
    if (/^(index\.[jt]s|__init__\.py|main\.rs|lib\.rs|Application\.java|Program\.cs|config\.ru|App\.xaml(\.cs)?)$/.test(f)) return "entry";
    if (/^(Cargo\.toml|go\.mod|Gemfile|pom\.xml|build\.gradle|composer\.json|wsgi\.py|asgi\.py)$|\.csproj$|\.manifest$|NuGet\.Config$/i.test(f)) return "config";
    if (/^Dockerfile|^docker-compose\.|\.tfvars?$|^Makefile$|\.(cmd|ps1|sh)$/.test(f)) return "infrastructure";
    if (/^\.github\/workflows\/|\.gitlab-ci\.yml$|Jenkinsfile$/.test(p)) return "ci-cd";
    if (/\.sql$/.test(f)) return "data";
    if (/\.(md|rst)$/.test(f)) return "documentation";
    return null;
  };
  const filePatternMatches = {};
  for (const n of fileNodes) { const l = filePattern(n.filePath); if (l) filePatternMatches[n.id] = l; }

  // H. deployment topology
  const fp = fileNodes.map(n => n.filePath);
  const infraFiles = fp.filter(p => /(^|\/)(Dockerfile|docker-compose[^/]*|Makefile|Jenkinsfile|\.gitlab-ci\.yml)$|\.tfvars?$|^\.github\/workflows\/|(^|\/)(k8s|helm|kubernetes)\/|\.(cmd|ps1|sh)$/.test(p));
  const deploymentTopology = {
    hasDockerfile: fp.some(p => /(^|\/)Dockerfile/.test(p)), hasCompose: fp.some(p => /docker-compose/.test(p)),
    hasK8s: fp.some(p => /(^|\/)(k8s|helm|kubernetes)\//.test(p)), hasTerraform: fp.some(p => /\.tf(vars)?$/.test(p)),
    hasCI: fp.some(p => /^\.github\/workflows\/|\.gitlab-ci\.yml$|Jenkinsfile$/.test(p)), infraFiles,
  };

  // I. data pipeline from tags
  const tagged = re => fileNodes.filter(n => (n.tags || []).some(t => re.test(t))).map(n => n.filePath);
  const dataPipeline = {
    schemaFiles: fp.filter(p => /\.(sql|graphql|gql|proto|prisma)$/.test(p)),
    migrationFiles: fp.filter(p => /migrations?\//.test(p)),
    dataModelFiles: tagged(/^(data-model|parser|persistence)$/),
    apiHandlerFiles: tagged(/^(api-client|api-handler|json-rpc)$/),
  };

  // J. documentation coverage: group has a README or is the target of a documents edge
  const documented = new Set();
  for (const e of allEdges) if (e.type === "documents" && groupOf[e.target]) documented.add(groupOf[e.target]);
  for (const n of fileNodes) if (/README\.md$/i.test(n.filePath)) documented.add(groupOf[n.id]);
  const codeGroups = Object.keys(directoryGroups);
  const docCoverage = {
    groupsWithDocs: codeGroups.filter(g => documented.has(g)).length, totalGroups: codeGroups.length,
    coverageRatio: +(codeGroups.filter(g => documented.has(g)).length / (codeGroups.length || 1)).toFixed(2),
    undocumentedGroups: codeGroups.filter(g => !documented.has(g)),
  };

  // K. dependency direction
  const dependencyDirection = [];
  const seen = new Set();
  for (const { from, to } of interGroupImports) {
    const key = [from, to].sort().join("|"); if (seen.has(key)) continue; seen.add(key);
    const ab = ig[`${from}|${to}`] || 0, ba = ig[`${to}|${from}`] || 0;
    dependencyDirection.push(ab >= ba ? { dependent: from, dependsOn: to } : { dependent: to, dependsOn: from });
  }

  const result = {
    scriptCompleted: true, commonPrefix: prefix.join("/"), dependencySignal: importEdges.length ? "imports" : "calls+depends_on",
    directoryGroups, nodeTypeGroups, crossCategoryEdges, interGroupImports, intraGroupDensity: dens,
    patternMatches, filePatternMatches, deploymentTopology, dataPipeline, docCoverage, dependencyDirection,
    fileStats: {
      totalFileNodes: fileNodes.length,
      filesPerGroup: Object.fromEntries(Object.entries(directoryGroups).map(([g, v]) => [g, v.length])),
      nodeTypeCounts: Object.fromEntries(Object.entries(nodeTypeGroups).map(([t, v]) => [t, v.length])),
    },
    fileFanIn, fileFanOut,
  };
  fs.writeFileSync(out, JSON.stringify(result, null, 2));
} catch (err) { console.error(err.stack || err); process.exit(1); }
