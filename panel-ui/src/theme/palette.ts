// Derivação de uma paleta completa a partir de UMA cor de acento (HEX).
// A UI inteira consome as variáveis CSS resultantes, então trocar a cor muda tudo.

export interface Palette {
  accent: string;      // cor base
  accent2: string;     // secundária (análoga, deslocada no matiz)
  accentSoft: string;  // baixa opacidade (glows)
  accentFg: string;    // texto legível sobre o acento
  grad: string;        // gradiente accent → accent2
  line: string;        // borda com leve tint do acento
}

// ── conversões ──
function hexToHsl(hex: string): [number, number, number] {
  let h = hex.replace("#", "");
  if (h.length === 3) h = h.split("").map((c) => c + c).join("");
  const r = parseInt(h.slice(0, 2), 16) / 255;
  const g = parseInt(h.slice(2, 4), 16) / 255;
  const b = parseInt(h.slice(4, 6), 16) / 255;

  const max = Math.max(r, g, b);
  const min = Math.min(r, g, b);
  let hue = 0;
  const l = (max + min) / 2;
  const d = max - min;
  const s = d === 0 ? 0 : d / (1 - Math.abs(2 * l - 1));

  if (d !== 0) {
    if (max === r) hue = ((g - b) / d) % 6;
    else if (max === g) hue = (b - r) / d + 2;
    else hue = (r - g) / d + 4;
    hue *= 60;
    if (hue < 0) hue += 360;
  }
  return [hue, s * 100, l * 100];
}

function hslToHex(hDeg: number, s: number, l: number): string {
  const hh = ((hDeg % 360) + 360) % 360;
  const ss = clamp(s, 0, 100) / 100;
  const ll = clamp(l, 0, 100) / 100;
  const c = (1 - Math.abs(2 * ll - 1)) * ss;
  const x = c * (1 - Math.abs(((hh / 60) % 2) - 1));
  const m = ll - c / 2;
  let r = 0, g = 0, b = 0;
  if (hh < 60) [r, g, b] = [c, x, 0];
  else if (hh < 120) [r, g, b] = [x, c, 0];
  else if (hh < 180) [r, g, b] = [0, c, x];
  else if (hh < 240) [r, g, b] = [0, x, c];
  else if (hh < 300) [r, g, b] = [x, 0, c];
  else [r, g, b] = [c, 0, x];
  const to = (v: number) => Math.round((v + m) * 255).toString(16).padStart(2, "0");
  return `#${to(r)}${to(g)}${to(b)}`;
}

function clamp(v: number, lo: number, hi: number) {
  return Math.min(hi, Math.max(lo, v));
}

function luminance(hex: string): number {
  let h = hex.replace("#", "");
  if (h.length === 3) h = h.split("").map((c) => c + c).join("");
  const ch = [0, 2, 4].map((i) => {
    const v = parseInt(h.slice(i, i + 2), 16) / 255;
    return v <= 0.03928 ? v / 12.92 : Math.pow((v + 0.055) / 1.055, 2.4);
  });
  return 0.2126 * ch[0] + 0.7152 * ch[1] + 0.0722 * ch[2];
}

export function derivePalette(baseHex: string): Palette {
  const [h, s, l] = hexToHsl(baseHex);

  // Secundária: mesmo tom, levemente deslocado e mais escuro (degradê fechado, como na referência)
  const accent2 = hslToHex(h - 10, clamp(s, 55, 100), clamp(l - 9, 28, 65));
  // Fundo do texto sobre o acento: preto se cor clara, branco se escura
  const accentFg = luminance(baseHex) > 0.45 ? "#0B0B0F" : "#FFFFFF";

  return {
    accent: baseHex,
    accent2,
    accentSoft: hslToRgba(h, s, l, 0.35),
    accentFg,
    grad: `linear-gradient(135deg, ${baseHex} 0%, ${accent2} 100%)`,
    line: hslToRgba(h, s, Math.max(l, 60), 0.18),
  };
}

function hslToRgba(h: number, s: number, l: number, a: number): string {
  const hex = hslToHex(h, s, l);
  const r = parseInt(hex.slice(1, 3), 16);
  const g = parseInt(hex.slice(3, 5), 16);
  const b = parseInt(hex.slice(5, 7), 16);
  return `rgba(${r}, ${g}, ${b}, ${a})`;
}

function hexToRgbTriplet(hex: string): string {
  let h = hex.replace("#", "");
  if (h.length === 3) h = h.split("").map((c) => c + c).join("");
  return `${parseInt(h.slice(0, 2), 16)} ${parseInt(h.slice(2, 4), 16)} ${parseInt(h.slice(4, 6), 16)}`;
}

// Aplica a paleta como CSS custom properties no :root
export function applyPalette(p: Palette) {
  const root = document.documentElement.style;
  root.setProperty("--accent", p.accent);
  root.setProperty("--accent-rgb", hexToRgbTriplet(p.accent));
  root.setProperty("--accent-2", p.accent2);
  root.setProperty("--accent-soft", p.accentSoft);
  root.setProperty("--accent-fg", p.accentFg);
  root.setProperty("--grad", p.grad);
  root.setProperty("--line", p.line);
}

export const DEFAULT_ACCENT = "#FF5A1F";

// Presets rápidos oferecidos ao lado do picker livre
export const PRESET_ACCENTS = [
  "#FF5A1F", // laranja (default)
  "#FF4FD8", // magenta neon
  "#8B5CF6", // roxo
  "#4EA8FF", // azul
  "#22D3EE", // ciano
  "#34D399", // verde
  "#F59E0B", // âmbar
  "#FB7185", // rosa coral
  "#A78BFA", // lavanda
];
