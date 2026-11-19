import { AnimatePresence, motion } from "framer-motion";
import { useEffect, useState } from "react";
import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { Dropdown, type MenuItem } from "../components/ui/Dropdown";
import { Icons } from "../components/ui/icons";
import { SliderRow } from "../components/ui/Slider";
import { ToggleRow } from "../components/ui/Toggle";
import { Tooltip } from "../components/ui/Tooltip";
import { cn } from "../lib/cn";
import { holdCodeToVk, mouseButtonToVk, vkToLabel } from "../lib/keys";
import type { Bridge } from "./types";

const MULTI = 5;
const REGIONS: { bit: number; label: string }[] = [
  { bit: 1, label: "Cabeça" },
  { bit: 2, label: "Pescoço" },
  { bit: 4, label: "Peito" },
  { bit: 8, label: "Estômago" },
  { bit: 16, label: "Pélvis" },
];
const KEY_PRESETS = [0x05, 0x06, 0x01, 0x02, 0xa4, 0xa0];

/** Mesma escolha de projeto do AimMath.cs (curva near/far e FOV dinâmico). */
export const AIM_CURVE = { near: 5, far: 40, dynRef: 10 };

export function AimAssist({ bridge }: { bridge: Bridge }) {
  const { settings: s, meta, set } = bridge;
  const L = meta.limits;
  const [regionsOpen, setRegionsOpen] = useState(s.AimHitbox === MULTI);
  const [capturing, setCapturing] = useState(false);

  // Captura da tecla de ativação: teclado ou botão do mouse. ESC cancela.
  useEffect(() => {
    if (!capturing) return;
    const done = (vk: number | null) => {
      if (vk) set("AimKey", vk);
      setCapturing(false);
    };
    // O mouseup do botão capturado não pode chegar ao atalho voltar/avançar do App.
    const swallowUp = (e: MouseEvent) => {
      e.preventDefault();
      e.stopPropagation();
      window.removeEventListener("mouseup", swallowUp, true);
    };
    const onKey = (e: KeyboardEvent) => {
      e.preventDefault();
      e.stopPropagation();
      if (e.key === "Escape") return setCapturing(false);
      done(holdCodeToVk(e.code));
    };
    const onMouse = (e: MouseEvent) => {
      e.preventDefault();
      e.stopPropagation();
      window.addEventListener("mouseup", swallowUp, true);
      done(mouseButtonToVk(e.button));
    };
    const noMenu = (e: Event) => e.preventDefault();
    // Adia um tick: o clique que abriu a captura não pode virar a tecla.
    const t = window.setTimeout(() => {
      window.addEventListener("keydown", onKey, true);
      window.addEventListener("mousedown", onMouse, true);
      window.addEventListener("contextmenu", noMenu, true);
    }, 0);
    return () => {
      window.clearTimeout(t);
      window.removeEventListener("keydown", onKey, true);
      window.removeEventListener("mousedown", onMouse, true);
      window.removeEventListener("contextmenu", noMenu, true);
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [capturing]);

  const keyItems: MenuItem[] = [
    { kind: "heading", label: "Tecla de ativação (segurar)" },
    ...KEY_PRESETS.map((vk) => ({ label: vkToLabel(vk), checked: s.AimKey === vk, onSelect: () => set("AimKey", vk) })),
    { kind: "separator" },
    { label: "Capturar outra tecla…", icon: Icons.keyboard, onSelect: () => setCapturing(true) },
  ];

  const hitboxItems: MenuItem[] = meta.aimHitboxNames.map((name, i) => ({
    label: name,
    checked: s.AimHitbox === i,
    onSelect: () => {
      set("AimHitbox", i);
      if (i === MULTI) setRegionsOpen(true);
    },
  }));

  const toggleRegion = (bit: number) => {
    const next = s.AimHitboxMask ^ bit;
    if (next === 0) return; // pelo menos uma região
    set("AimHitboxMask", next);
    if (s.AimHitbox !== MULTI) set("AimHitbox", MULTI);
  };

  const off = !s.AimEnabled;

  return (
    <Card id="aim" delay={0.05}>
      <CardHeader
        icon={Icons.target}
        title="Mira assistida"
        subtitle="Targeting: alvo, FOV e suavização"
        summary={s.AimEnabled ? `ON · ${vkToLabel(s.AimKey)}` : "OFF"}
      />
      <CardBody className="space-y-1 px-3">
        <div className="flex items-center gap-1">
          <div className="min-w-0 flex-1">
            <ToggleRow label="Ativar mira assistida" checked={s.AimEnabled} onChange={(v) => set("AimEnabled", v)} />
          </div>
          <Dropdown label="Tecla de ativação" trigger={Icons.more} items={keyItems} />
        </div>

        <div className={cn("space-y-1 transition-opacity", off && "opacity-50")}>
          {/* Tecla */}
          <div className="flex items-center justify-between rounded-xl px-3 py-2">
            <span className="text-[13.5px] text-txt-hi">Tecla (segurar)</span>
            <Tooltip label="Clique e aperte uma tecla ou botão do mouse (ESC cancela)">
              <button
                type="button"
                onClick={() => setCapturing((c) => !c)}
                className={cn(
                  "min-w-[96px] rounded-lg border px-3 py-1.5 font-mono text-[12px] transition-colors",
                  capturing ? "animate-pulse border-accent bg-accent/15 text-accent" : "border-border bg-fg/5 text-txt-hi hover:border-accent/60",
                )}
              >
                {capturing ? "Aperte…" : vkToLabel(s.AimKey)}
              </button>
            </Tooltip>
          </div>

          {/* Hitbox */}
          <div className="flex items-center justify-between gap-3 rounded-xl px-3 py-2">
            <span className="text-[13.5px] text-txt-hi">Onde mirar</span>
            <Dropdown
              label="Onde mirar (hitbox)"
              items={hitboxItems}
              trigger={
                <span className="flex items-center gap-2 rounded-lg border border-border bg-fg/5 px-3 py-1.5 text-[12.5px] text-txt-hi">
                  {meta.aimHitboxNames[s.AimHitbox] ?? "—"}
                  <span className="rotate-90 text-txt-lo">{Icons.chevronRight}</span>
                </span>
              }
            />
          </div>

          <div className="px-2">
            <button
              type="button"
              aria-expanded={regionsOpen}
              onClick={() => setRegionsOpen((o) => !o)}
              className={cn(
                "w-full rounded-xl border px-3 py-2 text-[12.5px] font-medium transition-colors",
                s.AimHitbox === MULTI ? "border-accent/50 bg-accent/10 text-accent" : "border-border bg-fg/5 text-txt-mid hover:text-txt-hi",
              )}
            >
              Multi-hitbox (regiões)
            </button>
            <AnimatePresence initial={false}>
              {regionsOpen && (
                <motion.div
                  initial={{ height: 0, opacity: 0 }}
                  animate={{ height: "auto", opacity: 1 }}
                  exit={{ height: 0, opacity: 0 }}
                  className="overflow-hidden"
                >
                  <div className="flex flex-wrap gap-1.5 pt-2" role="group" aria-label="Regiões do multi-hitbox">
                    {REGIONS.map((r) => {
                      const on = (s.AimHitboxMask & r.bit) !== 0;
                      return (
                        <button
                          key={r.bit}
                          type="button"
                          aria-pressed={on}
                          onClick={() => toggleRegion(r.bit)}
                          className={cn(
                            "rounded-full border px-3 py-1 text-[12px] transition-colors",
                            on ? "border-accent bg-accent/15 text-accent" : "border-border text-txt-mid hover:text-txt-hi",
                          )}
                        >
                          {r.label}
                        </button>
                      );
                    })}
                  </div>
                  <p className="pt-2 text-caption text-txt-lo">No modo multi, mira na região marcada mais perto da sua mira.</p>
                </motion.div>
              )}
            </AnimatePresence>
          </div>

          <div className="space-y-1 px-2 pt-1">
            <SliderRow
              label="Raio de abertura (FOV)"
              value={s.AimFov}
              min={L.AimFovMin}
              max={L.AimFovMax}
              step={0.1}
              format={(v) => `${v.toFixed(1)}°`}
              onChange={(v) => set("AimFov", v)}
            />
            <SliderRow
              label="Suavização (puxada)"
              value={s.AimSmooth}
              min={L.AimSmoothMin}
              max={L.AimSmoothMax}
              step={0.005}
              format={(v) => (v === 0 ? "instantânea" : `${v.toFixed(3)} s`)}
              onChange={(v) => set("AimSmooth", v)}
            />
          </div>

          <ToggleRow label="FOV dinâmico por distância" checked={s.AimDynamicFov} onChange={(v) => set("AimDynamicFov", v)} />
          <ToggleRow label="Curva FOV perto/longe" checked={s.AimFovCurve} onChange={(v) => set("AimFovCurve", v)} />
          <AnimatePresence initial={false}>
            {s.AimFovCurve && (
              <motion.div
                initial={{ height: 0, opacity: 0 }}
                animate={{ height: "auto", opacity: 1 }}
                exit={{ height: 0, opacity: 0 }}
                className="overflow-hidden px-2"
              >
                <SliderRow
                  label={`FOV perto (≤ ${AIM_CURVE.near} m)`}
                  value={s.AimFovNear}
                  min={L.AimFovMin}
                  max={L.AimFovMax}
                  step={0.1}
                  format={(v) => `${v.toFixed(1)}°`}
                  onChange={(v) => set("AimFovNear", v)}
                />
                <SliderRow
                  label={`FOV longe (≥ ${AIM_CURVE.far} m)`}
                  value={s.AimFovFar}
                  min={L.AimFovMin}
                  max={L.AimFovMax}
                  step={0.1}
                  format={(v) => `${v.toFixed(1)}°`}
                  onChange={(v) => set("AimFovFar", v)}
                />
              </motion.div>
            )}
          </AnimatePresence>
          <ToggleRow label="Círculo de FOV na tela" checked={s.AimDrawFov} onChange={(v) => set("AimDrawFov", v)} />
          <ToggleRow label="Grudar no alvo (sticky)" checked={s.AimSticky} onChange={(v) => set("AimSticky", v)} />
          <ToggleRow label="Apenas alvos visíveis" checked={s.AimVisibleOnly} onChange={(v) => set("AimVisibleOnly", v)} />

          <div className="px-2 pb-1">
            <SliderRow
              label="Sensibilidade do CS2"
              value={s.AimSensitivity}
              min={L.AimSensMin}
              max={L.AimSensMax}
              step={0.01}
              format={(v) => v.toFixed(2)}
              onChange={(v) => set("AimSensitivity", v)}
            />
          </div>
        </div>
      </CardBody>
    </Card>
  );
}

/** Raio do círculo em px numa tela 16:9 com o FOV padrão do CS2 (90° em 4:3 → 106,26° horizontal). */
function radiusPx(fovDeg: number, screenW: number) {
  const halfH = (106.26 / 2) * (Math.PI / 180);
  return (screenW / 2) * (Math.tan((fovDeg * Math.PI) / 180) / Math.tan(halfH));
}

function effectiveFov(s: Bridge["settings"], distM: number) {
  if (s.AimFovCurve) {
    const t = Math.min(1, Math.max(0, (distM - AIM_CURVE.near) / (AIM_CURVE.far - AIM_CURVE.near)));
    return s.AimFovNear + (s.AimFovFar - s.AimFovNear) * t;
  }
  if (s.AimDynamicFov) return s.AimFov * Math.min(3, Math.max(0.5, AIM_CURVE.dynRef / Math.max(distM, 0.5)));
  return s.AimFov;
}

export function AimFovCard({ bridge }: { bridge: Bridge }) {
  const s = bridge.settings;
  const W = 1920;
  const H = 1080;
  const dists = [5, 15, 40];
  const rows = dists.map((d) => ({ d, fov: effectiveFov(s, d), r: radiusPx(effectiveFov(s, d), W) }));
  // Recorte central 16:9 com zoom automático: o maior círculo ocupa ~70% da altura.
  const rMax = Math.max(...rows.map((r) => r.r), 1);
  const cropW = Math.min(W, Math.max(160, ((rMax * 2) / 0.7) * (16 / 9)));
  const cropH = cropW * (9 / 16);
  const zoom = W / cropW;

  return (
    <Card id="aimfov" delay={0.1}>
      <CardHeader icon={Icons.radar} title="Prévia do FOV" subtitle="Tamanho do círculo numa tela 1920×1080" />
      <CardBody className="space-y-4 px-5 pb-5">
        <div className="relative mx-auto aspect-video w-full max-w-[360px] overflow-hidden rounded-xl border border-border bg-[#0b0d12]">
          <svg viewBox={`${-cropW / 2} ${-cropH / 2} ${cropW} ${cropH}`} className="h-full w-full" aria-label="Círculo de FOV por distância">
            <g stroke="#fff" strokeOpacity={0.6} strokeWidth={cropW / 360}>
              <line x1={-cropW / 60} x2={cropW / 60} y1={0} y2={0} />
              <line y1={-cropW / 60} y2={cropW / 60} x1={0} x2={0} />
            </g>
            {rows.map((row, i) => (
              <g key={row.d}>
                <circle
                  r={Math.max(0.5, row.r)}
                  fill="none"
                  strokeWidth={cropW / 220}
                  strokeOpacity={1 - i * 0.28}
                  strokeDasharray={i === 0 ? undefined : `${cropW / 90} ${cropW / 90}`}
                  style={{ stroke: "rgb(var(--accent-rgb))" }}
                />
              </g>
            ))}
          </svg>
          <span className="absolute bottom-1.5 right-2 font-mono text-[10px] text-white/60">zoom {zoom.toFixed(1)}×</span>
        </div>
        <table className="w-full text-[12.5px]">
          <thead>
            <tr className="text-left text-label uppercase text-txt-lo">
              <th className="pb-1 font-semibold">Distância</th>
              <th className="pb-1 font-semibold">FOV</th>
              <th className="pb-1 text-right font-semibold">Raio</th>
            </tr>
          </thead>
          <tbody className="font-mono text-txt-hi">
            {rows.map((row) => (
              <tr key={row.d} className="border-t border-border">
                <td className="py-1.5">{row.d} m</td>
                <td>{row.fov.toFixed(2)}°</td>
                <td className="text-right">{Math.round(row.r)} px</td>
              </tr>
            ))}
          </tbody>
        </table>
        <p className="text-caption leading-relaxed text-txt-lo">
          Estimativa com o FOV padrão do CS2. No jogo o círculo é calculado pela matriz de visão real, então segue a resolução e o zoom da arma.
        </p>
      </CardBody>
    </Card>
  );
}
