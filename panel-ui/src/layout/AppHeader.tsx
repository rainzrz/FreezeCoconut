import { motion } from "framer-motion";
import { Badge } from "../components/ui/Badge";
import { setAllCards } from "../components/ui/Card";
import { Dropdown } from "../components/ui/Dropdown";
import { Icon } from "../components/ui/EmptyState";
import { Tooltip } from "../components/ui/Tooltip";
import { useTheme } from "../theme/ThemeProvider";
import { cn } from "../lib/cn";
import type { Bridge } from "../features/types";

export function AppHeader({
  bridge,
  scrolled,
  onOpenPalette,
  onOpenLog,
}: {
  bridge: Bridge;
  /** Página rolada: header ganha fundo glass + borda. */
  scrolled: boolean;
  onOpenPalette: () => void;
  onOpenLog: () => void;
}) {
  const { settings, set, ready } = bridge;
  const { mode, resolved, setMode } = useTheme();
  const overlayOn = settings.ShowOverlay;

  return (
    <header
      className={cn(
        "sticky top-0 z-30 border-b transition-[background-color,border-color,box-shadow,backdrop-filter] duration-300",
        scrolled
          ? "border-fg/10 bg-bg/70 shadow-[0_8px_30px_rgba(0,0,0,0.18)] backdrop-blur-xl backdrop-saturate-150"
          : "border-transparent bg-transparent",
      )}
    >
      <motion.div
        initial={{ opacity: 0, y: -8 }}
        animate={{ opacity: 1, y: 0 }}
        transition={{ duration: 0.35 }}
        className={cn(
          "mx-auto flex max-w-[1500px] items-center gap-3 px-4 transition-[padding] duration-300 sm:px-6",
          scrolled ? "py-2.5" : "py-4",
        )}
      >
        <div className="flex min-w-0 items-center gap-3">
          <span className="grid h-9 w-9 shrink-0 place-items-center rounded-xl grad-accent text-[15px] font-black text-[color:var(--accent-fg)] shadow-glow">
            F
          </span>
          <div className="hidden min-w-0 leading-tight sm:block">
            <div className="truncate text-[15px] font-bold text-txt-hi">FreezeCoconut</div>
            <div className="truncate text-caption text-txt-lo">CS2 external overlay · painel</div>
          </div>
        </div>

        <Badge dot={ready ? "live" : undefined} className="hidden lg:inline-flex">
          {ready ? "PAINEL CONECTADO" : "CONECTANDO…"}
        </Badge>

        <div className="ml-auto flex items-center gap-1.5 sm:gap-2">
          <button
            type="button"
            onClick={onOpenPalette}
            aria-label="Abrir paleta de comandos (Ctrl+K)"
            className="flex h-9 items-center gap-2 rounded-full border border-fg/10 bg-fg/5 px-3 text-[12px] text-txt-lo hover:border-fg/20 hover:text-txt-mid"
          >
            {Icon.search}
            <span className="hidden md:inline">Buscar…</span>
            <kbd className="hidden rounded-md border border-fg/10 px-1.5 font-mono text-[10px] md:inline">Ctrl K</kbd>
          </button>

          <Tooltip label={resolved === "dark" ? "Mudar para tema claro" : "Mudar para tema escuro"} side="bottom">
            <button
              type="button"
              aria-label="Alternar tema claro/escuro"
              onClick={() => setMode(resolved === "dark" ? "light" : "dark")}
              className="grid h-9 w-9 place-items-center rounded-full text-txt-mid hover:bg-fg/10 hover:text-txt-hi"
            >
              <motion.span key={resolved} initial={{ rotate: -90, opacity: 0 }} animate={{ rotate: 0, opacity: 1 }} transition={{ duration: 0.25 }}>
                {resolved === "dark" ? Icon.moon : Icon.sun}
              </motion.span>
            </button>
          </Tooltip>

          <Tooltip label="Alternar overlay (F5)" side="bottom">
            <button
              type="button"
              aria-pressed={overlayOn}
              onClick={() => set("ShowOverlay", !overlayOn)}
              className={cn(
                "inline-flex h-9 items-center gap-2 rounded-full px-3.5 text-[12px] font-semibold sm:px-4",
                overlayOn ? "grad-accent text-[color:var(--accent-fg)] hover:shadow-glow" : "glass text-txt-mid hover:text-txt-hi",
              )}
            >
              <span className={cn("h-1.5 w-1.5 rounded-full transition-colors", overlayOn ? "bg-white" : "bg-txt-lo")} />
              <span className="hidden sm:inline">Overlay</span> {overlayOn ? "ON" : "OFF"}
            </button>
          </Tooltip>

          <Dropdown
            label="Mais opções"
            trigger={Icon.more}
            items={[
              { label: "Paleta de comandos", hint: "Ctrl K", icon: Icon.search, onSelect: onOpenPalette },
              { label: "Abrir log", hint: "Ctrl L", onSelect: onOpenLog },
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
        </div>
      </motion.div>
    </header>
  );
}
