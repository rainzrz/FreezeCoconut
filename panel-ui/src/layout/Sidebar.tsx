import { motion } from "framer-motion";
import { Icons } from "../components/ui/icons";
import { Tooltip } from "../components/ui/Tooltip";
import { cn } from "../lib/cn";
import { PAGES, useNav, type PageDef, type PageId } from "../nav/NavProvider";
import type { Bridge } from "../features/types";

export function espActiveCount(s: Bridge["settings"]) {
  return [s.ShowMarker, s.ShowHpBar, s.ShowArmor, s.ShowName, s.ShowWeapon, s.ShowDistance, s.DistanceFade, s.ShowSkeleton, s.ShowBox, s.ShowBombTimer]
    .filter(Boolean).length;
}

export function Sidebar({
  bridge,
  onOpenPalette,
  onOpenShortcuts,
}: {
  bridge: Bridge;
  onOpenPalette: () => void;
  onOpenShortcuts: () => void;
}) {
  const { settings, set, profiles, log } = bridge;
  const { page, go } = useNav();

  const badge: Partial<Record<PageId, string>> = {
    esp: String(espActiveCount(settings)),
    radar: settings.ShowRadar ? "ON" : undefined,
    log: log.length ? (log.length > 99 ? "99+" : String(log.length)) : undefined,
    profiles: profiles.length ? String(profiles.length) : undefined,
    hotkeys: String(settings.hotkeys.filter((h) => h.enabled).length),
  };

  const main = PAGES.filter((p) => p.section === "main");
  const features = PAGES.filter((p) => p.section === "features");
  const overlayOn = settings.ShowOverlay;

  return (
    <aside className="flex h-screen w-[72px] shrink-0 flex-col border-r border-border bg-sidebar lg:w-[248px]">
      {/* Marca */}
      <div className="flex h-16 items-center gap-3 px-4 lg:px-5">
        <span className="grid h-9 w-9 shrink-0 place-items-center rounded-xl grad-accent text-[color:var(--accent-fg)] shadow-glow">
          {Icons.logo}
        </span>
        <span className="hidden truncate text-[16px] font-bold tracking-tight text-txt-hi lg:block">FreezeCoconut</span>
      </div>

      {/* Busca → command palette */}
      <div className="px-3 pb-3 lg:px-4">
        <Tooltip label="Buscar (Ctrl+K)">
          <button
            type="button"
            onClick={onOpenPalette}
            aria-label="Buscar comandos (Ctrl+K)"
            className="flex h-10 w-full items-center justify-center gap-2.5 rounded-xl border border-border bg-surface px-3 text-[13px] text-txt-lo hover:border-fg/15 hover:text-txt-mid lg:justify-start"
          >
            {Icons.search}
            <span className="hidden flex-1 text-left lg:block">Buscar</span>
            <kbd className="hidden font-mono text-[10.5px] text-txt-lo lg:block">Ctrl K</kbd>
          </button>
        </Tooltip>
      </div>

      <nav className="flex min-h-0 flex-1 flex-col gap-0.5 overflow-y-auto px-3 lg:px-4" aria-label="Navegação">
        {main.map((p) => (
          <NavItem key={p.id} def={p} active={page === p.id} badge={badge[p.id]} onClick={() => go(p.id)} />
        ))}
        <div className="mb-1 mt-5 hidden px-3 text-[11px] font-semibold uppercase tracking-[0.12em] text-txt-lo lg:block short:mt-3">
          Recursos
        </div>
        <div className="my-3 h-px bg-border lg:hidden" />
        {features.map((p) => (
          <NavItem key={p.id} def={p} active={page === p.id} badge={badge[p.id]} onClick={() => go(p.id)} />
        ))}
      </nav>

      {/* Card de status (lugar do "Upgrade Pro" da referência) */}
      <div className="p-3 lg:p-4">
        <div className="hidden rounded-2xl border border-border bg-surface p-4 lg:block short:hidden">
          <div className="flex items-center gap-2">
            <span className={cn("h-2 w-2 rounded-full", overlayOn ? "bg-emerald-400 shadow-[0_0_8px_#34d399]" : "bg-txt-lo")} />
            <span className="text-[13.5px] font-semibold text-txt-hi">Overlay {overlayOn ? "ativo" : "desligado"}</span>
          </div>
          <p className="mt-1.5 text-caption text-txt-lo">F5 alterna o overlay · F6 fecha tudo</p>
          <div className="mt-3 flex items-center gap-2">
            <button
              type="button"
              onClick={() => set("ShowOverlay", !overlayOn)}
              className="inline-flex h-8 items-center gap-1.5 rounded-full grad-accent px-3.5 text-[12px] font-semibold text-[color:var(--accent-fg)] hover:shadow-glow"
            >
              {Icons.power}
              {overlayOn ? "Desligar" : "Ligar"}
            </button>
            <button type="button" onClick={onOpenShortcuts} className="rounded-full px-2 py-1 text-[12px] text-txt-mid hover:text-txt-hi">
              Atalhos
            </button>
          </div>
        </div>
        {/* Rail estreito / janela baixa: só o botão */}
        <Tooltip label={overlayOn ? "Desligar overlay (F5)" : "Ligar overlay (F5)"}>
          <button
            type="button"
            aria-label="Alternar overlay"
            aria-pressed={overlayOn}
            onClick={() => set("ShowOverlay", !overlayOn)}
            className={cn(
              "grid h-10 w-full place-items-center rounded-xl lg:hidden short:lg:grid",
              overlayOn ? "grad-accent text-[color:var(--accent-fg)]" : "border border-border bg-surface text-txt-mid",
            )}
          >
            {Icons.power}
          </button>
        </Tooltip>
      </div>
    </aside>
  );
}

function NavItem({ def, active, badge, onClick }: { def: PageDef; active: boolean; badge?: string; onClick: () => void }) {
  return (
    <Tooltip label={def.label}>
      <button
        type="button"
        onClick={onClick}
        aria-current={active ? "page" : undefined}
        aria-label={def.label}
        className={cn(
          "relative flex h-10 shrink-0 items-center justify-center gap-3 rounded-xl px-3 text-[13.5px] lg:justify-start",
          active ? "text-txt-hi" : "text-txt-mid hover:bg-fg/[0.04] hover:text-txt-hi",
        )}
      >
        {active && (
          <motion.span
            layoutId="nav-active"
            className="absolute inset-0 rounded-xl border border-border bg-surface2"
            transition={{ type: "spring", stiffness: 500, damping: 40 }}
          />
        )}
        <span className={cn("relative", active && "text-accent")}>{def.icon}</span>
        <span className="relative hidden flex-1 truncate text-left font-medium lg:block">{def.label}</span>
        {badge && (
          <span className="relative hidden min-w-[26px] rounded-full bg-accent/15 px-2 py-0.5 text-center font-mono text-[10.5px] font-semibold text-accent lg:block">
            {badge}
          </span>
        )}
      </button>
    </Tooltip>
  );
}
