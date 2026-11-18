import { motion } from "framer-motion";
import { setAllCards } from "../components/ui/Card";
import { Dropdown } from "../components/ui/Dropdown";
import { Icons } from "../components/ui/icons";
import { Tooltip } from "../components/ui/Tooltip";
import { useTheme } from "../theme/ThemeProvider";
import { cn } from "../lib/cn";
import { pageDef, useNav } from "../nav/NavProvider";
import type { Bridge } from "../features/types";

export function Topbar({
  bridge,
  scrolled,
  onOpenPalette,
  onOpenLog,
  onOpenShortcuts,
}: {
  bridge: Bridge;
  scrolled: boolean;
  onOpenPalette: () => void;
  onOpenLog: () => void;
  onOpenShortcuts: () => void;
}) {
  const { settings, set, ready, log } = bridge;
  const { page, back, forward, canBack, canForward, go } = useNav();
  const { mode, resolved, setMode } = useTheme();
  const overlayOn = settings.ShowOverlay;

  return (
    <header
      className={cn(
        "sticky top-0 z-30 border-b transition-[background-color,border-color,box-shadow] duration-300",
        scrolled ? "border-border bg-bg/75 shadow-[0_6px_24px_rgba(0,0,0,0.18)] backdrop-blur-xl backdrop-saturate-150" : "border-border bg-bg",
      )}
    >
      <div className="flex h-16 items-center gap-2 px-4 sm:px-6">
        <IconBtn label="Voltar" onClick={back} disabled={!canBack}>{Icons.chevronLeft}</IconBtn>
        <IconBtn label="Avançar" onClick={forward} disabled={!canForward}>{Icons.chevronRight}</IconBtn>

        <nav aria-label="Trilha" className="ml-2 flex min-w-0 items-center gap-2 text-[13.5px]">
          <button type="button" onClick={() => go("overview")} className="hidden text-txt-lo hover:text-txt-mid sm:block">
            FreezeCoconut
          </button>
          <span className="hidden text-txt-lo sm:block">›</span>
          <motion.span key={page} initial={{ opacity: 0, y: 3 }} animate={{ opacity: 1, y: 0 }} className="truncate font-semibold text-txt-hi">
            {pageDef(page).label}
          </motion.span>
        </nav>

        <div className="ml-auto flex items-center gap-1 sm:gap-1.5">
          <span
            className={cn(
              "mr-1 hidden items-center gap-1.5 rounded-full border border-border px-2.5 py-1 text-[11px] font-medium xl:inline-flex",
              ready ? "text-txt-mid" : "text-amber-400",
            )}
          >
            <span className={cn("h-1.5 w-1.5 rounded-full", ready ? "bg-emerald-400" : "bg-amber-400 animate-pulse")} />
            {ready ? "Conectado" : "Conectando…"}
          </span>
          <IconBtn label="Atalhos de teclado" onClick={onOpenShortcuts}>{Icons.help}</IconBtn>
          <IconBtn label="Atividade (Ctrl+L)" onClick={onOpenLog} dot={log.length > 0}>{Icons.bell}</IconBtn>
          <IconBtn label={resolved === "dark" ? "Tema claro" : "Tema escuro"} onClick={() => setMode(resolved === "dark" ? "light" : "dark")}>
            <motion.span key={resolved} initial={{ rotate: -90, opacity: 0 }} animate={{ rotate: 0, opacity: 1 }} transition={{ duration: 0.25 }} className="grid">
              {resolved === "dark" ? Icons.moon : Icons.sun}
            </motion.span>
          </IconBtn>

          <Dropdown
            label="Menu da conta"
            trigger={
              <span className="grid h-8 w-8 place-items-center rounded-full grad-accent text-[13px] font-bold text-[color:var(--accent-fg)]">F</span>
            }
            items={[
              { label: "Paleta de comandos", hint: "Ctrl K", icon: Icons.search, onSelect: onOpenPalette },
              { label: "Atividade", hint: "Ctrl L", onSelect: onOpenLog },
              { label: "Atalhos de teclado", onSelect: onOpenShortcuts },
              { kind: "separator" },
              { label: "Expandir todos os cards", onSelect: () => setAllCards(true) },
              { label: "Recolher todos os cards", onSelect: () => setAllCards(false) },
              { kind: "separator" },
              { kind: "heading", label: "Tema" },
              { label: "Escuro", checked: mode === "dark", onSelect: () => setMode("dark") },
              { label: "Claro", checked: mode === "light", onSelect: () => setMode("light") },
              { label: "Sistema", checked: mode === "system", onSelect: () => setMode("system") },
            ]}
          />

          <Tooltip label="Alternar overlay (F5)">
            <button
              type="button"
              aria-pressed={overlayOn}
              onClick={() => set("ShowOverlay", !overlayOn)}
              className={cn(
                "ml-1 inline-flex h-9 items-center gap-2 rounded-full px-4 text-[13px] font-semibold",
                overlayOn ? "grad-accent text-[color:var(--accent-fg)] hover:shadow-glow" : "border border-border bg-surface text-txt-mid hover:text-txt-hi",
              )}
            >
              {Icons.power}
              <span className="hidden sm:inline">Overlay</span> {overlayOn ? "ON" : "OFF"}
            </button>
          </Tooltip>
        </div>
      </div>
    </header>
  );
}

function IconBtn({
  label,
  onClick,
  children,
  disabled,
  dot,
}: {
  label: string;
  onClick: () => void;
  children: React.ReactNode;
  disabled?: boolean;
  dot?: boolean;
}) {
  return (
    <Tooltip label={label} side="bottom">
      <button
        type="button"
        aria-label={label}
        onClick={onClick}
        disabled={disabled}
        className="relative grid h-9 w-9 place-items-center rounded-full text-txt-mid hover:bg-fg/[0.06] hover:text-txt-hi"
      >
        {children}
        {dot && <span className="absolute right-2 top-2 h-1.5 w-1.5 rounded-full bg-accent" />}
      </button>
    </Tooltip>
  );
}
