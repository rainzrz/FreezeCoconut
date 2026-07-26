import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { SegmentedControl } from "../components/ui/SegmentedControl";
import { SliderRow } from "../components/ui/Slider";
import { cn } from "../lib/cn";
import type { Bridge } from "./types";

export function Appearance({ bridge }: { bridge: Bridge }) {
  const { settings, meta, set } = bridge;
  const L = meta.limits;

  return (
    <Card delay={0.15}>
      <CardHeader icon="✦" title="Aparência" />
      <CardBody className="space-y-4 px-5">
        <div>
          <label className="mb-2 block text-[10.5px] font-semibold uppercase tracking-wide text-txt-mid">
            Marcador
          </label>
          <SegmentedControl
            options={meta.markerNames}
            value={settings.Marker}
            onChange={(i) => set("Marker", i)}
          />
        </div>

        <SliderRow
          label="Tamanho"
          value={settings.DotRadius}
          min={L.DotRadiusMin}
          max={L.DotRadiusMax}
          format={(v) => `${Math.round(v)}px`}
          onChange={(v) => set("DotRadius", v)}
        />
        <SliderRow
          label="Opacidade"
          value={settings.Opacity}
          min={L.OpacityMin}
          max={L.OpacityMax}
          step={0.01}
          format={(v) => `${Math.round(v * 100)}%`}
          onChange={(v) => set("Opacity", v)}
        />
        <SliderRow
          label="Distância máx"
          value={settings.VisDistMax}
          min={L.VisDistAbsMin}
          max={L.VisDistAbsMax}
          format={(v) => `${Math.round(v)}m`}
          onChange={(v) => set("VisDistMax", v)}
        />

        <div>
          <label className="mb-2 block text-[10.5px] font-semibold uppercase tracking-wide text-txt-mid">
            Cor dos inimigos
          </label>
          <div className="flex flex-wrap gap-2">
            {meta.colorPresets.map((c, i) => (
              <Swatch
                key={c.name}
                c={c}
                active={settings.EnemyColorIndex === i}
                onClick={() => set("EnemyColorIndex", i)}
              />
            ))}
          </div>
        </div>

        {/* ── Box (só quando ativo) ── */}
        {settings.ShowBox && (
          <>
            <div>
              <label className="mb-2 block text-[10.5px] font-semibold uppercase tracking-wide text-txt-mid">
                Estilo do box
              </label>
              <SegmentedControl
                options={meta.boxStyleNames}
                value={settings.BoxStyle}
                onChange={(i) => set("BoxStyle", i)}
              />
            </div>
            <div>
              <label className="mb-2 block text-[10.5px] font-semibold uppercase tracking-wide text-txt-mid">
                Cor do box
              </label>
              <div className="flex flex-wrap gap-2">
                {meta.colorPresets.map((c, i) => (
                  <Swatch
                    key={c.name}
                    c={c}
                    active={settings.BoxColorIndex === i}
                    onClick={() => set("BoxColorIndex", i)}
                  />
                ))}
              </div>
            </div>
          </>
        )}
      </CardBody>
    </Card>
  );
}

function Swatch({
  c,
  active,
  onClick,
}: {
  c: { name: string; r: number; g: number; b: number };
  active: boolean;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      title={c.name}
      onClick={onClick}
      className={cn(
        "h-7 w-7 rounded-lg border-2 transition-transform hover:scale-110",
        active ? "border-white shadow-[0_0_0_3px_rgba(255,255,255,0.15)]" : "border-transparent",
      )}
      style={{ background: `rgb(${c.r * 255},${c.g * 255},${c.b * 255})` }}
    />
  );
}
