// Réplica 2D do EspScene.cs (FreezeCoconut/Rendering/EspScene.cs).
// Mesmas fórmulas, tamanhos em pixels, cores e ordem de desenho, para que o
// preview mostre exatamente o que o overlay Direct2D desenha. Qualquer mudança
// no EspScene deve ser espelhada aqui.

import type { Settings } from "../../bridge/useBridge";

export interface Rgb { r: number; g: number; b: number }
export interface Rgba extends Rgb { a: number }
export interface Pt { x: number; y: number }

/** Índices de bone usados pelo EntityReader.BoneIndex (CS2). */
export const BoneIndex = {
  Head: 6, Neck: 5, SpineTop: 4, SpineMid: 2, Pelvis: 0,
  ShoulderL: 8, ElbowL: 9, HandL: 10,
  ShoulderR: 13, ElbowR: 14, HandR: 15,
  HipL: 25, KneeL: 26, FootL: 27,
  HipR: 22, KneeR: 23, FootR: 24,
} as const;

/** Pares desenhados pelo EspScene.DrawSkeleton, na mesma ordem. */
export const SKELETON_LINKS: ReadonlyArray<readonly [number, number]> = [
  [BoneIndex.Head, BoneIndex.Neck],
  [BoneIndex.Neck, BoneIndex.SpineTop],
  [BoneIndex.SpineTop, BoneIndex.SpineMid],
  [BoneIndex.SpineMid, BoneIndex.Pelvis],
  [BoneIndex.SpineTop, BoneIndex.ShoulderL],
  [BoneIndex.ShoulderL, BoneIndex.ElbowL],
  [BoneIndex.ElbowL, BoneIndex.HandL],
  [BoneIndex.SpineTop, BoneIndex.ShoulderR],
  [BoneIndex.ShoulderR, BoneIndex.ElbowR],
  [BoneIndex.ElbowR, BoneIndex.HandR],
  [BoneIndex.Pelvis, BoneIndex.HipL],
  [BoneIndex.HipL, BoneIndex.KneeL],
  [BoneIndex.KneeL, BoneIndex.FootL],
  [BoneIndex.Pelvis, BoneIndex.HipR],
  [BoneIndex.HipR, BoneIndex.KneeR],
  [BoneIndex.KneeR, BoneIndex.FootR],
];

/** Constantes do lado C# que o preview precisa reproduzir. */
export const GAME = {
  UnitsPerMeter: 39.37,  // EspScene: dist = |Δ| / 39.37
  HeadOffsetZ: 72,       // EntityReader.HEAD_OFFSET_Z (HeadPos = origin + 72)
  BoxHeadPad: 12,        // EspScene.DrawBox: topo = HeadPos.Z + 12
  BoxAspect: 0.42,       // EspScene.DrawBox: largura = altura * 0.42
  FontPx: 11,            // D2DResources.TextFormat: Consolas 11
} as const;

export const clamp = (v: number, lo: number, hi: number) => Math.min(hi, Math.max(lo, v));

/** EspScene: fade = 1 - t*0.75, t = dist/VisDistMax (mínimo 25%). */
export function distanceFade(distM: number, enabled: boolean, visDistMax: number): number {
  if (!enabled || visDistMax <= 0) return 1;
  const t = clamp(distM / visDistMax, 0, 1);
  return 1 - t * 0.75;
}

/** EspScene: inRange = dist >= VisDistMin && dist <= VisDistMax. */
export function inVisibleRange(distM: number, visDistMin: number, visDistMax: number): boolean {
  return distM >= visDistMin && distM <= visDistMax;
}

/** Gradiente verde→amarelo→vermelho da barra de HP (EspScene.DrawPlayer). */
export function hpColor(health: number): Rgb {
  const p = clamp(health / 100, 0, 1);
  const r = p < 0.5 ? 1 : 1 - (p - 0.5) * 2;
  const g = p > 0.5 ? 1 : p * 2;
  return { r, g, b: 0.1 };
}

/** EspScene.DrawBox: retângulo a partir dos pés e do topo projetados. */
export function boxRect(feet: Pt, top: Pt): { left: number; top: number; right: number; bottom: number; width: number; height: number } | null {
  const height = Math.abs(feet.y - top.y);
  if (height < 2) return null;
  const width = height * GAME.BoxAspect;
  const t = Math.min(top.y, feet.y);
  const cx = (top.x + feet.x) / 2;
  return { left: cx - width / 2, top: t, right: cx + width / 2, bottom: t + height, width, height };
}

const css = (c: Rgba) =>
  `rgba(${Math.round(c.r * 255)},${Math.round(c.g * 255)},${Math.round(c.b * 255)},${clamp(c.a, 0, 1)})`;
const withA = (c: Rgb, a: number): Rgba => ({ r: c.r, g: c.g, b: c.b, a });
const BLACK: Rgb = { r: 0, g: 0, b: 0 };

function line(ctx: CanvasRenderingContext2D, a: Pt, b: Pt, color: Rgba, w: number) {
  ctx.strokeStyle = css(color);
  ctx.lineWidth = w;
  ctx.beginPath();
  ctx.moveTo(a.x, a.y);
  ctx.lineTo(b.x, b.y);
  ctx.stroke();
}
function fillRect(ctx: CanvasRenderingContext2D, l: number, t: number, r: number, b: number, c: Rgba) {
  ctx.fillStyle = css(c);
  ctx.fillRect(l, t, r - l, b - t);
}
function strokeRect(ctx: CanvasRenderingContext2D, l: number, t: number, r: number, b: number, c: Rgba, w: number) {
  ctx.strokeStyle = css(c);
  ctx.lineWidth = w;
  ctx.strokeRect(l, t, r - l, b - t);
}
/** DrawText com TextAlignment.Leading + ParagraphAlignment.Center. */
function text(ctx: CanvasRenderingContext2D, s: string, l: number, t: number, b: number, c: Rgba) {
  ctx.fillStyle = css(c);
  ctx.font = `${GAME.FontPx}px Consolas, "Cascadia Mono", monospace`;
  ctx.textAlign = "left";
  ctx.textBaseline = "middle";
  ctx.fillText(s, l, (t + b) / 2);
}

export interface PreviewPlayer {
  name: string;
  weapon: string;
  health: number;
  armor: number;
  distM: number;
  isEnemy: boolean;
}

/** Pontos já projetados em pixels CSS; null = atrás da câmera (WorldToScreen falhou). */
export interface Projected {
  head: Pt | null;      // HeadPos (origin + 72)
  feet: Pt | null;      // Origin
  boxTop: Pt | null;    // (origin.xy, HeadPos.Z + 12)
  bones: (Pt | null)[]; // indexado por BoneIndex
}

export type Preset = { r: number; g: number; b: number };

/** Mesmo fluxo de EspScene.Draw para um único jogador. */
export function drawEsp(
  ctx: CanvasRenderingContext2D,
  s: Settings,
  presets: Preset[],
  p: PreviewPlayer,
  proj: Projected,
): void {
  const preset = (i: number) => presets[clamp(i, 0, presets.length - 1)] ?? { r: 1, g: 1, b: 1 };
  const fade = distanceFade(p.distM, s.DistanceFade, s.VisDistMax);
  const fadeC = (c: Rgba): Rgba => (fade >= 0.999 ? c : { ...c, a: c.a * fade });

  const teamColor = withA(preset(p.isEnemy ? s.EnemyColorIndex : s.AllyColorIndex), s.Opacity);
  const boxColor = withA(preset(s.BoxColorIndex), s.Opacity);
  const skelColor = withA(preset(s.SkeletonColorIndex), s.Opacity);

  if (s.ShowBox) drawBox(ctx, proj, fadeC(boxColor), s.BoxStyle);
  if (s.ShowMarker && proj.head) drawPlayer(ctx, proj.head, fadeC(teamColor), s, p, fade);
  if (s.ShowSkeleton) drawSkeleton(ctx, proj.bones, fadeC(skelColor));
}

function drawBox(ctx: CanvasRenderingContext2D, proj: Projected, color: Rgba, style: number) {
  if (!proj.feet || !proj.boxTop) return;
  const r = boxRect(proj.feet, proj.boxTop);
  if (!r) return;
  const outline = withA(BLACK, 0.85);

  switch (style) {
    case 1: // Filled
      fillRect(ctx, r.left, r.top, r.right, r.bottom, { ...color, a: 0.22 });
      strokeRect(ctx, r.left, r.top, r.right, r.bottom, outline, 2.5);
      strokeRect(ctx, r.left, r.top, r.right, r.bottom, color, 1.2);
      break;
    case 2: { // Corners
      const len = Math.max(r.width * 0.28, 4);
      corners(ctx, r.left, r.top, r.right, r.bottom, len, outline, 3);
      corners(ctx, r.left, r.top, r.right, r.bottom, len, color, 1.4);
      break;
    }
    default: // Outline
      strokeRect(ctx, r.left, r.top, r.right, r.bottom, outline, 2.5);
      strokeRect(ctx, r.left, r.top, r.right, r.bottom, color, 1.2);
  }
}

function corners(ctx: CanvasRenderingContext2D, l: number, t: number, r: number, b: number, len: number, c: Rgba, w: number) {
  line(ctx, { x: l, y: t }, { x: l + len, y: t }, c, w);
  line(ctx, { x: l, y: t }, { x: l, y: t + len }, c, w);
  line(ctx, { x: r, y: t }, { x: r - len, y: t }, c, w);
  line(ctx, { x: r, y: t }, { x: r, y: t + len }, c, w);
  line(ctx, { x: l, y: b }, { x: l + len, y: b }, c, w);
  line(ctx, { x: l, y: b }, { x: l, y: b - len }, c, w);
  line(ctx, { x: r, y: b }, { x: r - len, y: b }, c, w);
  line(ctx, { x: r, y: b }, { x: r, y: b - len }, c, w);
}

function drawMarker(ctx: CanvasRenderingContext2D, pos: Pt, color: Rgba, radius: number, type: number, outline: Rgba) {
  switch (type) {
    case 1: { // Cross
      const cr = radius * 0.9;
      const thick = Math.max(radius * 0.35, 1.5);
      line(ctx, { x: pos.x - cr, y: pos.y }, { x: pos.x + cr, y: pos.y }, outline, thick + 1.5);
      line(ctx, { x: pos.x, y: pos.y - cr }, { x: pos.x, y: pos.y + cr }, outline, thick + 1.5);
      line(ctx, { x: pos.x - cr, y: pos.y }, { x: pos.x + cr, y: pos.y }, color, thick);
      line(ctx, { x: pos.x, y: pos.y - cr }, { x: pos.x, y: pos.y + cr }, color, thick);
      break;
    }
    case 2: { // Diamond
      ctx.beginPath();
      ctx.moveTo(pos.x, pos.y - radius);
      ctx.lineTo(pos.x + radius, pos.y);
      ctx.lineTo(pos.x, pos.y + radius);
      ctx.lineTo(pos.x - radius, pos.y);
      ctx.closePath();
      ctx.fillStyle = css(color);
      ctx.fill();
      ctx.strokeStyle = css(outline);
      ctx.lineWidth = 1.2;
      ctx.stroke();
      break;
    }
    case 3: { // Square
      const sr = radius * 0.8;
      fillRect(ctx, pos.x - sr, pos.y - sr, pos.x + sr, pos.y + sr, color);
      strokeRect(ctx, pos.x - sr, pos.y - sr, pos.x + sr, pos.y + sr, outline, 1.2);
      break;
    }
    default: { // Circle
      ctx.beginPath();
      ctx.arc(pos.x, pos.y, radius, 0, Math.PI * 2);
      ctx.fillStyle = css(color);
      ctx.fill();
      ctx.strokeStyle = css(outline);
      ctx.lineWidth = 1.2;
      ctx.stroke();
    }
  }
}

function drawPlayer(ctx: CanvasRenderingContext2D, sp: Pt, color: Rgba, s: Settings, p: PreviewPlayer, fade: number) {
  const a = s.Opacity * fade;
  const white: Rgb = { r: 1, g: 1, b: 1 };

  drawMarker(ctx, sp, color, s.DotRadius, s.Marker, withA(BLACK, 0.8 * fade));

  let infoY = sp.y + s.DotRadius + 4;
  const barW = Math.max(s.DotRadius * 4, 30);
  const barX = sp.x - barW / 2;

  if (s.ShowHpBar && p.health > 0) {
    const barH = 4;
    fillRect(ctx, barX, infoY, barX + barW, infoY + barH, withA(BLACK, 0.6 * fade));
    const pct = clamp(p.health / 100, 0, 1);
    fillRect(ctx, barX, infoY, barX + barW * pct, infoY + barH, withA(hpColor(p.health), a));
    strokeRect(ctx, barX, infoY, barX + barW, infoY + barH, withA(BLACK, 0.4 * fade), 0.8);
    text(ctx, String(p.health), barX + barW + 3, infoY - 6, infoY + barH + 6, withA(white, a));
    infoY += barH + 2;
  }

  if (s.ShowArmor && p.armor > 0) {
    const barH = 3;
    fillRect(ctx, barX, infoY, barX + barW, infoY + barH, withA(BLACK, 0.6 * fade));
    const pct = clamp(p.armor / 100, 0, 1);
    fillRect(ctx, barX, infoY, barX + barW * pct, infoY + barH, { r: 0.3, g: 0.6, b: 1, a });
    infoY += barH + 2;
  }

  if (s.ShowName && p.name) {
    text(ctx, p.name, sp.x - 60, infoY, infoY + 14, withA(white, a));
    infoY += 14;
  }

  if (s.ShowWeapon && p.weapon) {
    text(ctx, p.weapon, sp.x - 60, infoY, infoY + 14, { r: 0.85, g: 0.85, b: 0.55, a });
    infoY += 14;
  }

  if (s.ShowDistance && p.distM > 0) {
    text(ctx, `${p.distM.toFixed(0)}m`, sp.x - 30, infoY, infoY + 14, { r: 0.7, g: 0.7, b: 0.7, a: a * 0.9 });
  }
}

function drawSkeleton(ctx: CanvasRenderingContext2D, bones: (Pt | null)[], color: Rgba) {
  for (const [ia, ib] of SKELETON_LINKS) {
    const a = bones[ia];
    const b = bones[ib];
    if (!a || !b) continue;
    line(ctx, a, b, color, 1.2);
  }
}
