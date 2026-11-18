import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { Icons } from "../components/ui/icons";
import { ToggleRow } from "../components/ui/Toggle";
import { SliderRow } from "../components/ui/Slider";
import type { Bridge } from "./types";

export function Radar({ bridge }: { bridge: Bridge }) {
  const { settings, meta, set } = bridge;
  const L = meta.limits;

  return (
    <Card id="radar" delay={0.2}>
      <CardHeader icon={Icons.radar} title="Radar 2D" subtitle="Minimapa no canto da tela" summary={settings.ShowRadar ? "ON" : "OFF"} />
      <CardBody className="space-y-1 px-3">
        <ToggleRow label="Mostrar radar" checked={settings.ShowRadar} onChange={(v) => set("ShowRadar", v)} />
        {settings.ShowRadar && (
          <div className="space-y-2 px-2 pt-1">
            <SliderRow
              label="Tamanho"
              value={settings.RadarSize}
              min={L.RadarSizeMin}
              max={L.RadarSizeMax}
              format={(v) => `${Math.round(v)}px`}
              onChange={(v) => set("RadarSize", v)}
            />
            <SliderRow
              label="Zoom"
              value={settings.RadarScale}
              min={L.RadarScaleMin}
              max={L.RadarScaleMax}
              step={0.5}
              format={(v) => `${v.toFixed(1)}u/px`}
              onChange={(v) => set("RadarScale", v)}
            />
          </div>
        )}
      </CardBody>
    </Card>
  );
}
