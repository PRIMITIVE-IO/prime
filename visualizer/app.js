// PRIME 2.0 Interactive Tron Visualizer
// Faithfully reproduces the Unity Prime Eukaryotic radial membrane architecture
// synchronized with live cryptographic geometry (Miller-Rabin, RSA, ECC/ECDH, Lattice Vectors).

(() => {
  const TRACES = window.PRIME_TRACES || {};
  let currentSceneKey = 'rsa';
  let scene = TRACES[currentSceneKey];
  let stepIdx = 0;
  let subProgress = 0;
  let playing = true;
  let speed = 1.15; // steps per second
  let lastTime = performance.now();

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

  // Compute Eukaryotic radial layout matching Unity ProgramGC + ObjectGC + Membrane
  function computeRadialLayout(sc, W, H) {
    const cx = W * 0.5;
    const cy = H * 0.52;
    const scale = Math.min(W, H) / 720;
    const orbitR = 258 * scale;
    const pubR = 132 * scale;
    const privR = 64 * scale;
    const nucR = 14 * scale;

    // 3 objects arranged around central MAIN at -90deg (top), 150deg (bottom-left), 30deg (bottom-right)
    const angles = [-Math.PI / 2, (5 * Math.PI) / 6, Math.PI / 6];
    const nodePos = {
      'MAIN.main': { x: cx, y: cy, module: 'MAIN', fn: 'main', privacy: 'public', r: 18 * scale }
    };
    const objLayouts = [];

    sc.modules.forEach((mod, idx) => {
      const ang = angles[idx % angles.length];
      const ox = cx + orbitR * Math.cos(ang);
      const oy = cy + orbitR * Math.sin(ang);
      const towardCenter = Math.atan2(cy - oy, cx - ox);

      const pubFns = mod.functions.filter(f => f.privacy === 'public');
      const privFns = mod.functions.filter(f => f.privacy === 'private');

      const placeArc = (fns, radius, spread) => {
        const out = [];
        const n = fns.length;
        for (let i = 0; i < n; i++) {
          const t = n === 1 ? 0 : (i / (n - 1) - 0.5);
          const a = towardCenter + t * spread;
          const x = ox + radius * Math.cos(a);
          const y = oy + radius * Math.sin(a);
          const entry = { ...fns[i], x, y, angle: a, r: 15 * scale, module: mod.id };
          nodePos[`${mod.id}.${fns[i].name}`] = entry;
          out.push(entry);
        }
        return out;
      };

      const pubNodes = placeArc(pubFns, pubR, Math.min(1.55, 0.42 * Math.max(1, pubFns.length - 1)));
      const privNodes = placeArc(privFns, privR, Math.min(1.75, 0.52 * Math.max(1, privFns.length - 1)));

      objLayouts.push({
        mod, ox, oy, towardCenter, pubR, privR, nucR, pubNodes, privNodes, scale
      });
    });

    return { cx, cy, scale, nodePos, objLayouts };
  }

  // Draw the iconic Unity Prime 3-blade IOGC function rotor
  function drawFunctionRotor(ctx, x, y, r, active, glow, label, angle) {
    ctx.save();
    ctx.translate(x, y);

    if (active) {
      ctx.shadowColor = '#70c8ff';
      ctx.shadowBlur = 22 * glow;
    }

    // Outer circular disc
    ctx.beginPath();
    ctx.arc(0, 0, r, 0, Math.PI * 2);
    ctx.fillStyle = active ? 'rgba(165, 205, 255, 0.92)' : 'rgba(65, 80, 128, 0.85)';
    ctx.fill();
    ctx.lineWidth = active ? 2.2 : 1.2;
    ctx.strokeStyle = active ? '#e6f4ff' : '#5072b4';
    ctx.stroke();

    // 3 dark radial wedge blades (matching IOGC flippers in PRIME-with-overhead_1.png)
    ctx.shadowBlur = 0;
    for (let k = 0; k < 3; k++) {
      const a0 = angle + k * ((Math.PI * 2) / 3) + 0.18;
      const a1 = a0 + (Math.PI * 2) / 3 - 0.36;
      ctx.beginPath();
      ctx.moveTo(0, 0);
      ctx.arc(0, 0, r * 0.78, a0, a1);
      ctx.closePath();
      ctx.fillStyle = active ? '#0b2560' : '#1b2b58';
      ctx.fill();
    }

    // Small input/return waypoint dots
    ctx.beginPath();
    ctx.arc(Math.cos(angle) * (r + 5), Math.sin(angle) * (r + 5), 2.5, 0, Math.PI * 2);
    ctx.fillStyle = active ? '#ffffff' : '#5882ba';
    ctx.fill();

    // Function label radiating outward
    ctx.font = `${Math.max(10, Math.round(r * 0.78))}px Framd, sans-serif`;
    ctx.fillStyle = active ? '#ffffff' : '#56b9df';
    ctx.textAlign = Math.cos(angle) >= 0 ? 'left' : 'right';
    ctx.textBaseline = 'middle';
    const lx = Math.cos(angle) * (r + 12);
    const ly = Math.sin(angle) * (r + 12);
    ctx.fillText(label, lx, ly);

    ctx.restore();
  }

  function drawRadialScene(ctx, W, H, tSec) {
    ctx.clearRect(0, 0, W, H);
    // Subtle Tron blueprint grid
    ctx.save();
    ctx.strokeStyle = 'rgba(55, 130, 235, 0.08)';
    ctx.lineWidth = 1;
    const step = 36;
    for (let x = 0; x < W; x += step) {
      ctx.beginPath(); ctx.moveTo(x, 0); ctx.lineTo(x, H); ctx.stroke();
    }
    for (let y = 0; y < H; y += step) {
      ctx.beginPath(); ctx.moveTo(0, y); ctx.lineTo(W, y); ctx.stroke();
    }
    ctx.restore();

    const layout = computeRadialLayout(scene, W, H);
    const ev = scene.events[stepIdx] || scene.events[0];
    const activeFrom = `${ev.fromModule}.${ev.fromFn}`;
    const activeTo = `${ev.toModule}.${ev.toFn}`;
    const progressRatio = (stepIdx + subProgress) / Math.max(1, scene.events.length);

    // Draw all static conduits first
    for (const rawEdge of scene.edges) {
      const [m1, f1, m2, f2] = Array.isArray(rawEdge)
        ? rawEdge
        : [rawEdge.Item1, rawEdge.Item2, rawEdge.Item3, rawEdge.Item4];
      const a = layout.nodePos[`${m1}.${f1}`];
      const b = layout.nodePos[`${m2}.${f2}`];
      if (!a || !b) continue;
      const isLive =
        (activeFrom === `${m1}.${f1}` && activeTo === `${m2}.${f2}`) ||
        (activeFrom === `${m2}.${f2}` && activeTo === `${m1}.${f1}`);

      ctx.save();
      ctx.beginPath();
      const mx = (a.x + b.x) * 0.5 + (layout.cx - (a.x + b.x) * 0.5) * 0.14;
      const my = (a.y + b.y) * 0.5 + (layout.cy - (a.y + b.y) * 0.5) * 0.14;
      ctx.moveTo(a.x, a.y);
      ctx.quadraticCurveTo(mx, my, b.x, b.y);
      ctx.strokeStyle = isLive ? '#b9dcff' : 'rgba(58, 125, 204, 0.34)';
      ctx.lineWidth = isLive ? 2.6 : 1.1;
      if (isLive) {
        ctx.shadowColor = '#66ccff';
        ctx.shadowBlur = 16;
      }
      ctx.stroke();
      ctx.restore();
    }

    // Draw Eukaryotic Object cells
    for (const o of layout.objLayouts) {
      const { mod, ox, oy, towardCenter, pubR, privR, nucR, pubNodes, privNodes, scale } = o;

      // Public membrane arc
      ctx.save();
      ctx.beginPath();
      ctx.arc(ox, oy, pubR, towardCenter - 0.92, towardCenter + 0.92);
      ctx.strokeStyle = 'rgba(72, 118, 185, 0.55)';
      ctx.lineWidth = 4.5 * scale;
      ctx.stroke();

      // Private membrane arc
      if (privNodes.length > 0) {
        ctx.beginPath();
        ctx.arc(ox, oy, privR, towardCenter - 0.96, towardCenter + 0.96);
        ctx.strokeStyle = 'rgba(52, 92, 160, 0.45)';
        ctx.lineWidth = 3.5 * scale;
        ctx.stroke();
      }

      // Nucleus ring + data nodes
      ctx.beginPath();
      ctx.arc(ox, oy, nucR, 0, Math.PI * 2);
      ctx.strokeStyle = '#6db8ff';
      ctx.lineWidth = 1.6;
      ctx.stroke();

      mod.nucleus.forEach((nv, ni) => {
        const na = towardCenter + (ni - (mod.nucleus.length - 1) / 2) * 0.42;
        const nx = ox + (nucR + 12 * scale) * Math.cos(na);
        const ny = oy + (nucR + 12 * scale) * Math.sin(na);
        ctx.beginPath();
        ctx.arc(nx, ny, 3.2 * scale, 0, Math.PI * 2);
        ctx.fillStyle = '#d4e8ff';
        ctx.fill();
      });

      // Tron FLYNN object title behind nucleus
      const lx = ox - Math.cos(towardCenter) * (nucR + 28 * scale);
      const ly = oy - Math.sin(towardCenter) * (nucR + 28 * scale);
      ctx.font = `${Math.round(20 * scale)}px Flynn, sans-serif`;
      ctx.fillStyle = '#52c8ff';
      ctx.shadowColor = '#32b8ff';
      ctx.shadowBlur = 12;
      ctx.textAlign = 'center';
      ctx.textBaseline = 'middle';
      ctx.fillText(mod.label, lx, ly);
      ctx.restore();

      // Function rotors
      for (const fn of [...privNodes, ...pubNodes]) {
        const key = `${mod.id}.${fn.name}`;
        const isActive = key === activeTo || key === activeFrom;
        const spin = isActive ? tSec * 2.2 : 0;
        drawFunctionRotor(ctx, fn.x, fn.y, fn.r, isActive, 1.0, fn.name, fn.angle + spin);
      }
    }

    // Draw Central MAIN execution clock ring (exact match to Unity Breadcrumbs clock!)
    const clockR = 46 * layout.scale;
    ctx.save();
    ctx.translate(layout.cx, layout.cy);
    ctx.beginPath();
    ctx.arc(0, 0, clockR, 0, Math.PI * 2);
    ctx.strokeStyle = 'rgba(130, 185, 255, 0.35)';
    ctx.lineWidth = 2;
    ctx.stroke();

    // Progress arc
    ctx.beginPath();
    ctx.arc(0, 0, clockR, -Math.PI / 2, -Math.PI / 2 + progressRatio * Math.PI * 2);
    ctx.strokeStyle = '#d8efff';
    ctx.lineWidth = 3.2;
    ctx.shadowColor = '#70ccff';
    ctx.shadowBlur = 14;
    ctx.stroke();

    // Red start marker (like Unity Breadcrumbs endTickGO!)
    ctx.beginPath();
    ctx.moveTo(0, -clockR + 6);
    ctx.lineTo(0, -clockR - 9);
    ctx.strokeStyle = '#ff3848';
    ctx.lineWidth = 3;
    ctx.shadowColor = '#ff3848';
    ctx.shadowBlur = 10;
    ctx.stroke();

    // Center hub
    ctx.beginPath();
    ctx.arc(0, 0, 12 * layout.scale, 0, Math.PI * 2);
    ctx.strokeStyle = '#99ccff';
    ctx.lineWidth = 1.6;
    ctx.stroke();
    ctx.font = `${Math.round(11 * layout.scale)}px Framd, sans-serif`;
    ctx.fillStyle = '#c8e4ff';
    ctx.textAlign = 'center';
    ctx.fillText(scene.entryLabel, 0, clockR + 18 * layout.scale);
    ctx.restore();

    // Draw glowing DataVec bit packet moving from activeFrom -> activeTo
    const pA = layout.nodePos[activeFrom] || layout.nodePos['MAIN.main'];
    const pB = layout.nodePos[activeTo] || layout.nodePos['MAIN.main'];
    if (pA && pB) {
      const mx = (pA.x + pB.x) * 0.5 + (layout.cx - (pA.x + pB.x) * 0.5) * 0.14;
      const my = (pA.y + pB.y) * 0.5 + (layout.cy - (pA.y + pB.y) * 0.5) * 0.14;
      const t = subProgress;
      const qx = (1 - t) * (1 - t) * pA.x + 2 * (1 - t) * t * mx + t * t * pB.x;
      const qy = (1 - t) * (1 - t) * pA.y + 2 * (1 - t) * t * my + t * t * pB.y;

      // Glowing packet halo + stacked trits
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
      ctx.font = '11px monospace';
      ctx.fillStyle = '#ffffff';
      ctx.textAlign = 'center';
      ctx.fillText(ev.value, qx, qy - 12);
      ctx.restore();
    }
  }

  // Synchronized cryptographic geometry visualization on right panel
  function drawMathScene(ctx, W, H, tSec) {
    ctx.clearRect(0, 0, W, H);
    const ev = scene.events[stepIdx] || scene.events[0];
    const sum = scene.summary;

    if (currentSceneKey === 'rsa') {
      mathTag.textContent = 'CRYPTOGRAPHIC GEOMETRY // MILLER-RABIN, RSA & FACTORING';
      mathHud.innerHTML = `N = ${sum.p} &times; ${sum.q} = ${sum.n}<br/>e = ${sum.e} | d = ${sum.d}`;
      drawRsaGeometry(ctx, W, H, ev, sum, tSec);
    } else if (currentSceneKey === 'ecc') {
      mathTag.textContent = 'ELLIPTIC CURVE // y² ≡ x³ + 2x + 3 (mod 97) & ECDH';
      mathHud.innerHTML = `G = (${sum.G[0]},${sum.G[1]}) | #E = ${sum.groupSize}<br/>S = (${sum.sharedSecret[0]},${sum.sharedSecret[1]})`;
      drawEccGeometry(ctx, W, H, ev, sum, tSec);
    } else {
      mathTag.textContent = 'SECURITY LANDSCAPE // FACTORING vs. CURVES vs. LATTICE VECTORS';
      mathHud.innerHTML = `det(B) = ${sum.det} | LWE c = ${sum.lweCipher}`;
      drawLatticeGeometry(ctx, W, H, ev, sum, tSec);
    }
  }

  function drawOpenChannelBar(ctx, W, y, aliceTxt, channelTxt, bobTxt, eveTxt, secure) {
    const pad = 28;
    const bw = W - pad * 2;
    ctx.save();
    ctx.strokeStyle = secure ? 'rgba(88, 213, 255, 0.55)' : 'rgba(255, 110, 125, 0.7)';
    ctx.fillStyle = 'rgba(0, 14, 48, 0.72)';
    ctx.lineWidth = 1.4;
    ctx.beginPath();
    ctx.roundRect(pad, y, bw, 84, 6);
    ctx.fill();
    ctx.stroke();

    // Alice box, Bob box, Eve tap
    ctx.font = 'bold 12px Flynn, sans-serif';
    ctx.fillStyle = '#6bffc7';
    ctx.textAlign = 'left';
    ctx.fillText('ALICE', pad + 14, y + 22);
    ctx.font = '11px monospace';
    ctx.fillStyle = '#dceeff';
    ctx.fillText(aliceTxt, pad + 14, y + 40);

    ctx.font = 'bold 12px Flynn, sans-serif';
    ctx.fillStyle = '#58d5ff';
    ctx.textAlign = 'right';
    ctx.fillText('BOB', pad + bw - 14, y + 22);
    ctx.font = '11px monospace';
    ctx.fillStyle = '#dceeff';
    ctx.fillText(bobTxt, pad + bw - 14, y + 40);

    // Channel wire
    const x1 = pad + 158, x2 = pad + bw - 158, wy = y + 34;
    ctx.beginPath();
    ctx.moveTo(x1, wy); ctx.lineTo(x2, wy);
    ctx.strokeStyle = secure ? '#58d5ff' : '#ff6878';
    ctx.lineWidth = 2;
    ctx.stroke();

    ctx.textAlign = 'center';
    ctx.fillStyle = '#ffd470';
    ctx.font = '11px monospace';
    ctx.fillText(channelTxt, W * 0.5, wy - 10);

    ctx.fillStyle = secure ? '#ff99a4' : '#ff4c60';
    ctx.fillText(`EVE (OPEN WIRE): ${eveTxt}`, W * 0.5, y + 68);
    ctx.restore();
  }

  function drawRsaGeometry(ctx, W, H, ev, sum, tSec) {
    const cx = W * 0.5;
    const cy = H * 0.43;
    const R = Math.min(W, H) * 0.28;
    const isAttack = ev.geoKind === 'factor_rho' || stepIdx >= scene.events.length - 8;

    // Modular exponentiation / Miller-Rabin ring
    ctx.save();
    ctx.translate(cx, cy);
    ctx.beginPath();
    ctx.arc(0, 0, R, 0, Math.PI * 2);
    ctx.strokeStyle = isAttack ? 'rgba(255, 110, 125, 0.65)' : 'rgba(88, 213, 255, 0.55)';
    ctx.lineWidth = 2;
    ctx.stroke();

    // Draw witness / modular exponentiation chords around the ring
    const N = 37;
    for (let i = 0; i < N; i++) {
      const a = (i / N) * Math.PI * 2 - Math.PI / 2;
      ctx.beginPath();
      ctx.arc(Math.cos(a) * R, Math.sin(a) * R, 2.2, 0, Math.PI * 2);
      ctx.fillStyle = 'rgba(130, 195, 255, 0.55)';
      ctx.fill();
    }

    const hops = 14;
    let cur = 2;
    ctx.beginPath();
    for (let k = 0; k < hops; k++) {
      const nxt = (cur * cur + 1) % N;
      const a1 = (cur / N) * Math.PI * 2 - Math.PI / 2;
      const a2 = (nxt / N) * Math.PI * 2 - Math.PI / 2;
      ctx.moveTo(Math.cos(a1) * R, Math.sin(a1) * R);
      ctx.lineTo(Math.cos(a2) * R, Math.sin(a2) * R);
      cur = nxt;
    }
    ctx.strokeStyle = isAttack ? 'rgba(255, 110, 125, 0.72)' : 'rgba(100, 215, 255, 0.48)';
    ctx.lineWidth = 1.5;
    ctx.stroke();

    // Center N = p * q trapdoor core
    ctx.font = 'bold 20px Flynn, sans-serif';
    ctx.fillStyle = isAttack ? '#ff7e88' : '#70d8ff';
    ctx.textAlign = 'center';
    ctx.fillText(isAttack ? `${sum.n} = ${sum.p} × ${sum.q}` : `N = ${sum.n}`, 0, -8);
    ctx.font = '12px monospace';
    ctx.fillStyle = '#dceeff';
    ctx.fillText(isAttack ? 'FACTORED → PRIVATE KEY d CRACKED' : `m=${sum.msg} → c=${sum.cipher} (mod ${sum.n})`, 0, 16);
    ctx.restore();

    drawOpenChannelBar(
      ctx, W, H - 104,
      `m=${sum.msg} → c=${sum.cipher}`,
      `PUBLIC (N=${sum.n}, e=${sum.e}) | c=${sum.cipher}`,
      `c^d mod N = ${sum.recovered}`,
      isAttack ? `Factored N → d=${sum.d} → m=${sum.msg}!` : `Only sees N=${sum.n}, e=${sum.e}, c=${sum.cipher}`,
      !isAttack
    );
  }

  function drawEccGeometry(ctx, W, H, ev, sum, tSec) {
    const padX = 48;
    const topY = 54;
    const plotW = W - padX * 2;
    const plotH = H - 178;
    const p = sum.p;

    // Background grid for F_97 + continuous curve ghost overlay
    ctx.save();
    ctx.strokeStyle = 'rgba(70, 145, 235, 0.22)';
    ctx.strokeRect(padX, topY, plotW, plotH);

    // Continuous real elliptic curve y^2 = x^3 - 2x + 2 ghost in background to illustrate tangent/chord geometry
    ctx.beginPath();
    let started = false;
    for (let i = 0; i <= 240; i++) {
      const xr = -1.75 + (i / 240) * 4.4;
      const rhs = xr * xr * xr - 2 * xr + 2;
      if (rhs >= 0) {
        const yr = Math.sqrt(rhs);
        const sx = padX + ((xr + 2.1) / 5.0) * plotW;
        const sy = topY + plotH * 0.5 - (yr / 4.2) * (plotH * 0.44);
        if (!started) { ctx.moveTo(sx, sy); started = true; } else ctx.lineTo(sx, sy);
      }
    }
    ctx.strokeStyle = 'rgba(88, 213, 255, 0.22)';
    ctx.lineWidth = 2;
    ctx.stroke();

    ctx.beginPath();
    started = false;
    for (let i = 0; i <= 240; i++) {
      const xr = -1.75 + (i / 240) * 4.4;
      const rhs = xr * xr * xr - 2 * xr + 2;
      if (rhs >= 0) {
        const yr = -Math.sqrt(rhs);
        const sx = padX + ((xr + 2.1) / 5.0) * plotW;
        const sy = topY + plotH * 0.5 - (yr / 4.2) * (plotH * 0.44);
        if (!started) { ctx.moveTo(sx, sy); started = true; } else ctx.lineTo(sx, sy);
      }
    }
    ctx.stroke();

    const toScreen = ([x, y]) => [
      padX + (x / p) * plotW,
      topY + plotH - (y / p) * plotH
    ];

    // Plot all finite field curve points E(F_97)
    for (const pt of sum.curvePoints) {
      const [sx, sy] = toScreen(pt);
      ctx.beginPath();
      ctx.arc(sx, sy, 2.3, 0, Math.PI * 2);
      ctx.fillStyle = 'rgba(110, 185, 255, 0.42)';
      ctx.fill();
    }

    // Plot Alice's double-and-add vector path
    const path = [sum.G, ...sum.alicePath];
    ctx.beginPath();
    path.forEach((pt, idx) => {
      const [sx, sy] = toScreen(pt);
      if (idx === 0) ctx.moveTo(sx, sy);
      else ctx.lineTo(sx, sy);
    });
    ctx.strokeStyle = '#6bffc7';
    ctx.lineWidth = 2;
    ctx.shadowColor = '#6bffc7';
    ctx.shadowBlur = 10;
    ctx.stroke();
    ctx.shadowBlur = 0;

    // Highlight G, A, B, Shared S
    const marks = [
      { pt: sum.G, lbl: `G(${sum.G[0]},${sum.G[1]})`, col: '#ffffff' },
      { pt: sum.alicePub, lbl: `A=19G`, col: '#6bffc7' },
      { pt: sum.bobPub, lbl: `B=27G`, col: '#58d5ff' },
      { pt: sum.sharedSecret, lbl: `S=aB=bA`, col: '#ffd470' }
    ];
    for (const mk of marks) {
      const [sx, sy] = toScreen(mk.pt);
      ctx.beginPath();
      ctx.arc(sx, sy, 6, 0, Math.PI * 2);
      ctx.fillStyle = mk.col;
      ctx.shadowColor = mk.col;
      ctx.shadowBlur = 14;
      ctx.fill();
      ctx.shadowBlur = 0;
      ctx.font = 'bold 11px monospace';
      ctx.fillStyle = mk.col;
      ctx.fillText(mk.lbl, sx + 9, sy - 6);
    }
    ctx.restore();

    drawOpenChannelBar(
      ctx, W, H - 104,
      `a=${sum.alicePriv} → A=(${sum.alicePub[0]},${sum.alicePub[1]})`,
      `OPEN WIRE: A & B + cipher=${sum.cipher}`,
      `b=${sum.bobPriv} → B=(${sum.bobPub[0]},${sum.bobPub[1]})`,
      `Sees A, B, G — cannot invert k·G=A via integer factoring`,
      true
    );
  }

  function drawLatticeGeometry(ctx, W, H, ev, sum, tSec) {
    const cx = W * 0.36;
    const cy = H * 0.62;
    const unit = Math.min(W, H) * 0.0135;

    ctx.save();
    // Draw 2D lattice points spanned by reduced basis r1, r2
    const [r1, r2] = sum.reducedBasis;
    const [b1, b2] = sum.initialBasis;
    for (let i = -8; i <= 8; i++) {
      for (let j = -8; j <= 8; j++) {
        const lx = i * r1[0] + j * r2[0];
        const ly = i * r1[1] + j * r2[1];
        const sx = cx + lx * unit;
        const sy = cy - ly * unit;
        if (sx > 24 && sx < W - 24 && sy > 44 && sy < H - 115) {
          ctx.beginPath();
          ctx.arc(sx, sy, 2.5, 0, Math.PI * 2);
          ctx.fillStyle = 'rgba(120, 195, 255, 0.48)';
          ctx.fill();
        }
      }
    }

    const drawVec = (vec, color, label, dashed) => {
      const ex = cx + vec[0] * unit;
      const ey = cy - vec[1] * unit;
      ctx.save();
      ctx.beginPath();
      if (dashed) ctx.setLineDash([6, 4]);
      ctx.moveTo(cx, cy);
      ctx.lineTo(ex, ey);
      ctx.strokeStyle = color;
      ctx.lineWidth = 2.6;
      ctx.shadowColor = color;
      ctx.shadowBlur = 12;
      ctx.stroke();
      ctx.beginPath();
      ctx.arc(ex, ey, 4.5, 0, Math.PI * 2);
      ctx.fillStyle = color;
      ctx.fill();
      ctx.font = 'bold 11px monospace';
      ctx.fillStyle = color;
      ctx.fillText(label, ex + 8, ey - 6);
      ctx.restore();
    };

    // Skewed public basis (coral/gold) vs reduced short secret basis (mint/cyan)
    drawVec(b1, '#ff8090', `b1(${b1[0]},${b1[1]})`, true);
    drawVec(b2, '#ffd470', `b2(${b2[0]},${b2[1]})`, true);
    drawVec(r1, '#6bffc7', `r1(${r1[0]},${r1[1]})`, false);
    drawVec(r2, '#58d5ff', `r2(${r2[0]},${r2[1]})`, false);

    // Noisy LWE target point near lattice point
    const tx = cx + (r1[0] + r2[0] + 0.45) * unit;
    const ty = cy - (r1[1] + r2[1] - 0.35) * unit;
    ctx.beginPath();
    ctx.arc(tx, ty, 6, 0, Math.PI * 2);
    ctx.fillStyle = '#ffffff';
    ctx.shadowColor = '#ffffff';
    ctx.shadowBlur = 14;
    ctx.fill();
    ctx.font = '11px monospace';
    ctx.fillText('LWE + noise e', tx + 9, ty + 4);
    ctx.restore();

    drawOpenChannelBar(
      ctx, W, H - 104,
      `RSA: N=${sum.rsaN}→${sum.rsaP}×${sum.rsaQ}`,
      `ECC: ECDLP intact | LATTICE: LWE c=${sum.lweCipher}`,
      `Decoded bit = ${sum.lweDecodedBit}`,
      `Factoring breaks RSA; Lattices resist classical & quantum`,
      true
    );
  }

  function updateInspector() {
    const ev = scene.events[stepIdx] || scene.events[0];
    const fnKey = `${ev.toModule}.${ev.toFn}`;
    activeFnName.textContent = `${ev.kind.toUpperCase()} // ${fnKey}`;
    depthLabel.textContent = `DEPTH ${ev.depth}`;
    packetVal.textContent = ev.value;
    stepCount.textContent = `${stepIdx + 1}/${scene.events.length}`;
    scrubber.max = Math.max(0, scene.events.length - 1);
    scrubber.value = stepIdx;
    radialHud.innerHTML = `Theme: TRON<br/>Lang: F# (${scene.scene.toUpperCase()})<br/>IPS: ${speed.toFixed(1)}`;

    // Find matching F# code snippet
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

    // Trit / bit bar
    const bits = (ev.bits || '0').replace(/[^01]/g, '').slice(-16);
    bitBar.innerHTML = bits.split('').map(b =>
      `<span class="trit ${b === '1' ? 'one' : 'zero'}">${b}</span>`
    ).join('');

    // Summary key-values
    const entries = Object.entries(scene.summary)
      .filter(([, v]) => typeof v !== 'object' || (Array.isArray(v) && v.length <= 2))
      .slice(0, 6);
    summaryGrid.innerHTML = entries.map(([k, v]) =>
      `<div class="kv-item"><span class="k">${k}:</span> <span class="v">${Array.isArray(v) ? `(${v.join(',')})` : v}</span></div>`
    ).join('');

    // Breadcrumb stack list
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
    document.querySelectorAll('.tab-btn').forEach(b => b.classList.toggle('active', b.dataset.scene === key));
    updateInspector();
  }

  document.querySelectorAll('.tab-btn').forEach(btn => {
    btn.addEventListener('click', () => loadScene(btn.dataset.scene));
  });

  document.getElementById('btnPlay').addEventListener('click', (e) => {
    playing = !playing;
    e.target.textContent = playing ? 'Pause' : 'Play';
  });

  document.getElementById('btnNext').addEventListener('click', () => {
    playing = false;
    document.getElementById('btnPlay').textContent = 'Play';
    stepIdx = (stepIdx + 1) % scene.events.length;
    subProgress = 0.5;
    updateInspector();
  });

  document.getElementById('btnPrev').addEventListener('click', () => {
    playing = false;
    document.getElementById('btnPlay').textContent = 'Play';
    stepIdx = (stepIdx - 1 + scene.events.length) % scene.events.length;
    subProgress = 0.5;
    updateInspector();
  });

  scrubber.addEventListener('input', (e) => {
    playing = false;
    document.getElementById('btnPlay').textContent = 'Play';
    stepIdx = Number(e.target.value);
    subProgress = 0.5;
    updateInspector();
  });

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

  const urlScene = new URLSearchParams(window.location.search).get('scene');
  loadScene(TRACES[urlScene] ? urlScene : 'rsa');
  requestAnimationFrame(frame);
})();
