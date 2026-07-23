import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { ToggleRow } from "../components/ui/Toggle";
import type { Bridge } from "./types";

export function Info({ bridge }: { bridge: Bridge }) {
  const { settings, set } = bridge;
  return (
    <Card delay={0.1}>
      <CardHeader icon="◉" title="Informações" />
      <CardBody className="space-y-0.5">
        <ToggleRow label="Marcador" checked={settings.ShowMarker} onChange={(v) => set("ShowMarker", v)} />
        <ToggleRow label="Barra de HP" checked={settings.ShowHpBar} onChange={(v) => set("ShowHpBar", v)} />
        <ToggleRow label="Nome" checked={settings.ShowName} onChange={(v) => set("ShowName", v)} />
        <ToggleRow label="Distância" checked={settings.ShowDistance} onChange={(v) => set("ShowDistance", v)} />
        <ToggleRow label="Skeleton" checked={settings.ShowSkeleton} onChange={(v) => set("ShowSkeleton", v)} />
        <ToggleRow label="Box" checked={settings.ShowBox} onChange={(v) => set("ShowBox", v)} />
      </CardBody>
    </Card>
  );
}
