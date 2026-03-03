(() => {
  const $ = (id) => document.getElementById(id);

  const els = {
    screen: $("screen"),
    baseCanvas: $("baseCanvas"),
    effectCanvas: $("effectCanvas"),

    hub: $("hub"),
    hubSightseeing: $("hubSightseeing"),
    hubFrame: $("hubFrame"),
    closeHub: $("closeHub"),

    modeSightseeing: $("modeSightseeing"),
    modeFrame: $("modeFrame"),

    holdBtn: $("holdBtn"),

    wheelText: $("wheelText"),
    colorRed: $("colorRed"),
    colorBlue: $("colorBlue"),
    colorYellow: $("colorYellow"),
    wheelSpeed: $("wheelSpeed"),
    blurStrength: $("blurStrength"),
    blurStrengthLabel: $("blurStrengthLabel"),
    lingerMs: $("lingerMs"),
    lingerMsLabel: $("lingerMsLabel"),

    statusDot: $("statusDot"),
    statusText: $("statusText"),

    capturePreview: $("capturePreview"),
    downloadCapture: $("downloadCapture"),
    clearCapture: $("clearCapture"),
    captureHint: $("captureHint"),
  };

  const state = {
    mode: "sightseeing",
    holdActive: false,
    effectActive: false,
    blurActive: false,

    wheel: {
      text: "",
      color: "blue",
      speed: "medium",
    },

    blurStrengthPx: 10,
    lingerMs: 1500,

    snapshotBitmap: null,
    snapshotPromise: null,
    blurLingerUntil: 0,

    captureUrl: "",
  };

  const COLORS = {
    red: { a: "#FF3B5C", b: "#FF7A9A" },
    blue: { a: "#4DA3FF", b: "#7BD3FF" },
    yellow: { a: "#FFD24D", b: "#FFF2A6" },
  };

  const SPEED_RAD_PER_SEC = {
    slow: 0.8,
    medium: 1.9,
    fast: 3.6,
  };

  function isTextEntryTarget(target) {
    if (!target) return false;
    const tag = (target.tagName || "").toLowerCase();
    if (tag === "input" || tag === "textarea" || tag === "select") return true;
    if (target.isContentEditable) return true;
    return false;
  }

  function clamp(v, a, b) {
    return Math.max(a, Math.min(b, v));
  }

  function setStatus(active, text) {
    els.statusDot.classList.toggle("is-active", !!active);
    els.statusText.textContent = text;
  }

  function setMode(mode) {
    state.mode = mode;
    els.modeSightseeing.classList.toggle("is-selected", mode === "sightseeing");
    els.modeFrame.classList.toggle("is-selected", mode === "frame");
  }

  function setWheelColor(color) {
    state.wheel.color = color;
    els.colorRed.classList.toggle("is-selected", color === "red");
    els.colorBlue.classList.toggle("is-selected", color === "blue");
    els.colorYellow.classList.toggle("is-selected", color === "yellow");
  }

  function openHub() {
    state.holdActive = true;
    els.hub.classList.add("is-open");
    els.hub.setAttribute("aria-hidden", "false");
  }

  function closeHub() {
    state.holdActive = false;
    els.hub.classList.remove("is-open");
    els.hub.setAttribute("aria-hidden", "true");

    if (state.blurActive) {
      state.blurLingerUntil = performance.now() + state.lingerMs;
      if (state.lingerMs === 0) stopBlur();
    }
  }

  async function snapshotBase() {
    if (state.snapshotBitmap) return state.snapshotBitmap;
    if (state.snapshotPromise) return state.snapshotPromise;

    state.snapshotPromise = (async () => {
      try {
        const bmp = await createImageBitmap(els.baseCanvas);
        state.snapshotBitmap = bmp;
        return bmp;
      } finally {
        state.snapshotPromise = null;
      }
    })();

    return state.snapshotPromise;
  }

  async function startBlur() {
    if (state.snapshotBitmap) {
      try {
        state.snapshotBitmap.close?.();
      } catch {
        // ignore
      }
    }
    state.snapshotBitmap = null;
    state.snapshotPromise = null;

    state.effectActive = true;
    state.blurActive = true;
    state.blurLingerUntil = Infinity;
    setStatus(true, "Sightseeing (blur)");

    try {
      await snapshotBase();
    } catch (e) {
      console.warn("Snapshot failed:", e);
    }
  }

  function stopBlur() {
    state.blurActive = false;
    state.effectActive = false;
    state.blurLingerUntil = 0;
    if (state.snapshotBitmap) {
      try {
        state.snapshotBitmap.close?.();
      } catch {
        // ignore
      }
    }
    state.snapshotBitmap = null;
    state.snapshotPromise = null;
    setStatus(false, "Idle");
  }

  function setCapture(url) {
    if (state.captureUrl) URL.revokeObjectURL(state.captureUrl);
    state.captureUrl = url;
    els.capturePreview.src = url || "";
    els.downloadCapture.disabled = !url;
    els.clearCapture.disabled = !url;
    els.captureHint.textContent = url ? "Captured." : "No capture yet.";
  }

  async function captureFrame() {
    state.effectActive = true;
    setStatus(true, "Frame (capturing)");

    let stream = null;
    try {
      const md = navigator.mediaDevices;
      if (!md) throw new Error("mediaDevices is not available.");

      if (md.getDisplayMedia) {
        stream = await md.getDisplayMedia({ video: true, audio: false });
      } else if (md.getUserMedia) {
        stream = await md.getUserMedia({ video: true, audio: false });
      } else {
        throw new Error("No supported capture API found.");
      }

      const video = document.createElement("video");
      video.muted = true;
      video.playsInline = true;
      video.srcObject = stream;

      await new Promise((resolve) => {
        video.onloadedmetadata = () => resolve();
      });
      await video.play();

      await new Promise((r) => requestAnimationFrame(() => r()));

      const w = Math.max(1, video.videoWidth || 0);
      const h = Math.max(1, video.videoHeight || 0);
      const c = document.createElement("canvas");
      c.width = w;
      c.height = h;
      const ctx = c.getContext("2d", { alpha: false });
      ctx.drawImage(video, 0, 0, w, h);

      const blob = await new Promise((resolve) => c.toBlob(resolve, "image/png"));
      if (!blob) throw new Error("PNG encoding failed.");

      setCapture(URL.createObjectURL(blob));
      setStatus(false, "Idle");
      state.effectActive = false;
    } catch (e) {
      console.warn(e);
      els.captureHint.textContent = `Capture failed: ${e?.message || e}`;
      setStatus(false, "Idle");
      state.effectActive = false;
    } finally {
      try {
        stream?.getTracks?.().forEach((t) => t.stop());
      } catch {
        // ignore
      }
    }
  }

  function downloadCapture() {
    if (!state.captureUrl) return;
    const a = document.createElement("a");
    a.href = state.captureUrl;
    a.download = `visualblend-frame-${new Date().toISOString().replaceAll(":", "-")}.png`;
    a.click();
  }

  function getWheelText() {
    const user = (state.wheel.text || "").trim();
    if (user) return user;
    return state.mode === "frame" ? "Take Screenshot" : "Open Valorant";
  }

  function splitText(text) {
    const t = String(text || "").trim();
    if (!t) return [""];
    if (t.length <= 14) return [t];

    const parts = t.split(/\s+/g);
    if (parts.length === 1) return [t.slice(0, 14), t.slice(14, 28)];

    const lines = [];
    let line = "";
    for (const p of parts) {
      const next = line ? `${line} ${p}` : p;
      if (next.length > 14 && line) {
        lines.push(line);
        line = p;
        if (lines.length === 2) break;
      } else {
        line = next;
      }
    }
    if (lines.length < 2 && line) lines.push(line);
    return lines.slice(0, 2);
  }

  function drawWheel(ctx, cx, cy, r, rotation, colorKey, text) {
    const color = COLORS[colorKey] || COLORS.blue;

    ctx.save();
    ctx.translate(cx, cy);
    ctx.rotate(rotation);

    const segments = 12;
    const ringW = Math.max(8, r * 0.18);
    const innerR = r - ringW;

    const grad = ctx.createRadialGradient(0, 0, innerR * 0.2, 0, 0, r);
    grad.addColorStop(0, "rgba(255,255,255,0.10)");
    grad.addColorStop(0.35, color.b);
    grad.addColorStop(1, color.a);

    for (let i = 0; i < segments; i++) {
      const a0 = (i / segments) * Math.PI * 2;
      const a1 = ((i + 1) / segments) * Math.PI * 2;
      ctx.beginPath();
      ctx.arc(0, 0, r - ringW * 0.5, a0, a1);
      ctx.strokeStyle = grad;
      ctx.globalAlpha = i % 2 === 0 ? 0.95 : 0.55;
      ctx.lineWidth = ringW;
      ctx.lineCap = "round";
      ctx.stroke();
    }

    ctx.globalAlpha = 1;
    ctx.beginPath();
    ctx.arc(0, 0, innerR, 0, Math.PI * 2);
    ctx.fillStyle = "rgba(10,14,28,0.88)";
    ctx.fill();

    ctx.beginPath();
    ctx.arc(0, 0, innerR, 0, Math.PI * 2);
    ctx.strokeStyle = "rgba(255,255,255,0.10)";
    ctx.lineWidth = Math.max(1, r * 0.02);
    ctx.stroke();

    ctx.restore();

    ctx.save();
    ctx.translate(cx, cy);

    const lines = splitText(text);
    const fontSize = clamp(r * 0.20, 14, 28);
    ctx.font = `900 ${fontSize}px ui-sans-serif, system-ui, -apple-system, Segoe UI, Roboto, Arial`;
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";

    ctx.fillStyle = "rgba(255,255,255,0.92)";
    ctx.shadowColor = "rgba(0,0,0,0.55)";
    ctx.shadowBlur = 10;

    const lineH = fontSize * 1.12;
    for (let i = 0; i < lines.length; i++) {
      ctx.fillText(lines[i], 0, -((lines.length - 1) * lineH) / 2 + i * lineH);
    }

    ctx.restore();
  }

  function fitCanvasToElement(canvas, el) {
    const rect = el.getBoundingClientRect();
    const dpr = Math.max(1, Math.min(2.5, window.devicePixelRatio || 1));
    const w = Math.max(1, Math.floor(rect.width * dpr));
    const h = Math.max(1, Math.floor(rect.height * dpr));
    if (canvas.width !== w || canvas.height !== h) {
      canvas.width = w;
      canvas.height = h;
    }
    return { w, h, dpr };
  }

  function drawBase(tMs) {
    const { w, h } = fitCanvasToElement(els.baseCanvas, els.screen);
    const ctx = els.baseCanvas.getContext("2d", { alpha: false });

    const t = tMs / 1000;
    const bg = ctx.createLinearGradient(0, 0, w, h);
    bg.addColorStop(0, "#0A0F22");
    bg.addColorStop(1, "#070A12");
    ctx.fillStyle = bg;
    ctx.fillRect(0, 0, w, h);

    const glow1x = w * (0.22 + 0.02 * Math.sin(t * 0.7));
    const glow1y = h * (0.33 + 0.02 * Math.cos(t * 0.6));
    const g1 = ctx.createRadialGradient(glow1x, glow1y, 0, glow1x, glow1y, Math.min(w, h) * 0.62);
    g1.addColorStop(0, "rgba(77,163,255,0.22)");
    g1.addColorStop(1, "rgba(77,163,255,0.0)");
    ctx.fillStyle = g1;
    ctx.fillRect(0, 0, w, h);

    const glow2x = w * (0.76 + 0.02 * Math.cos(t * 0.55));
    const glow2y = h * (0.62 + 0.02 * Math.sin(t * 0.5));
    const g2 = ctx.createRadialGradient(glow2x, glow2y, 0, glow2x, glow2y, Math.min(w, h) * 0.7);
    g2.addColorStop(0, "rgba(255,59,92,0.16)");
    g2.addColorStop(1, "rgba(255,59,92,0.0)");
    ctx.fillStyle = g2;
    ctx.fillRect(0, 0, w, h);

    const pad = Math.round(Math.min(w, h) * 0.05);
    const cardW = Math.round(w * 0.34);
    const cardH = Math.round(h * 0.32);
    ctx.fillStyle = "rgba(255,255,255,0.06)";
    ctx.strokeStyle = "rgba(255,255,255,0.10)";
    ctx.lineWidth = Math.max(1, Math.round(Math.min(w, h) * 0.003));

    const blocks = [
      { x: pad, y: pad, w: cardW, h: cardH },
      { x: pad, y: pad + cardH + pad, w: cardW, h: Math.round(h * 0.44) - pad },
      { x: pad + cardW + pad, y: pad, w: w - (pad * 3 + cardW), h: Math.round(h * 0.34) },
      { x: pad + cardW + pad, y: pad + Math.round(h * 0.34) + pad, w: w - (pad * 3 + cardW), h: h - (pad * 3 + Math.round(h * 0.34)) },
    ];

    for (const b of blocks) {
      roundRect(ctx, b.x, b.y, b.w, b.h, Math.round(Math.min(b.w, b.h) * 0.06));
      ctx.fill();
      ctx.stroke();
    }

    ctx.fillStyle = "rgba(255,255,255,0.82)";
    ctx.font = `800 ${clamp(Math.round(h * 0.035), 14, 22)}px ui-sans-serif, system-ui`;
    ctx.fillText("Standard UI (unchanged layout)", pad + 14, pad + 26);
    ctx.fillStyle = "rgba(255,255,255,0.55)";
    ctx.font = `700 ${clamp(Math.round(h * 0.026), 12, 16)}px ui-sans-serif, system-ui`;
    ctx.fillText("Effects render on top of this frame.", pad + 14, pad + 48);

    const meterX = w - pad - Math.round(w * 0.20);
    const meterY = pad + 18;
    const meterW = Math.round(w * 0.20);
    const meterH = Math.round(h * 0.028);
    const p = 0.35 + 0.2 * (0.5 + 0.5 * Math.sin(t * 0.9));

    roundRect(ctx, meterX, meterY, meterW, meterH, Math.round(meterH / 2));
    ctx.fillStyle = "rgba(0,0,0,0.35)";
    ctx.fill();

    roundRect(ctx, meterX, meterY, Math.round(meterW * p), meterH, Math.round(meterH / 2));
    ctx.fillStyle = "rgba(83,247,166,0.88)";
    ctx.fill();
  }

  function drawEffect(tMs) {
    const { w, h } = fitCanvasToElement(els.effectCanvas, els.screen);
    const ctx = els.effectCanvas.getContext("2d", { alpha: true });
    ctx.clearRect(0, 0, w, h);

    const now = tMs;
    if (state.blurActive && !state.holdActive && now > state.blurLingerUntil && state.blurLingerUntil !== Infinity) {
      stopBlur();
    }

    if (!state.blurActive) return;

    const bmp = state.snapshotBitmap;
    if (bmp) {
      ctx.save();
      ctx.filter = `blur(${state.blurStrengthPx}px)`;
      ctx.globalAlpha = 1;
      ctx.drawImage(bmp, 0, 0, w, h);
      ctx.restore();
    } else {
      ctx.fillStyle = "rgba(0,0,0,0.35)";
      ctx.fillRect(0, 0, w, h);
    }

    ctx.fillStyle = "rgba(0,0,0,0.28)";
    ctx.fillRect(0, 0, w, h);

    const cx = w * 0.5;
    const cy = h * 0.52;
    const r = Math.min(w, h) * 0.22;
    const rotation = (tMs / 1000) * (SPEED_RAD_PER_SEC[state.wheel.speed] || SPEED_RAD_PER_SEC.medium);
    drawWheel(ctx, cx, cy, r, rotation, state.wheel.color, getWheelText());

    ctx.save();
    ctx.globalAlpha = 0.9;
    ctx.fillStyle = "rgba(255,255,255,0.70)";
    ctx.font = `800 ${clamp(Math.round(h * 0.028), 12, 16)}px ui-sans-serif, system-ui`;
    ctx.textAlign = "center";
    ctx.textBaseline = "middle";
    ctx.fillText("VISUAL BLEND ACTIVE", cx, cy - r - Math.max(18, r * 0.25));
    ctx.restore();
  }

  function roundRect(ctx, x, y, w, h, r) {
    const rr = clamp(r, 0, Math.min(w, h) / 2);
    ctx.beginPath();
    ctx.moveTo(x + rr, y);
    ctx.arcTo(x + w, y, x + w, y + h, rr);
    ctx.arcTo(x + w, y + h, x, y + h, rr);
    ctx.arcTo(x, y + h, x, y, rr);
    ctx.arcTo(x, y, x + w, y, rr);
    ctx.closePath();
  }

  function startLoop() {
    const tick = (t) => {
      drawBase(t);
      drawEffect(t);
      requestAnimationFrame(tick);
    };
    requestAnimationFrame(tick);
  }

  function bindUi() {
    setMode("sightseeing");
    setWheelColor("blue");
    els.wheelSpeed.value = "medium";

    els.modeSightseeing.addEventListener("click", () => setMode("sightseeing"));
    els.modeFrame.addEventListener("click", () => setMode("frame"));

    els.wheelText.addEventListener("input", (e) => {
      state.wheel.text = e.target.value;
    });

    els.wheelSpeed.addEventListener("change", (e) => {
      state.wheel.speed = e.target.value;
    });

    els.colorRed.addEventListener("click", () => setWheelColor("red"));
    els.colorBlue.addEventListener("click", () => setWheelColor("blue"));
    els.colorYellow.addEventListener("click", () => setWheelColor("yellow"));

    els.blurStrength.addEventListener("input", (e) => {
      const v = Number(e.target.value);
      state.blurStrengthPx = v;
      els.blurStrengthLabel.textContent = String(v);
    });
    els.lingerMs.addEventListener("input", (e) => {
      const v = Number(e.target.value);
      state.lingerMs = v;
      els.lingerMsLabel.textContent = String(v);
    });

    els.hubSightseeing.addEventListener("click", async () => {
      setMode("sightseeing");
      await startBlur();
    });

    els.hubFrame.addEventListener("click", async () => {
      setMode("frame");
      await captureFrame();
    });

    els.closeHub.addEventListener("click", () => closeHub());

    els.holdBtn.addEventListener("pointerdown", (e) => {
      e.preventDefault();
      openHub();
      els.holdBtn.setPointerCapture?.(e.pointerId);
    });
    const endHold = () => closeHub();
    els.holdBtn.addEventListener("pointerup", endHold);
    els.holdBtn.addEventListener("pointercancel", endHold);
    els.holdBtn.addEventListener("lostpointercapture", endHold);

    window.addEventListener("keydown", (e) => {
      if (isTextEntryTarget(e.target) || isTextEntryTarget(document.activeElement)) return;
      const isSemi = e.code === "Semicolon" || e.key === ";";
      if (!isSemi) return;

      e.preventDefault();
      if (!state.holdActive) openHub();
    });

    window.addEventListener("keyup", (e) => {
      const isSemi = e.code === "Semicolon" || e.key === ";";
      if (!isSemi) return;
      closeHub();
    });

    els.downloadCapture.addEventListener("click", downloadCapture);
    els.clearCapture.addEventListener("click", () => setCapture(""));

    window.addEventListener("visibilitychange", () => {
      if (document.hidden) closeHub();
    });
  }

  function init() {
    bindUi();
    setStatus(false, "Idle");

    els.blurStrengthLabel.textContent = String(state.blurStrengthPx);
    els.lingerMsLabel.textContent = String(state.lingerMs);

    startLoop();
  }

  init();
})();
