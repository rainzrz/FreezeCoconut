import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { Icons } from "../components/ui/icons";
import { ToggleRow } from "../components/ui/Toggle";
import type { Bridge } from "./types";

export function Info({ bridge }: { bridge: Bridge }) {
  const { settings, set } = bridge;
  return (
    <Card id="info" delay={0.1}>
      <CardHeader
        icon={Icons.layers}
        title="Informações" subtitle="O que é desenhado em cada jogador"
        summary={`${[
          settings.ShowMarker, settings.ShowHpBar, settings.ShowArmor, settings.ShowName, settings.ShowWeapon,
          settings.ShowDistance, settings.DistanceFade, settings.ShowSkeleton, settings.ShowBox, settings.ShowBombTimer,
        ].filter(Boolean).length}/10 ativos`}
      />
      <CardBody className="space-y-0.5">
        <ToggleRow label="Marcador" checked={settings.ShowMarker} onChange={(v) => set("ShowMarker", v)} />
        <ToggleRow label="Barra de HP" checked={settings.ShowHpBar} onChange={(v) => set("ShowHpBar", v)} />
        <ToggleRow label="Armadura" checked={settings.ShowArmor} onChange={(v) => set("ShowArmor", v)} />
        <ToggleRow label="Nome" checked={settings.ShowName} onChange={(v) => set("ShowName", v)} />
        <ToggleRow label="Arma" checked={settings.ShowWeapon} onChange={(v) => set("ShowWeapon", v)} />
        <ToggleRow label="Distância" checked={settings.ShowDistance} onChange={(v) => set("ShowDistance", v)} />
        <ToggleRow label="Fade por distância" checked={settings.DistanceFade} onChange={(v) => set("DistanceFade", v)} />
        <ToggleRow label="Skeleton" checked={settings.ShowSkeleton} onChange={(v) => set("ShowSkeleton", v)} />
        <ToggleRow label="Box" checked={settings.ShowBox} onChange={(v) => set("ShowBox", v)} />
        <ToggleRow label="Bomb timer" checked={settings.ShowBombTimer} onChange={(v) => set("ShowBombTimer", v)} />
      </CardBody>
    </Card>
  );
}
