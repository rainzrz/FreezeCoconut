// ── Ponte com o C# (WebView2 postMessage) ──
const host = window.chrome?.webview;
function send(msg) { host?.postMessage(msg); }
function setKey(key, value) { send({ type: "set", key, value }); }

// Estado local (espelho do OverlaySettings). Preenchido pelo "state" inicial.
let state = {};
let meta = { markerNames: ["Círculo", "Cruz", "Losango", "Quadrado"], colorPresets: [], limits: {} };

// ── Recebe mensagens do C# ──
host?.addEventListener("message", (e) => {
  const m = e.data;
  if (!m || !m.type) return;
  if (m.type === "state") {
    state = m.payload || {};
    if (m.meta) meta = { ...meta, ...m.meta };
    render();
  } else if (m.type === "patch") {
    state[m.key] = m.value;
    reflect(m.key);
  } else if (m.type === "log") {
    appendLog(m.line);
  }
});

// ── Toggles ──
document.querySelectorAll(".toggle-row").forEach(row => {
  row.addEventListener("click", () => {
    const key = row.dataset.key;
    const next = !state[key];
    state[key] = next;
    row.classList.toggle("on", next);
    setKey(key, next);
  });
});

// ── Cards colapsáveis ──
document.querySelectorAll(".card[data-collapsible] .card-head").forEach(head => {
  head.addEventListener("click", () => head.parentElement.classList.toggle("collapsed"));
});

// ── Sliders ──
function bindSlider(id, key, fmt) {
  const el = document.getElementById(id);
  const val = document.getElementById(id + "Val");
  el.addEventListener("input", () => {
    let v = parseFloat(el.value);
    state[key] = v;
    if (val) val.textContent = fmt(v);
    setKey(key, v);
  });
}
bindSlider("dotRadius", "DotRadius", v => Math.round(v) + "px");
bindSlider("opacity", "Opacity", v => Math.round(v * 100) + "%");
bindSlider("visDist", "VisDistMax", v => Math.round(v) + "m");

// ── Botão F5 (toggle overlay) ──
document.querySelector("[data-hotkey]")?.addEventListener("click", () => {
  const next = !state.ShowOverlay;
  state.ShowOverlay = next;
  setKey("ShowOverlay", next);
  reflect("ShowOverlay");
});

// ── Render completo (após "state") ──
function render() {
  // Toggles
  document.querySelectorAll(".toggle-row").forEach(row => {
    row.classList.toggle("on", !!state[row.dataset.key]);
  });

  // Sliders + limites
  const L = meta.limits || {};
  applySlider("dotRadius", "DotRadius", L.DotRadiusMin ?? 2, L.DotRadiusMax ?? 20, v => Math.round(v) + "px");
  applySlider("opacity", "Opacity", L.OpacityMin ?? 0.2, L.OpacityMax ?? 1, v => Math.round(v * 100) + "%");
  applySlider("visDist", "VisDistMax", L.VisDistAbsMin ?? 0, L.VisDistAbsMax ?? 150, v => Math.round(v) + "m");

  // Segmented marcador
  const seg = document.getElementById("markerSeg");
  seg.innerHTML = "";
  meta.markerNames.forEach((name, i) => {
    const item = document.createElement("div");
    item.className = "seg-item" + (state.Marker === i ? " active" : "");
    item.textContent = name;
    item.addEventListener("click", () => {
      state.Marker = i;
      seg.querySelectorAll(".seg-item").forEach((x, j) => x.classList.toggle("active", j === i));
      setKey("Marker", i);
    });
    seg.appendChild(item);
  });

  // Swatches de cor (inimigos)
  const sw = document.getElementById("enemySwatches");
  sw.innerHTML = "";
  (meta.colorPresets || []).forEach((c, i) => {
    const s = document.createElement("div");
    s.className = "swatch" + (state.EnemyColorIndex === i ? " active" : "");
    s.style.background = `rgb(${Math.round(c.r*255)},${Math.round(c.g*255)},${Math.round(c.b*255)})`;
    s.title = c.name;
    s.addEventListener("click", () => {
      state.EnemyColorIndex = i;
      sw.querySelectorAll(".swatch").forEach((x, j) => x.classList.toggle("active", j === i));
      setKey("EnemyColorIndex", i);
    });
    sw.appendChild(s);
  });
}

function applySlider(id, key, min, max, fmt) {
  const el = document.getElementById(id);
  const val = document.getElementById(id + "Val");
  el.min = min; el.max = max;
  el.value = state[key] ?? min;
  if (val) val.textContent = fmt(parseFloat(el.value));
}

// ── Reflete uma única chave (patch do C#) ──
function reflect(key) {
  const row = document.querySelector(`.toggle-row[data-key="${key}"]`);
  if (row) { row.classList.toggle("on", !!state[key]); return; }
}

// ── Log ──
function appendLog(line) {
  const box = document.getElementById("log");
  const div = document.createElement("div");
  div.textContent = line;
  box.appendChild(div);
  while (box.children.length > 60) box.removeChild(box.firstChild);
  box.scrollTop = box.scrollHeight;
}

// Sinaliza pronto → C# envia o "state" inicial
window.addEventListener("DOMContentLoaded", () => send({ type: "ready" }));
