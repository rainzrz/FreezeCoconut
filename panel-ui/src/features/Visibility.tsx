import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { ToggleRow } from "../components/ui/Toggle";
import type { Bridge } from "./types";

export function Visibility({ bridge }: { bridge: Bridge }) {
  const { settings, set } = bridge;
  return (
    <Card delay={0.05}>
      <CardHeader icon="◈" title="Visibilidade" />
      <CardBody className="space-y-0.5">
        <ToggleRow label="Overlay" checked={settings.ShowOverlay} onChange={(v) => set("ShowOverlay", v)} />
        <ToggleRow label="Inimigos" checked={settings.ShowEnemies} onChange={(v) => set("ShowEnemies", v)} />
        <ToggleRow label="Aliados" checked={settings.ShowAllies} onChange={(v) => set("ShowAllies", v)} />
      </CardBody>
    </Card>
  );
}
