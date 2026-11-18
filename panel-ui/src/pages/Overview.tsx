import { motion } from "framer-motion";
import { Dropdown } from "../components/ui/Dropdown";
import { Icons } from "../components/ui/icons";
import { useToast } from "../components/ui/Toast";
import { PlayerPreview } from "../features/preview/PlayerPreview";
import { cn } from "../lib/cn";
import { espActiveCount } from "../layout/Sidebar";
import { useNav } from "../nav/NavProvider";
import type { Settings } from "../bridge/useBridge";
import type { Bridge } from "../features/types";
import { ActivityTable, GhostButton, PageHeader, StatCard } from "./parts";

type ToggleKey = keyof Pick<
  Settings,
  "ShowMarker" | "ShowHpBar" | "ShowArmor" | "ShowName" | "ShowWeapon" | "ShowDistance" | "ShowSkeleton" | "ShowBox" | "ShowBombTimer" | "DistanceFade"
>;

const TILES: { key: ToggleKey; code: string; label: string; desc: string }[] = [
  { key: "ShowMarker", code: "MK", label: "Marcador", desc: "Ponto acima da cabeça" },
  { key: "ShowHpBar", code: "HP", label: "Barra de HP", desc: "Vida com gradiente" },
  { key: "ShowSkeleton", code: "SK", label: "Skeleton", desc: "Esqueleto pelos bones" },
  { key: "ShowBox", code: "BX", label: "Box", desc: "Contorno 2D do jogador" },
  { key: "ShowArmor", code: "AR", label: "Armadura", desc: "Barra azul sob o HP" },
  { key: "ShowWeapon", code: "WP", label: "Arma", desc: "Nome da arma ativa" },
  { key: "ShowName", code: "NM", label: "Nome", desc: "Nick do jogador" },
  { key: "ShowDistance", code: "DS", label: "Distância", desc: "Metros até o alvo" },
  { key: "DistanceFade", code: "FD", label: "Fade", desc: "Some com a distância" },
  { key: "ShowBombTimer", code: "C4", label: "Bomb timer", desc: "Tempo da C4 plantada" },
];

export function Overview({ bridge }: { bridge: Bridge }) {
  const { settings, set, profiles, applyProfile, meta } = bridge;
  const { go } = useNav();
  const { toast } = useToast();
  const active = espActiveCount(settings);
  const hotkeysOn = settings.hotkeys.filter((h) => h.enabled).length;
  const teams = [settings.ShowEnemies && "inimigos", settings.ShowAllies && "aliados"].filter(Boolean).join(" e ") || "nenhum time";

  return (
    <>
      <PageHeader
        title="Visão geral"
        subtitle="Resumo do overlay, do ESP e da atividade recente"
        actions={
          <>
            <Dropdown
              label="Aplicar perfil"
              align="end"
              trigger={
                <span className="inline-flex h-9 items-center gap-2 rounded-xl border border-border bg-surface px-3.5 text-[13px] text-txt-hi">
                  {Icons.bookmark} Perfil <span className="text-txt-lo">▾</span>
                </span>
              }
              items={
                profiles.length
                  ? profiles.map((p) => ({ label: p, onSelect: () => { applyProfile(p); toast(`Perfil "${p}" aplicado`); } }))
                  : [{ label: "Nenhum perfil salvo — criar…", onSelect: () => go("profiles", "profiles") }]
              }
            />
            <GhostButton onClick={() => go("esp")} icon={Icons.eye}>Configurar ESP</GhostButton>
          </>
        }
      />

      {/* KPIs */}
      <div className="grid gap-4 sm:grid-cols-2 md:grid-cols-3">
        <StatCard
          highlight
          icon={Icons.power}
          title="Overlay"
          subtitle="Desenho sobre a janela do CS2"
          value={settings.ShowOverlay ? "Ativo" : "Desligado"}
          delta={{ text: `Mostrando ${teams}`, tone: "muted" }}
          link={{ label: settings.ShowOverlay ? "Desligar (F5)" : "Ligar (F5)", onClick: () => set("ShowOverlay", !settings.ShowOverlay) }}
        />
        <StatCard
          icon={Icons.eye}
          title="Recursos do ESP"
          subtitle="Informações desenhadas por jogador"
          value={<>{active}<span className="text-[18px] font-semibold text-txt-lo">/10</span></>}
          delta={{ text: `${meta.markerNames[settings.Marker] ?? "?"} · ${Math.round(settings.DotRadius)}px · ${Math.round(settings.Opacity * 100)}%`, tone: "muted" }}
          link={{ label: "Ajustar ESP", onClick: () => go("esp") }}
        />
        <StatCard
          icon={Icons.keyboard}
          title="Hotkeys"
          subtitle="Teclas globais, com o CS2 em foco"
          value={hotkeysOn}
          delta={{ text: `${settings.hotkeys.length} configurada(s) · ${profiles.length} perfil(is)`, tone: "muted" }}
          link={{ label: "Gerenciar", onClick: () => go("hotkeys") }}
        />
      </div>

      {/* Recursos + Preview */}
      <div className="mt-4 grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_minmax(0,1.15fr)]">
        <div className="rounded-2xl border border-border bg-surface p-5 shadow-card">
          <div className="mb-4 flex items-start justify-between gap-3">
            <div>
              <h3 className="text-[17px] font-semibold text-txt-hi">Recursos do ESP</h3>
              <p className="text-caption text-txt-lo">Clique para ligar ou desligar · {active} de 10 ativos</p>
            </div>
            <button
              type="button"
              onClick={() => go("esp", "appearance")}
              className="inline-flex h-8 shrink-0 items-center gap-1.5 rounded-full grad-accent px-3.5 text-[12.5px] font-semibold text-[color:var(--accent-fg)] hover:shadow-glow"
            >
              {Icons.sparkles} Aparência
            </button>
          </div>
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            {TILES.map((t, i) => {
              const on = settings[t.key];
              return (
                <motion.button
                  key={t.key}
                  type="button"
                  aria-pressed={on}
                  onClick={() => set(t.key, !on)}
                  initial={{ opacity: 0, y: 6 }}
                  animate={{ opacity: 1, y: 0 }}
                  transition={{ delay: 0.02 * i, duration: 0.2 }}
                  whileHover={{ y: -2 }}
                  className={cn(
                    "rounded-xl border p-3.5 text-left transition-colors duration-150",
                    on ? "border-accent/40 bg-accent/[0.06]" : "border-border bg-surface2 hover:border-fg/15",
                  )}
                >
                  <div className="flex items-center gap-2">
                    <span className="rounded-md bg-fg/[0.06] px-1.5 py-0.5 font-mono text-[10.5px] font-bold text-txt-mid">{t.code}</span>
                    <span className="truncate text-[13.5px] font-medium text-txt-hi">{t.label}</span>
                  </div>
                  <div className={cn("mt-2 text-[20px] font-bold leading-none", on ? "text-txt-hi" : "text-txt-lo")}>{on ? "ON" : "OFF"}</div>
                  <div className="mt-1.5 flex items-center justify-between gap-2">
                    <span className="truncate text-[11.5px] text-txt-lo">{t.desc}</span>
                    <span className={cn("shrink-0 text-[11.5px] font-semibold", on ? "text-accent" : "text-txt-lo")}>{on ? "Ativo" : "Inativo"}</span>
                  </div>
                </motion.button>
              );
            })}
          </div>
        </div>

        <PlayerPreview bridge={bridge} />
      </div>

      <div className="mt-4">
        <ActivityTable bridge={bridge} limit={6} subtitle="Últimos eventos do overlay" onSeeAll={() => go("log")} />
      </div>
    </>
  );
}
