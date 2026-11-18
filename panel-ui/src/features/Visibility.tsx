import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { Icons } from "../components/ui/icons";
import { ToggleRow } from "../components/ui/Toggle";
import type { Bridge } from "./types";

export function Visibility({ bridge }: { bridge: Bridge }) {
  const { settings, set } = bridge;
  return (
    <Card id="visibility" delay={0.05}>
      <CardHeader
        icon={Icons.eye}
        title="Visibilidade" subtitle="Overlay e quais times aparecem"
        summary={`${[settings.ShowOverlay, settings.ShowEnemies, settings.ShowAllies].filter(Boolean).length}/3 ativos`}
      />
      <CardBody className="space-y-0.5">
        <ToggleRow label="Overlay" checked={settings.ShowOverlay} onChange={(v) => set("ShowOverlay", v)} />
        <ToggleRow label="Inimigos" checked={settings.ShowEnemies} onChange={(v) => set("ShowEnemies", v)} />
        <ToggleRow label="Aliados" checked={settings.ShowAllies} onChange={(v) => set("ShowAllies", v)} />
      </CardBody>
    </Card>
  );
}
