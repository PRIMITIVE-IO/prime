// PRIME 2.0 Interactive Tron Visualizer (Full Restoration)
// Features:
// 1. Strict Polar/Radial Direct Wiring: center-to-center inter-cell bridges, 90° radial turns,
//    concentric membrane arcs, private-to-public edge conduits, recursive loops, and intelligent padded lane stacking.
// 2. 3D Coin-Like Function Invocation Stacks (SmartClone cylinders stacked per active call-stack depth).
// 3. Smooth Camera Zoom + Exploded Function AST Call Trees with authentic Unity Prime machine geometry
//    (CompGC diamond + tilting = comparer, AddGC/SubGC/MultGC/ModGC BackTwo capsules, CallGC triangle,
//    plus Prime-grammar BitShift, ModInv, PointDouble/PointAdd, VecDot, and XorNoise machines) + live binary trit towers.

(() => {
  const TRACES = window.PRIME_TRACES || {};
  let currentSceneKey = 'rsa';
  let scene = TRACES[currentSceneKey];
  let stepIdx = 0;
  let subProgress = 0;
  let playing = true;
  let speed = 1.0;
  let lastTime = performance.now();

  // Camera & exploded function state
  let explodedKey = null; // e.g. "UTILITY.modPow" or null
  let autoZoom = false;
  let cam = { x: 0, y: 0, zoom: 1.0, explodeT: 0.0 };

  const radialCanvas = document.getElementById('radialCanvas');
  const mathCanvas = document.getElementById('mathCanvas');
  const rCtx = radialCanvas.getContext('2d');
  const mCtx = mathCanvas.getContext('2d');

  const activeFnName = document.getElementById('activeFnName');
  const codeView = document.getElementById('codeView');
  const packetVal = document.getElementById('packetVal');
  const bitBar = document.getElementById('bitBar');
  const summaryGrid = document.getElementById('summaryGrid');
  const traceLog = document.getElementById('traceLog');
  const depthLabel = document.getElementById('depthLabel');
  const scrubber = document.getElementById('scrubber');
  const stepCount = document.getElementById('stepCount');
  const radialHud = document.getElementById('radialHud');
  const mathTag = document.getElementById('mathTag');
  const mathHud = document.getElementById('mathHud');
  const btnExplode = document.getElementById('btnExplode');

  function resizeCanvases() {
    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    for (const c of [radialCanvas, mathCanvas]) {
      const rect = c.getBoundingClientRect();
      c.width = Math.max(2, Math.floor(rect.width * dpr));
      c.height = Math.max(2, Math.floor(rect.height * dpr));
      c.getContext('2d').setTransform(dpr, 0, 0, dpr, 0, 0);
    }
  }
  window.addEventListener('resize', resizeCanvases);
  resizeCanvases();

  function normAngle(a) {
    while (a > Math.PI) a -= Math.PI * 2;
    while (a < -Math.PI) a += Math.PI * 2;
    return a;
  }

  function arcPoints(cx, cy, r, a0, a1, steps = 18) {
    const diff = normAngle(a1 - a0);
    const n = Math.max(4, Math.ceil((Math.abs(diff) / Math.PI) * steps));
    const pts = [];
    for (let i = 0; i <= n; i++) {
      const a = a0 + (diff * i) / n;
      pts.push([cx + r * Math.cos(a), cy + r * Math.sin(a)]);
    }
    return pts;
  }

  function edgeTuple(raw) {
    return Array.isArray(raw) ? raw : [raw.Item1, raw.Item2, raw.Item3, raw.Item4];
  }

  function computeRadialLayout(sc, W, H) {
    const cx = W * 0.5;
    const cy = H * 0.52;
    const scale = Math.min(W, H) / 760;
    const orbitR = 268 * scale;
    const pubR = 128 * scale;
    const privR = 66 * scale;
    const nucR = 14 * scale;
    const wirePad = 5.2 * scale;

    const angles = [-Math.PI / 2, (5 * Math.PI) / 6, Math.PI / 6];
    const nodePos = {
      'MAIN.main': { x: cx, y: cy, module: 'MAIN', fn: 'main', privacy: 'public', r: 16 * scale, memR: 0, angle: 0, ox: cx, oy: cy }
    };
    const objMap = {};
    const objLayouts = [];

    sc.modules.forEach((mod, idx) => {
      const ang = angles[idx % angles.length];
      const ox = cx + orbitR * Math.cos(ang);
      const oy = cy + orbitR * Math.sin(ang);
      const towardCenter = Math.atan2(cy - oy, cx - ox);

      const pubFns = mod.functions.filter(f => f.privacy === 'public');
      const privFns = mod.functions.filter(f => f.privacy === 'private');

      const placeArc = (fns, radius, spread, privacy) => {
        const out = [];
        const n = fns.length;
        for (let i = 0; i < n; i++) {
          const t = n === 1 ? 0 : (i / (n - 1) - 0.5);
          const a = towardCenter + t * spread;
          const x = ox + radius * Math.cos(a);
          const y = oy + radius * Math.sin(a);
          const entry = {
            ...fns[i],
            x, y, angle: a, r: 14.5 * scale, module: mod.id,
            memR: radius, ox, oy, towardCenter, privacy
          };
          nodePos[`${mod.id}.${fns[i].name}`] = entry;
          out.push(entry);
        }
        return out;
      };

      const pubNodes = placeArc(pubFns, pubR, Math.min(1.48, 0.42 * Math.max(1, pubFns.length - 1)), 'public');
      const privNodes = placeArc(privFns, privR, Math.min(1.62, 0.52 * Math.max(1, privFns.length - 1)), 'private');
      const obj = { mod, ox, oy, towardCenter, pubR, privR, nucR, pubNodes, privNodes, scale };
      objLayouts.push(obj);
      objMap[mod.id] = obj;
    });

    // Intelligent padded radial direct routing for every edge!
    const cellLaneCount = {};
    const bridgeLaneCount = {};
    const nextLane = (key) => {
      const c = cellLaneCount[key] || 0;
      cellLaneCount[key] = c + 1;
      return c;
    };
    const nextBridge = (a, b) => {
      const k = a < b ? `${a}|${b}` : `${b}|${a}`;
      const c = bridgeLaneCount[k] || 0;
      bridgeLaneCount[k] = c + 1;
      return c;
    };

    const routes = [];
    for (const raw of sc.edges) {
      const [m1, f1, m2, f2] = edgeTuple(raw);
      const a = nodePos[`${m1}.${f1}`];
      const b = nodePos[`${m2}.${f2}`];
      if (!a || !b) continue;
      const pts = [];

      if (m1 === 'MAIN') {
        const o2 = objMap[m2];
        const lane = nextLane(`${m2}.pub`);
        const trackR = o2.pubR + 18 * scale + lane * wirePad;
        const rayA = o2.towardCenter;
        pts.push([cx, cy]);
        pts.push([o2.ox + trackR * Math.cos(rayA), o2.oy + trackR * Math.sin(rayA)]);
        pts.push(...arcPoints(o2.ox, o2.oy, trackR, rayA, b.angle));
        pts.push([b.x, b.y]);
      } else if (m1 === m2 && f1 === f2) {
        // Recursive self-loop wrapping cleanly around function rotor
        const o1 = objMap[m1];
        const lane = nextLane(`${m1}.${a.privacy}`);
        const trackR = a.memR + 20 * scale + lane * wirePad;
        const da = 0.16;
        pts.push([a.x + Math.cos(a.angle + da) * a.r, a.y + Math.sin(a.angle + da) * a.r]);
        pts.push(...arcPoints(o1.ox, o1.oy, trackR, a.angle + da, a.angle - da, 14));
        pts.push([a.x + Math.cos(a.angle - da) * a.r, a.y + Math.sin(a.angle - da) * a.r]);
      } else if (m1 === m2) {
        const o1 = objMap[m1];
        if (a.privacy === b.privacy) {
          const lane = nextLane(`${m1}.${a.privacy}`);
          const trackR = a.memR + 16 * scale + lane * wirePad;
          pts.push([a.x, a.y]);
          pts.push([o1.ox + trackR * Math.cos(a.angle), o1.oy + trackR * Math.sin(a.angle)]);
          pts.push(...arcPoints(o1.ox, o1.oy, trackR, a.angle, b.angle));
          pts.push([b.x, b.y]);
        } else {
          // Pub <-> Priv radial edge conduit bypass
          const l1 = nextLane(`${m1}.${a.privacy}`);
          const l2 = nextLane(`${m1}.${b.privacy}`);
          const r1 = a.memR + (a.privacy === 'private' ? 14 : -16) * scale + l1 * wirePad * 0.7;
          const r2 = b.memR + (b.privacy === 'private' ? 14 : -16) * scale + l2 * wirePad * 0.7;
          const side = normAngle(a.angle - o1.towardCenter) >= 0 ? 0.90 : -0.90;
          const edgeA = o1.towardCenter + side;
          pts.push([a.x, a.y]);
          pts.push([o1.ox + r1 * Math.cos(a.angle), o1.oy + r1 * Math.sin(a.angle)]);
          pts.push(...arcPoints(o1.ox, o1.oy, r1, a.angle, edgeA));
          pts.push([o1.ox + r2 * Math.cos(edgeA), o1.oy + r2 * Math.sin(edgeA)]);
          pts.push(...arcPoints(o1.ox, o1.oy, r2, edgeA, b.angle));
          pts.push([b.x, b.y]);
        }
      } else {
        // Inter-Object DIRECT center-to-center bridge with padded parallel bridge lanes!
        const o1 = objMap[m1];
        const o2 = objMap[m2];
        const l1 = nextLane(`${m1}.pub`);
        const l2 = nextLane(`${m2}.pub`);
        const bLane = nextBridge(m1, m2);
        const r1 = o1.pubR + 18 * scale + l1 * wirePad;
        const r2 = o2.pubR + 18 * scale + l2 * wirePad;

        const dx = o2.ox - o1.ox;
        const dy = o2.oy - o1.oy;
        const dist = Math.hypot(dx, dy) || 1;
        const ux = dx / dist, uy = dy / dist;
        const px = -uy, py = ux; // perpendicular for padded parallel wire stack!
        const off = (bLane - 1.0) * wirePad;

        const ang12 = Math.atan2(dy, dx);
        const ang21 = Math.atan2(-dy, -dx);
        const dAng1 = Math.atan2(off, r1);
        const dAng2 = Math.atan2(-off, r2);

        const pExit = [o1.ox + r1 * Math.cos(ang12 + dAng1), o1.oy + r1 * Math.sin(ang12 + dAng1)];
        const pEnter = [o2.ox + r2 * Math.cos(ang21 + dAng2), o2.oy + r2 * Math.sin(ang21 + dAng2)];

        pts.push([a.x, a.y]);
        pts.push([o1.ox + r1 * Math.cos(a.angle), o1.oy + r1 * Math.sin(a.angle)]);
        pts.push(...arcPoints(o1.ox, o1.oy, r1, a.angle, ang12 + dAng1));
        pts.push(pExit);
        pts.push(pEnter);
        pts.push(...arcPoints(o2.ox, o2.oy, r2, ang21 + dAng2, b.angle));
        pts.push([b.x, b.y]);
      }

      routes.push({ fromKey: `${m1}.${f1}`, toKey: `${m2}.${f2}`, pts });
    }

    return { cx, cy, scale, nodePos, objLayouts, objMap, routes, wirePad };
  }

  function samplePolyline(pts, t) {
    if (!pts || pts.length === 0) return [0, 0];
    if (pts.length === 1) return pts[0];
    let total = 0;
    const lens = [];
    for (let i = 0; i < pts.length - 1; i++) {
      const l = Math.hypot(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1]);
      lens.push(l);
      total += l;
    }
    let target = Math.max(0, Math.min(1, t)) * total;
    for (let i = 0; i < lens.length; i++) {
      if (target <= lens[i] || i === lens.length - 1) {
        const f = lens[i] > 1e-6 ? target / lens[i] : 0;
        return [
          pts[i][0] + (pts[i + 1][0] - pts[i][0]) * f,
          pts[i][1] + (pts[i + 1][1] - pts[i][1]) * f
        ];
      }
      target -= lens[i];
    }
    return pts[pts.length - 1];
  }

  // Draw 3D coin-like stacked function rotor (SmartClone!)
  function drawCoinStackRotor(ctx, x, y, r, stackCount, active, label, angle) {
    const coins = Math.max(0, Math.min(7, stackCount || 0));
    const dxStep = 1.4;
    const dyStep = -4.2;

    // Draw base disc + stacked invocation coins from bottom to top
    for (let c = 0; c <= coins; c++) {
      const cx = x + c * dxStep;
      const cy = y + c * dyStep;
      const isTop = c === coins;

      ctx.save();
      ctx.translate(cx, cy);
      if (isTop && (active || coins > 0)) {
        ctx.shadowColor = active ? '#70d8ff' : '#4faeff';
        ctx.shadowBlur = active ? 20 : 10;
      }

      // Coin rim depth skirt
      if (c > 0) {
        ctx.beginPath();
        ctx.ellipse(0, 2.2, r * 1.01, r * 0.88, 0, 0, Math.PI * 2);
        ctx.fillStyle = '#0e2458';
        ctx.fill();
        ctx.lineWidth = 1.1;
        ctx.strokeStyle = '#7bb8ff';
        ctx.stroke();
      }

      ctx.beginPath();
      ctx.ellipse(0, 0, r, r * (coins > 0 ? 0.86 : 1.0), 0, 0, Math.PI * 2);
      ctx.fillStyle = isTop
        ? (active ? 'rgba(175, 215, 255, 0.95)' : (coins > 0 ? 'rgba(135, 185, 245, 0.90)' : 'rgba(65, 82, 130, 0.85)'))
        : 'rgba(115, 165, 235, 0.88)';
      ctx.fill();
      ctx.lineWidth = isTop && active ? 2.1 : 1.25;
      ctx.strokeStyle = isTop && active ? '#ffffff' : '#74a8ee';
      ctx.stroke();

      if (isTop) {
        ctx.shadowBlur = 0;
        for (let k = 0; k < 3; k++) {
          const a0 = angle + k * ((Math.PI * 2) / 3) + 0.18;
          const a1 = a0 + (Math.PI * 2) / 3 - 0.36;
          ctx.beginPath();
          ctx.moveTo(0, 0);
          ctx.ellipse(0, 0, r * 0.78, r * (coins > 0 ? 0.67 : 0.78), 0, a0, a1);
          ctx.closePath();
          ctx.fillStyle = active ? '#0b2560' : '#1b2b58';
          ctx.fill();
        }
      }
      ctx.restore();
    }

    // Stack depth badge when coins > 1
    const topX = x + coins * dxStep;
    const topY = y + coins * dyStep;
    if (coins >= 2) {
      ctx.save();
      ctx.font = 'bold 10px monospace';
      ctx.fillStyle = '#ffd470';
      ctx.textAlign = 'center';
      ctx.fillText(`×${coins}`, topX, topY - r - 6);
      ctx.restore();
    }

    // Function label
    ctx.save();
    ctx.font = `${Math.max(9.5, Math.round(r * 0.72))}px Framd, sans-serif`;
    ctx.fillStyle = active ? '#ffffff' : '#58c0e6';
    const alignRight = Math.cos(angle) < -0.15;
    ctx.textAlign = alignRight ? 'right' : 'left';
    ctx.textBaseline = 'middle';
    ctx.fillText(label, x + Math.cos(angle) * (r + 12), y + Math.sin(angle) * (r + 12));
    ctx.restore();
  }

  // Draw authentic Unity Prime AST machine block (CompGC, AddGC, SubGC, MultGC, ModGC, CallGC, + ECC/Lattice machines)
  function drawAstMachine(ctx, x, y, op, label, detail, active, tSec) {
    ctx.save();
    ctx.translate(x, y);
    const col = active ? '#e6f6ff' : '#7abfff';
    const fill = active ? 'rgba(65, 145, 245, 0.36)' : 'rgba(18, 44, 108, 0.78)';
    if (active) {
      ctx.shadowColor = '#66d0ff';
      ctx.shadowBlur = 16;
    }

    if (op === 'comp') {
      // Unity CompGC: diamond <> + left/right wing pods + twin sockets + tilting = bars
      const d = 18;
      ctx.beginPath();
      ctx.moveTo(0, -d); ctx.lineTo(d, 0); ctx.lineTo(0, d); ctx.lineTo(-d, 0); ctx.closePath();
      ctx.fillStyle = fill; ctx.fill();
      ctx.strokeStyle = col; ctx.lineWidth = 1.6; ctx.stroke();
      // Left/right wing pods ( < > )
      for (const s of [-1, 1]) {
        ctx.beginPath();
        ctx.arc(s * (d + 11), 0, 8, s > 0 ? -Math.PI * 0.55 : Math.PI * 0.45, s > 0 ? Math.PI * 0.55 : Math.PI * 1.55);
        ctx.strokeStyle = col; ctx.lineWidth = 1.4; ctx.stroke();
        // Twin comparer sockets () ()
        ctx.beginPath();
        ctx.arc(s * (d + 11), 0, 3.2, 0, Math.PI * 2);
        ctx.strokeStyle = '#ffd470'; ctx.stroke();
      }
      // Tilting '=' bars inside diamond
      const tilt = active ? Math.sin(tSec * 4) * 0.25 : 0;
      ctx.save();
      ctx.rotate(tilt);
      ctx.beginPath();
      ctx.moveTo(-7, -3); ctx.lineTo(7, -3);
      ctx.moveTo(-7, 3); ctx.lineTo(7, 3);
      ctx.strokeStyle = '#6bffc7'; ctx.lineWidth = 2; ctx.stroke();
      ctx.restore();
    } else if (op === 'call') {
      // Unity CallGC: triangular back + rotating chevron
      ctx.beginPath();
      ctx.moveTo(0, -16); ctx.lineTo(17, 13); ctx.lineTo(-17, 13); ctx.closePath();
      ctx.fillStyle = fill; ctx.fill();
      ctx.strokeStyle = '#6bffc7'; ctx.lineWidth = 1.6; ctx.stroke();
      ctx.beginPath();
      ctx.moveTo(-5, -2); ctx.lineTo(5, 3); ctx.lineTo(-5, 8);
      ctx.strokeStyle = '#ffffff'; ctx.lineWidth = 1.8; ctx.stroke();
    } else if (op === 'ecdouble' || op === 'ecadd') {
      // Prime-grammar Elliptic Slope-Reflector: diamond + horizontal mirror bar
      ctx.beginPath();
      ctx.moveTo(0, -18); ctx.lineTo(22, 0); ctx.lineTo(0, 18); ctx.lineTo(-22, 0); ctx.closePath();
      ctx.fillStyle = fill; ctx.fill();
      ctx.strokeStyle = '#6bffc7'; ctx.lineWidth = 1.7; ctx.stroke();
      ctx.beginPath();
      ctx.setLineDash([3, 3]);
      ctx.moveTo(-18, 0); ctx.lineTo(18, 0);
      ctx.strokeStyle = '#ffd470'; ctx.lineWidth = 1.4; ctx.stroke();
      ctx.setLineDash([]);
      ctx.font = 'bold 12px serif'; ctx.fillStyle = '#ffffff'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
      ctx.fillText('λ', 0, -1);
    } else if (op === 'vecdot') {
      // Prime-grammar Lattice Vector Dot Projector
      ctx.beginPath();
      ctx.roundRect(-22, -14, 44, 28, 6);
      ctx.fillStyle = fill; ctx.fill();
      ctx.strokeStyle = '#ffd470'; ctx.lineWidth = 1.6; ctx.stroke();
      ctx.font = 'bold 11px monospace'; ctx.fillStyle = '#ffd470'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
      ctx.fillText('⟨u,v⟩', 0, 0);
    } else {
      // Unity BackTwo capsule <=) for add, sub, mult, mod, bitshift, modinv, xor, lit
      ctx.beginPath();
      ctx.moveTo(0, -18);
      ctx.lineTo(15, -7);
      ctx.lineTo(15, 7);
      ctx.arc(0, 7, 15, 0, Math.PI);
      ctx.lineTo(-15, -7);
      ctx.closePath();
      ctx.fillStyle = fill; ctx.fill();
      ctx.strokeStyle = col; ctx.lineWidth = 1.6; ctx.stroke();

      // Operation symbol + socket ring
      ctx.shadowBlur = 0;
      ctx.strokeStyle = '#ffffff'; ctx.fillStyle = '#ffffff'; ctx.lineWidth = 2;
      if (op === 'add') {
        ctx.beginPath(); ctx.moveTo(-6, 1); ctx.lineTo(6, 1); ctx.moveTo(0, -5); ctx.lineTo(0, 7); ctx.stroke();
      } else if (op === 'sub') {
        ctx.beginPath(); ctx.moveTo(-7, 1); ctx.lineTo(7, 1); ctx.stroke();
      } else if (op === 'mult') {
        ctx.beginPath(); ctx.arc(0, 1, 3.8, 0, Math.PI * 2); ctx.fill();
        ctx.beginPath(); ctx.arc(0, 12, 4.5, 0, Math.PI * 2); ctx.strokeStyle = '#ffd470'; ctx.lineWidth = 1.4; ctx.stroke();
      } else if (op === 'mod') {
        ctx.beginPath(); ctx.moveTo(-6, 7); ctx.lineTo(6, -5); ctx.stroke();
        ctx.beginPath(); ctx.arc(-5, -3, 2, 0, Math.PI * 2); ctx.arc(5, 5, 2, 0, Math.PI * 2); ctx.fill();
      } else if (op === 'bitshift') {
        ctx.font = 'bold 11px monospace'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
        ctx.fillStyle = '#6bffc7'; ctx.fillText('>>', 0, 2);
      } else if (op === 'modinv') {
        ctx.font = 'bold 10px monospace'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
        ctx.fillStyle = '#ffd470'; ctx.fillText('a⁻¹', 0, 2);
      } else if (op === 'xor') {
        ctx.beginPath(); ctx.arc(0, 1, 6, 0, Math.PI * 2); ctx.stroke();
        ctx.beginPath(); ctx.moveTo(-6, 1); ctx.lineTo(6, 1); ctx.moveTo(0, -5); ctx.lineTo(0, 7); ctx.stroke();
      } else {
        ctx.font = 'bold 10px monospace'; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
        ctx.fillText('1', 0, 2);
      }
    }

    ctx.shadowBlur = 0;
    ctx.font = 'bold 10px monospace';
    ctx.fillStyle = '#e6f5ff';
    ctx.textAlign = 'center';
    ctx.fillText(label, 0, 29);
    if (detail) {
      ctx.font = '9px Framd, sans-serif';
      ctx.fillStyle = '#7cd2ff';
      ctx.fillText(detail, 0, 40);
    }
    ctx.restore();
  }

  // Render an exploded AST call tree fanning cleanly below the zoomed function rotor
  function drawExplodedFunctionTree(ctx, fnNode, explodeT, bitOp, tSec) {
    if (!fnNode || !fnNode.ast || explodeT <= 0.02) return;
    ctx.save();
    ctx.globalAlpha = explodeT;

    // Flatten AST into positioned levels centered below fnNode
    const nodes = [];
    const links = [];
    function layoutTree(ast, depth, xCenter, span) {
      const y = fnNode.y + 44 + depth * 66;
      const item = { ast, x: xCenter, y, depth };
      nodes.push(item);
      const kids = ast.children || [];
      if (kids.length > 0) {
        const subSpan = span / kids.length;
        kids.forEach((ch, idx) => {
          const cx = xCenter - span * 0.5 + subSpan * (idx + 0.5);
          const childItem = layoutTree(ch, depth + 1, cx, Math.max(76, subSpan * 0.94));
          links.push([item, childItem]);
        });
      }
      return item;
    }
    const rootItem = layoutTree(fnNode.ast, 0, fnNode.x, 195);

    // Translucent Tron tree enclosure backing
    const xs = nodes.map(n => n.x);
    const ys = nodes.map(n => n.y);
    const padX = 52, padY = 48;
    const minX = Math.min(...xs) - padX, maxX = Math.max(...xs) + padX;
    const minY = fnNode.y + 18, maxY = Math.max(...ys) + padY;

    ctx.fillStyle = 'rgba(0, 14, 48, 0.88)';
    ctx.strokeStyle = 'rgba(88, 213, 255, 0.65)';
    ctx.lineWidth = 1.4;
    ctx.beginPath();
    ctx.roundRect(minX, minY, maxX - minX, maxY - minY, 6);
    ctx.fill();
    ctx.stroke();

    // Stem from IOGC rotor into AST root
    ctx.beginPath();
    ctx.moveTo(fnNode.x, fnNode.y + fnNode.r);
    ctx.lineTo(rootItem.x, rootItem.y - 18);
    ctx.strokeStyle = '#9be0ff';
    ctx.lineWidth = 2;
    ctx.stroke();

    // Orthogonal/radial AST edges routed cleanly BELOW labels
    for (const [p, c] of links) {
      const midY = p.y + 44;
      ctx.beginPath();
      ctx.moveTo(p.x, p.y + 18);
      ctx.lineTo(p.x, midY);
      ctx.lineTo(c.x, midY);
      ctx.lineTo(c.x, c.y - 18);
      ctx.strokeStyle = 'rgba(110, 200, 255, 0.72)';
      ctx.lineWidth = 1.5;
      ctx.stroke();
    }

    // Draw Prime AST machines
    nodes.forEach((n, idx) => {
      const pulse = bitOp && n.ast.op === bitOp.op;
      drawAstMachine(ctx, n.x, n.y, n.ast.op, n.ast.label, n.ast.detail, pulse || idx === 0, tSec);
    });

    // Live binary DataVec trit towers if bitOp present
    if (bitOp) {
      const bx = maxX + 12;
      const by = minY;
      const bw = 138;
      const bh = Math.max(120, maxY - minY);
      ctx.fillStyle = 'rgba(0, 18, 58, 0.90)';
      ctx.strokeStyle = 'rgba(107, 255, 199, 0.65)';
      ctx.lineWidth = 1.4;
      ctx.beginPath();
      ctx.roundRect(bx, by, bw, bh, 6);
      ctx.fill();
      ctx.stroke();

      ctx.font = 'bold 9.5px monospace';
      ctx.fillStyle = '#6bffc7';
      ctx.textAlign = 'center';
      ctx.fillText(`BIT MATH: ${bitOp.op.toUpperCase()}`, bx + bw * 0.5, by + 16);

      const cols = [
        { lbl: bitOp.lhsLabel, bits: bitOp.lhsBits, col: '#b8dcff' },
        { lbl: bitOp.rhsLabel, bits: bitOp.rhsBits, col: '#ffd470' },
        { lbl: bitOp.resLabel, bits: bitOp.resBits, col: '#6bffc7' }
      ];
      cols.forEach((c, ci) => {
        const cx = bx + 24 + ci * 44;
        const bStr = (c.bits || '0').slice(-7).padStart(7, '0');
        for (let bi = 0; bi < bStr.length; bi++) {
          const bit = bStr[bStr.length - 1 - bi]; // LSB bottom -> MSB top
          const ty = by + bh - 26 - bi * 11;
          ctx.beginPath();
          ctx.ellipse(cx, ty, 10, 3.8, 0, 0, Math.PI * 2);
          ctx.fillStyle = bit === '1' ? c.col : 'rgba(35, 62, 118, 0.65)';
          ctx.fill();
          ctx.strokeStyle = bit === '1' ? '#ffffff' : '#4a6ca8';
          ctx.lineWidth = 0.8;
          ctx.stroke();
        }
        ctx.font = '8.5px monospace';
        ctx.fillStyle = c.col;
        ctx.fillText(c.lbl.slice(0, 6), cx, by + bh - 8);
      });
    }

    ctx.restore();
  }

  let lastLayout = null;

  function drawRadialScene(ctx, W, H, tSec) {
    ctx.clearRect(0, 0, W, H);
    const layout = computeRadialLayout(scene, W, H);
    lastLayout = layout;
    const ev = scene.events[stepIdx] || scene.events[0];
    const activeFrom = `${ev.fromModule}.${ev.fromFn}`;
    const activeTo = `${ev.toModule}.${ev.toFn}`;
    const stacks = ev.stackCounts || {};
    const progressRatio = (stepIdx + subProgress) / Math.max(1, scene.events.length);

    // Smooth camera target toward exploded function (or center overview)
    const targetFnKey = explodedKey || (autoZoom && ev.toModule !== 'MAIN' ? activeTo : null);
    const targetFn = targetFnKey ? layout.nodePos[targetFnKey] : null;
    const tx = targetFn ? targetFn.x + 28 : W * 0.5;
    const ty = targetFn ? targetFn.y + 108 : H * 0.5;
    const tz = targetFn ? 1.42 : 1.0;
    const te = targetFn ? 1.0 : 0.0;

    if (cam.x === 0 && cam.y === 0) { cam.x = W * 0.5; cam.y = H * 0.5; }
    cam.x += (tx - cam.x) * 0.12;
    cam.y += (ty - cam.y) * 0.12;
    cam.zoom += (tz - cam.zoom) * 0.12;
    cam.explodeT += (te - cam.explodeT) * 0.14;

    // Subtle Tron blueprint grid
    ctx.save();
    ctx.strokeStyle = 'rgba(55, 130, 235, 0.08)';
    ctx.lineWidth = 1;
    const gstep = 36;
    for (let x = 0; x < W; x += gstep) { ctx.beginPath(); ctx.moveTo(x, 0); ctx.lineTo(x, H); ctx.stroke(); }
    for (let y = 0; y < H; y += gstep) { ctx.beginPath(); ctx.moveTo(0, y); ctx.lineTo(W, y); ctx.stroke(); }
    ctx.restore();

    // Apply smooth camera transform!
    ctx.save();
    ctx.translate(W * 0.5, H * 0.5);
    ctx.scale(cam.zoom, cam.zoom);
    ctx.translate(-cam.x, -cam.y);

    // Draw ALL padded radial/concentric wires first
    let activeRoute = null;
    for (const rt of layout.routes) {
      const isLive =
        (rt.fromKey === activeFrom && rt.toKey === activeTo) ||
        (rt.fromKey === activeTo && rt.toKey === activeFrom);
      if (isLive) activeRoute = rt;

      ctx.save();
      ctx.beginPath();
      rt.pts.forEach((p, idx) => (idx === 0 ? ctx.moveTo(p[0], p[1]) : ctx.lineTo(p[0], p[1])));
      ctx.strokeStyle = isLive ? '#d2eeff' : 'rgba(65, 145, 230, 0.36)';
      ctx.lineWidth = isLive ? 2.4 : 1.15;
      if (isLive) {
        ctx.shadowColor = '#66d0ff';
        ctx.shadowBlur = 14;
      }
      ctx.stroke();
      ctx.restore();
    }

    // Draw Eukaryotic Object cells
    for (const o of layout.objLayouts) {
      const { mod, ox, oy, towardCenter, pubR, privR, nucR, pubNodes, privNodes, scale } = o;

      ctx.save();
      ctx.beginPath();
      ctx.arc(ox, oy, pubR, towardCenter - 0.92, towardCenter + 0.92);
      ctx.strokeStyle = 'rgba(78, 126, 198, 0.58)';
      ctx.lineWidth = 4.6 * scale;
      ctx.stroke();

      if (privNodes.length > 0) {
        ctx.beginPath();
        ctx.arc(ox, oy, privR, towardCenter - 0.96, towardCenter + 0.96);
        ctx.strokeStyle = 'rgba(54, 96, 168, 0.48)';
        ctx.lineWidth = 3.6 * scale;
        ctx.stroke();
      }

      // Nucleus ring + data nodes
      ctx.beginPath();
      ctx.arc(ox, oy, nucR, 0, Math.PI * 2);
      ctx.strokeStyle = '#6db8ff';
      ctx.lineWidth = 1.6;
      ctx.stroke();

      mod.nucleus.forEach((nv, ni) => {
        const na = towardCenter + (ni - (mod.nucleus.length - 1) / 2) * 0.44;
        const nx = ox + (nucR + 12 * scale) * Math.cos(na);
        const ny = oy + (nucR + 12 * scale) * Math.sin(na);
        ctx.beginPath();
        ctx.arc(nx, ny, 3.2 * scale, 0, Math.PI * 2);
        ctx.fillStyle = '#d4e8ff';
        ctx.fill();
      });

      const lx = ox - Math.cos(towardCenter) * (nucR + 28 * scale);
      const ly = oy - Math.sin(towardCenter) * (nucR + 28 * scale);
      ctx.font = `${Math.round(19 * scale)}px Flynn, sans-serif`;
      ctx.fillStyle = '#52c8ff';
      ctx.shadowColor = '#32b8ff';
      ctx.shadowBlur = 12;
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      ctx.fillText(mod.label, lx, ly);
      ctx.restore();

      // Coin-stacked function rotors!
      for (const fn of [...privNodes, ...pubNodes]) {
        const key = `${mod.id}.${fn.name}`;
        const isActive = key === activeTo || key === activeFrom;
        const coinDepth = stacks[key] || 0;
        const spin = isActive ? tSec * 2.4 : 0;
        drawCoinStackRotor(ctx, fn.x, fn.y, fn.r, coinDepth, isActive, fn.name, fn.angle + spin);
      }
    }

    // Central MAIN execution clock ring
    const clockR = 44 * layout.scale;
    ctx.save();
    ctx.translate(layout.cx, layout.cy);
    ctx.beginPath();
    ctx.arc(0, 0, clockR, 0, Math.PI * 2);
    ctx.strokeStyle = 'rgba(130, 185, 255, 0.35)';
    ctx.lineWidth = 2;
    ctx.stroke();
    ctx.beginPath();
    ctx.arc(0, 0, clockR, -Math.PI / 2, -Math.PI / 2 + progressRatio * Math.PI * 2);
    ctx.strokeStyle = '#d8efff';
    ctx.lineWidth = 3.2;
    ctx.shadowColor = '#70ccff';
    ctx.shadowBlur = 14;
    ctx.stroke();
    ctx.beginPath();
    ctx.moveTo(0, -clockR + 6); ctx.lineTo(0, -clockR - 9);
    ctx.strokeStyle = '#ff3848'; ctx.lineWidth = 3;
    ctx.shadowColor = '#ff3848'; ctx.shadowBlur = 10; ctx.stroke();
    ctx.beginPath();
    ctx.arc(0, 0, 11 * layout.scale, 0, Math.PI * 2);
    ctx.strokeStyle = '#99ccff'; ctx.lineWidth = 1.6; ctx.stroke();
    ctx.font = `${Math.round(10.5 * layout.scale)}px Framd, sans-serif`;
    ctx.fillStyle = '#c8e4ff'; ctx.textAlign = 'center';
    ctx.fillText(scene.entryLabel, 0, clockR + 16 * layout.scale);
    ctx.restore();

    // Glowing DataVec bit packet riding the EXACT padded radial route!
    if (activeRoute) {
      const forward = activeRoute.fromKey === activeFrom;
      const tPos = forward ? subProgress : 1 - subProgress;
      const [qx, qy] = samplePolyline(activeRoute.pts, tPos);
      ctx.save();
      const bits = (ev.bits || '1').replace(/[^01]/g, '').slice(-8);
      for (let i = 0; i < bits.length; i++) {
        const bx = qx + (i - (bits.length - 1) / 2) * 5.2;
        const by = qy - Math.sin(i * 0.6 + tSec * 4) * 2;
        ctx.beginPath();
        ctx.arc(bx, by, bits[i] === '1' ? 3.8 : 2.3, 0, Math.PI * 2);
        ctx.fillStyle = bits[i] === '1'
          ? (ev.kind === 'Exit' ? '#70ffcb' : '#e6f5ff')
          : 'rgba(85, 130, 210, 0.55)';
        ctx.shadowColor = ev.kind === 'Exit' ? '#6bffc7' : '#66ccff';
        ctx.shadowBlur = bits[i] === '1' ? 12 : 0;
        ctx.fill();
      }
      ctx.font = '10.5px monospace';
      ctx.fillStyle = '#ffffff';
      ctx.textAlign = 'center';
      ctx.fillText(ev.value, qx, qy - 12);
      ctx.restore();
    }

    // Exploded function AST call tree + live binary trit towers!
    if (targetFn && cam.explodeT > 0.05) {
      drawExplodedFunctionTree(ctx, targetFn, cam.explodeT, ev.bitOp, tSec);
    }

    ctx.restore();
  }

  // Click any function rotor on radialCanvas to zoom in & open its AST call tree!
  radialCanvas.addEventListener('click', (e) => {
    if (!lastLayout) return;
    const rect = radialCanvas.getBoundingClientRect();
    const sx = e.clientX - rect.left;
    const sy = e.clientY - rect.top;
    // Invert camera transform
    const wx = (sx - rect.width * 0.5) / cam.zoom + cam.x;
    const wy = (sy - rect.height * 0.5) / cam.zoom + cam.y;

    let hitKey = null;
    for (const [k, n] of Object.entries(lastLayout.nodePos)) {
      if (k === 'MAIN.main') continue;
      if (Math.hypot(wx - n.x, wy - n.y) <= n.r * 1.6) {
        hitKey = k;
        break;
      }
    }
    explodedKey = hitKey && hitKey !== explodedKey ? hitKey : null;
    autoZoom = false;
    btnExplode.textContent = explodedKey ? 'Close Fn Tree' : 'Zoom & Open Fn';
  });

  btnExplode.addEventListener('click', () => {
    if (explodedKey || autoZoom) {
      explodedKey = null;
      autoZoom = false;
      btnExplode.textContent = 'Zoom & Open Fn';
    } else {
      const ev = scene.events[stepIdx] || scene.events[0];
      explodedKey = ev.toModule !== 'MAIN' ? `${ev.toModule}.${ev.toFn}` : null;
      autoZoom = true;
      btnExplode.textContent = 'Close Fn Tree';
    }
  });

  // --- Right Panel: Synchronized Cryptographic Geometry ---
  function drawOpenChannelBar(ctx, W, y, aliceTxt, channelTxt, bobTxt, eveTxt, secure) {
    const pad = 28, bw = W - pad * 2;
    ctx.save();
    ctx.strokeStyle = secure ? 'rgba(88, 213, 255, 0.55)' : 'rgba(255, 110, 125, 0.7)';
    ctx.fillStyle = 'rgba(0, 14, 48, 0.72)';
    ctx.lineWidth = 1.4;
    ctx.beginPath(); ctx.roundRect(pad, y, bw, 84, 6); ctx.fill(); ctx.stroke();

    ctx.font = 'bold 12px Flynn, sans-serif'; ctx.fillStyle = '#6bffc7'; ctx.textAlign = 'left';
    ctx.fillText('ALICE', pad + 14, y + 22);
    ctx.font = '11px monospace'; ctx.fillStyle = '#dceeff';
    ctx.fillText(aliceTxt, pad + 14, y + 40);

    ctx.font = 'bold 12px Flynn, sans-serif'; ctx.fillStyle = '#58d5ff'; ctx.textAlign = 'right';
    ctx.fillText('BOB', pad + bw - 14, y + 22);
    ctx.font = '11px monospace'; ctx.fillStyle = '#dceeff';
    ctx.fillText(bobTxt, pad + bw - 14, y + 40);

    const x1 = pad + 158, x2 = pad + bw - 158, wy = y + 34;
    ctx.beginPath(); ctx.moveTo(x1, wy); ctx.lineTo(x2, wy);
    ctx.strokeStyle = secure ? '#58d5ff' : '#ff6878'; ctx.lineWidth = 2; ctx.stroke();

    ctx.textAlign = 'center'; ctx.fillStyle = '#ffd470'; ctx.font = '11px monospace';
    ctx.fillText(channelTxt, W * 0.5, wy - 10);
    ctx.fillStyle = secure ? '#ff99a4' : '#ff4c60';
    ctx.fillText(`EVE (OPEN WIRE): ${eveTxt}`, W * 0.5, y + 68);
    ctx.restore();
  }

  function drawMathScene(ctx, W, H, tSec) {
    ctx.clearRect(0, 0, W, H);
    const ev = scene.events[stepIdx] || scene.events[0];
    const sum = scene.summary;

    if (currentSceneKey === 'rsa') {
      mathTag.textContent = 'CRYPTOGRAPHIC GEOMETRY // MILLER-RABIN, RSA & FACTORING';
      mathHud.innerHTML = `N = ${sum.p} &times; ${sum.q} = ${sum.n}<br/>e = ${sum.e} | d = ${sum.d}`;
      const cx = W * 0.5, cy = H * 0.43, R = Math.min(W, H) * 0.28;
      const isAttack = ev.geoKind === 'factor_rho' || stepIdx >= scene.events.length - 8;
      ctx.save(); ctx.translate(cx, cy);
      ctx.beginPath(); ctx.arc(0, 0, R, 0, Math.PI * 2);
      ctx.strokeStyle = isAttack ? 'rgba(255, 110, 125, 0.65)' : 'rgba(88, 213, 255, 0.55)';
      ctx.lineWidth = 2; ctx.stroke();
      const N = 37;
      for (let i = 0; i < N; i++) {
        const a = (i / N) * Math.PI * 2 - Math.PI / 2;
        ctx.beginPath(); ctx.arc(Math.cos(a) * R, Math.sin(a) * R, 2.2, 0, Math.PI * 2);
        ctx.fillStyle = 'rgba(130, 195, 255, 0.55)'; ctx.fill();
      }
      let cur = 2; ctx.beginPath();
      for (let k = 0; k < 14; k++) {
        const nxt = (cur * cur + 1) % N;
        const a1 = (cur / N) * Math.PI * 2 - Math.PI / 2;
        const a2 = (nxt / N) * Math.PI * 2 - Math.PI / 2;
        ctx.moveTo(Math.cos(a1) * R, Math.sin(a1) * R);
        ctx.lineTo(Math.cos(a2) * R, Math.sin(a2) * R);
        cur = nxt;
      }
      ctx.strokeStyle = isAttack ? 'rgba(255, 110, 125, 0.72)' : 'rgba(100, 215, 255, 0.48)';
      ctx.lineWidth = 1.5; ctx.stroke();
      ctx.fillStyle = 'rgba(0, 14, 48, 0.78)'; ctx.fillRect(-145, -30, 290, 62);
      ctx.font = 'bold 20px Flynn, sans-serif'; ctx.fillStyle = isAttack ? '#ff7e88' : '#70d8ff'; ctx.textAlign = 'center';
      ctx.fillText(isAttack ? `${sum.n} = ${sum.p} × ${sum.q}` : `N = ${sum.n}`, 0, -6);
      ctx.font = '12px monospace'; ctx.fillStyle = '#dceeff';
      ctx.fillText(isAttack ? 'FACTORED → PRIVATE KEY d CRACKED' : `m=${sum.msg} → c=${sum.cipher} (mod ${sum.n})`, 0, 18);
      ctx.restore();
      drawOpenChannelBar(ctx, W, H - 104, `m=${sum.msg} → c=${sum.cipher}`, `PUBLIC (N=${sum.n}, e=${sum.e}) | c=${sum.cipher}`, `c^d mod N = ${sum.recovered}`, isAttack ? `Factored N → d=${sum.d} → m=${sum.msg}!` : `Only sees N=${sum.n}, e=${sum.e}, c=${sum.cipher}`, !isAttack);
    } else if (currentSceneKey === 'ecc') {
      mathTag.textContent = 'ELLIPTIC CURVE // y² ≡ x³ + 2x + 3 (mod 97) & ECDH';
      mathHud.innerHTML = `G = (${sum.G[0]},${sum.G[1]}) | #E = ${sum.groupSize}<br/>S = (${sum.sharedSecret[0]},${sum.sharedSecret[1]})`;
      const padX = 48, topY = 54, plotW = W - padX * 2, plotH = H - 178, p = sum.p;
      ctx.save(); ctx.strokeStyle = 'rgba(70, 145, 235, 0.22)'; ctx.strokeRect(padX, topY, plotW, plotH);
      for (const sgn of [1, -1]) {
        ctx.beginPath(); let st = false;
        for (let i = 0; i <= 240; i++) {
          const xr = -1.769 + (i / 240) * 4.45, rhs = xr * xr * xr - 2 * xr + 2;
          if (rhs >= 0) {
            const sx = padX + ((xr + 2.1) / 5.0) * plotW;
            const sy = topY + plotH * 0.5 - (sgn * Math.sqrt(rhs) / 4.2) * (plotH * 0.44);
            if (!st) { ctx.moveTo(sx, sy); st = true; } else ctx.lineTo(sx, sy);
          }
        }
        ctx.strokeStyle = 'rgba(88, 213, 255, 0.22)'; ctx.lineWidth = 2; ctx.stroke();
      }
      const toScreen = ([x, y]) => [padX + (x / p) * plotW, topY + plotH - (y / p) * plotH];
      for (const pt of sum.curvePoints) {
        const [sx, sy] = toScreen(pt);
        ctx.beginPath(); ctx.arc(sx, sy, 2.3, 0, Math.PI * 2); ctx.fillStyle = 'rgba(110, 185, 255, 0.42)'; ctx.fill();
      }
      const path = [sum.G, ...sum.alicePath];
      ctx.beginPath();
      path.forEach((pt, idx) => { const [sx, sy] = toScreen(pt); idx === 0 ? ctx.moveTo(sx, sy) : ctx.lineTo(sx, sy); });
      ctx.strokeStyle = '#6bffc7'; ctx.lineWidth = 2; ctx.shadowColor = '#6bffc7'; ctx.shadowBlur = 10; ctx.stroke(); ctx.shadowBlur = 0;
      for (const mk of [
        { pt: sum.G, lbl: `G(${sum.G[0]},${sum.G[1]})`, col: '#ffffff' },
        { pt: sum.alicePub, lbl: 'A=19G', col: '#6bffc7' },
        { pt: sum.bobPub, lbl: 'B=27G', col: '#58d5ff' },
        { pt: sum.sharedSecret, lbl: 'S=aB=bA', col: '#ffd470' }
      ]) {
        const [sx, sy] = toScreen(mk.pt);
        ctx.beginPath(); ctx.arc(sx, sy, 6, 0, Math.PI * 2);
        ctx.fillStyle = mk.col; ctx.shadowColor = mk.col; ctx.shadowBlur = 14; ctx.fill(); ctx.shadowBlur = 0;
        ctx.font = 'bold 11px monospace'; ctx.fillStyle = mk.col; ctx.fillText(mk.lbl, sx + 9, sy - 8);
      }
      ctx.restore();
      drawOpenChannelBar(ctx, W, H - 104, `a=${sum.alicePriv} → A=(${sum.alicePub[0]},${sum.alicePub[1]})`, `OPEN WIRE: A & B + cipher=${sum.cipher}`, `b=${sum.bobPriv} → B=(${sum.bobPub[0]},${sum.bobPub[1]})`, `Sees A, B, G — cannot invert k·G=A via integer factoring`, true);
    } else {
      mathTag.textContent = 'SECURITY LANDSCAPE // FACTORING vs. CURVES vs. LATTICE VECTORS';
      mathHud.innerHTML = `det(B) = ${sum.det} | LWE c = ${sum.lweCipher}`;
      const cx = W * 0.36, cy = H * 0.62, unit = Math.min(W, H) * 0.0135;
      const [r1, r2] = sum.reducedBasis, [b1, b2] = sum.initialBasis;
      ctx.save();
      for (let i = -8; i <= 8; i++) {
        for (let j = -8; j <= 8; j++) {
          const sx = cx + (i * r1[0] + j * r2[0]) * unit;
          const sy = cy - (i * r1[1] + j * r2[1]) * unit;
          if (sx > 24 && sx < W - 24 && sy > 44 && sy < H - 115) {
            ctx.beginPath(); ctx.arc(sx, sy, 2.5, 0, Math.PI * 2); ctx.fillStyle = 'rgba(120, 195, 255, 0.48)'; ctx.fill();
          }
        }
      }
      const drawVec = (vec, color, label, dashed) => {
        const ex = cx + vec[0] * unit, ey = cy - vec[1] * unit;
        ctx.save(); ctx.beginPath(); if (dashed) ctx.setLineDash([6, 4]);
        ctx.moveTo(cx, cy); ctx.lineTo(ex, ey);
        ctx.strokeStyle = color; ctx.lineWidth = 2.6; ctx.shadowColor = color; ctx.shadowBlur = 12; ctx.stroke();
        ctx.beginPath(); ctx.arc(ex, ey, 4.5, 0, Math.PI * 2); ctx.fillStyle = color; ctx.fill();
        ctx.font = 'bold 11px monospace'; ctx.fillStyle = color; ctx.fillText(label, ex + 8, ey - 6);
        ctx.restore();
      };
      drawVec(b1, '#ff8090', `b1(${b1[0]},${b1[1]})`, true);
      drawVec(b2, '#ffd470', `b2(${b2[0]},${b2[1]})`, true);
      drawVec(r1, '#6bffc7', `r1(${r1[0]},${r1[1]})`, false);
      drawVec(r2, '#58d5ff', `r2(${r2[0]},${r2[1]})`, false);
      ctx.restore();
      drawOpenChannelBar(ctx, W, H - 104, `RSA: N=${sum.rsaN}→${sum.rsaP}×${sum.rsaQ}`, `ECC: ECDLP intact | LATTICE: LWE c=${sum.lweCipher}`, `Decoded bit = ${sum.lweDecodedBit}`, `Factoring breaks RSA; Lattices resist classical & quantum`, true);
    }
  }

  function updateInspector() {
    const ev = scene.events[stepIdx] || scene.events[0];
    const fnKey = `${ev.toModule}.${ev.toFn}`;
    const coins = (ev.stackCounts && ev.stackCounts[fnKey]) || 0;
    activeFnName.textContent = `${ev.kind.toUpperCase()} // ${fnKey}${coins > 1 ? ` (×${coins} COINS)` : ''}`;
    depthLabel.textContent = `DEPTH ${ev.depth}`;
    packetVal.textContent = ev.bitOp ? `${ev.bitOp.note}` : ev.value;
    stepCount.textContent = `${stepIdx + 1}/${scene.events.length}`;
    scrubber.max = Math.max(0, scene.events.length - 1);
    scrubber.value = stepIdx;
    radialHud.innerHTML = `Theme: TRON<br/>Lang: F# (${scene.scene.toUpperCase()})<br/>Click any rotor to open AST`;

    let snippet = '// F# Entry Point\nPrimeCrypto.Program.main ()';
    for (const m of scene.modules) {
      for (const f of m.functions) {
        if ((m.id === ev.toModule && f.name === ev.toFn) || (m.id === ev.fromModule && f.name === ev.fromFn)) {
          snippet = f.code;
          if (m.id === ev.toModule && f.name === ev.toFn) break;
        }
      }
    }
    codeView.textContent = snippet;

    const bits = (ev.bits || '0').replace(/[^01]/g, '').slice(-16);
    bitBar.innerHTML = bits.split('').map(b => `<span class="trit ${b === '1' ? 'one' : 'zero'}">${b}</span>`).join('');

    const entries = Object.entries(scene.summary)
      .filter(([, v]) => typeof v !== 'object' || (Array.isArray(v) && v.length <= 2))
      .slice(0, 6);
    summaryGrid.innerHTML = entries.map(([k, v]) =>
      `<div class="kv-item"><span class="k">${k}:</span> <span class="v">${Array.isArray(v) ? `(${v.join(',')})` : v}</span></div>`
    ).join('');

    const start = Math.max(0, stepIdx - 4);
    const end = Math.min(scene.events.length, start + 10);
    traceLog.innerHTML = scene.events.slice(start, end).map((item, i) => {
      const idx = start + i;
      const cls = idx === stepIdx ? 'trace-row current' : 'trace-row';
      const arrow = item.kind === 'Enter' ? '→' : '←';
      return `<div class="${cls}">#${item.step} ${arrow} ${item.toModule}.${item.toFn} [${item.label}]</div>`;
    }).join('');
  }

  function loadScene(key) {
    currentSceneKey = key;
    scene = TRACES[key];
    stepIdx = 0;
    subProgress = 0;
    explodedKey = null;
    autoZoom = false;
    btnExplode.textContent = 'Zoom & Open Fn';
    document.querySelectorAll('.tab-btn').forEach(b => b.classList.toggle('active', b.dataset.scene === key));
    updateInspector();
  }

  document.querySelectorAll('.tab-btn').forEach(btn => btn.addEventListener('click', () => loadScene(btn.dataset.scene)));
  document.getElementById('btnPlay').addEventListener('click', (e) => { playing = !playing; e.target.textContent = playing ? 'Pause' : 'Play'; });
  document.getElementById('btnNext').addEventListener('click', () => { playing = false; document.getElementById('btnPlay').textContent = 'Play'; stepIdx = (stepIdx + 1) % scene.events.length; subProgress = 0.5; updateInspector(); });
  document.getElementById('btnPrev').addEventListener('click', () => { playing = false; document.getElementById('btnPlay').textContent = 'Play'; stepIdx = (stepIdx - 1 + scene.events.length) % scene.events.length; subProgress = 0.5; updateInspector(); });
  scrubber.addEventListener('input', (e) => { playing = false; document.getElementById('btnPlay').textContent = 'Play'; stepIdx = Number(e.target.value); subProgress = 0.5; updateInspector(); });

  function frame(now) {
    const dt = Math.min(0.05, (now - lastTime) / 1000);
    lastTime = now;
    if (playing && scene && scene.events.length > 0) {
      subProgress += dt * speed;
      if (subProgress >= 1) {
        subProgress -= 1;
        stepIdx = (stepIdx + 1) % scene.events.length;
        updateInspector();
      }
    }
    if (scene) {
      const rRect = radialCanvas.getBoundingClientRect();
      const mRect = mathCanvas.getBoundingClientRect();
      drawRadialScene(rCtx, rRect.width, rRect.height, now / 1000);
      drawMathScene(mCtx, mRect.width, mRect.height, now / 1000);
    }
    requestAnimationFrame(frame);
  }

  const params = new URLSearchParams(window.location.search);
  const urlScene = params.get('scene');
  loadScene(TRACES[urlScene] ? urlScene : 'rsa');
  if (params.get('step')) stepIdx = Math.min(scene.events.length - 1, Math.max(0, Number(params.get('step'))));
  if (params.get('open')) { explodedKey = params.get('open'); cam.explodeT = 1.0; cam.zoom = 1.85; playing = false; updateInspector(); }
  requestAnimationFrame(frame);
})();
