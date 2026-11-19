import { useEffect, useMemo, useRef, useState } from "react";
import { Modal } from "../components/ui/Overlay";
import { setAllCards } from "../components/ui/Card";
import { CARD_PAGE, PAGES, useNav } from "../nav/NavProvider";
import { Icon } from "../components/ui/EmptyState";
import { useTheme } from "../theme/ThemeProvider";
import { useToast } from "../components/ui/Toast";
import { cn } from "../lib/cn";
import type { Settings } from "../bridge/useBridge";
import type { Bridge } from "./types";

type Command = { id: string; section: string; label: string; hint?: string; keywords?: string; run: () => void };

const CARDS: [string, string][] = [
  ["preview", "Preview"],
  ["visibility", "Visibilidade"],
  ["info", "Informações"],
  ["appearance", "Aparência"],
  ["radar", "Radar 2D"],
  ["aim", "Mira assistida"],
  ["aimfov", "FOV da mira"],
  ["profiles", "Perfis"],
  ["theme", "Tema"],
  ["hotkeys", "Hotkeys"],
];

const TOGGLES: [keyof Settings, string][] = [
  ["ShowOverlay", "Overlay"],
  ["ShowEnemies", "Inimigos"],
  ["ShowAllies", "Aliados"],
  ["ShowMarker", "Marcador"],
  ["ShowHpBar", "Barra de HP"],
  ["ShowArmor", "Armadura"],
  ["ShowName", "Nome"],
  ["ShowWeapon", "Arma"],
  ["ShowDistance", "Distância"],
  ["DistanceFade", "Fade por distância"],
  ["ShowSkeleton", "Skeleton"],
  ["ShowBox", "Box"],
  ["ShowBombTimer", "Bomb timer"],
  ["ShowRadar", "Radar"],
  ["AimEnabled", "Mira assistida"],
  ["AimDrawFov", "Círculo de FOV"],
  ["AimVisibleOnly", "Mira: apenas visíveis"],
];

const norm = (s: string) => s.normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase();

export function CommandPalette({
  open,
  onClose,
  bridge,
  onOpenLog,
}: {
  open: boolean;
  onClose: () => void;
  bridge: Bridge;
  onOpenLog: () => void;
}) {
  const { settings, set, profiles, applyProfile } = bridge;
  const { setMode, mode } = useTheme();
  const { go } = useNav();
  const { toast } = useToast();
  const [query, setQuery] = useState("");
  const [active, setActive] = useState(0);
  const inputRef = useRef<HTMLInputElement>(null);
  const listRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (open) {
      setQuery("");
      setActive(0);
    }
  }, [open]);

  const commands = useMemo<Command[]>(() => {
    const list: Command[] = [];
    PAGES.forEach((p, i) =>
      list.push({ id: `page-${p.id}`, section: "Páginas", label: p.label, hint: `Ctrl ${i + 1}`, keywords: `pagina ${p.subtitle}`, run: () => go(p.id) }),
    );
    for (const [id, label] of CARDS)
      list.push({ id: `go-${id}`, section: "Ir para card", label, keywords: "abrir card secao", run: () => go(CARD_PAGE[id] ?? "overview", id) });
    for (const [key, label] of TOGGLES) {
      const on = settings[key] as boolean;
      list.push({
        id: `t-${key}`,
        section: "Alternar",
        label: `${on ? "Desligar" : "Ligar"} ${label}`,
        hint: on ? "ON" : "OFF",
        keywords: `toggle ${label}`,
        run: () => {
          set(key, !on as never);
          toast(`${label}: ${on ? "OFF" : "ON"}`);
        },
      });
    }
    for (const p of profiles)
      list.push({
        id: `p-${p}`,
        section: "Perfis",
        label: `Aplicar perfil "${p}"`,
        keywords: "preset",
        run: () => {
          applyProfile(p);
          toast(`Perfil "${p}" aplicado`);
        },
      });
    list.push(
      { id: "ui-log", section: "Interface", label: "Abrir log", hint: "Ctrl+L", run: onOpenLog },
      { id: "ui-expand", section: "Interface", label: "Expandir todos os cards", run: () => setAllCards(true) },
      { id: "ui-collapse", section: "Interface", label: "Recolher todos os cards", run: () => setAllCards(false) },
      { id: "ui-dark", section: "Interface", label: "Tema escuro", hint: mode === "dark" ? "atual" : undefined, keywords: "dark modo", run: () => setMode("dark") },
      { id: "ui-light", section: "Interface", label: "Tema claro", hint: mode === "light" ? "atual" : undefined, keywords: "light modo", run: () => setMode("light") },
      { id: "ui-system", section: "Interface", label: "Tema do sistema", hint: mode === "system" ? "atual" : undefined, keywords: "system modo", run: () => setMode("system") },
    );
    return list;
  }, [settings, set, profiles, applyProfile, toast, onOpenLog, mode, setMode, go]);

  const filtered = useMemo(() => {
    const words = norm(query).split(/\s+/).filter(Boolean);
    if (words.length === 0) return commands;
    return commands.filter((c) => {
      const hay = norm(`${c.section} ${c.label} ${c.keywords ?? ""}`);
      return words.every((w) => hay.includes(w));
    });
  }, [commands, query]);

  useEffect(() => setActive(0), [query]);
  useEffect(() => {
    listRef.current?.querySelector(`[data-idx="${active}"]`)?.scrollIntoView({ block: "nearest" });
  }, [active]);

  const run = (c: Command | undefined) => {
    if (!c) return;
    onClose();
    // Depois do fechamento: o foco volta ao gatilho antes da ação rolar/abrir algo.
    requestAnimationFrame(c.run);
  };

  const onKey = (e: React.KeyboardEvent) => {
    const n = filtered.length;
    if (e.key === "ArrowDown") setActive((a) => (n ? (a + 1) % n : 0));
    else if (e.key === "ArrowUp") setActive((a) => (n ? (a - 1 + n) % n : 0));
    else if (e.key === "Home") setActive(0);
    else if (e.key === "End") setActive(Math.max(0, n - 1));
    else if (e.key === "Enter") run(filtered[active]);
    else return;
    e.preventDefault();
  };

  let lastSection = "";
  return (
    <Modal open={open} onClose={onClose} title="Paleta de comandos" hideHeader initialFocus={inputRef} className="max-w-lg overflow-hidden">
      <div className="flex items-center gap-3 border-b border-fg/10 px-4">
        <span className="text-txt-lo">{Icon.search}</span>
        <input
          ref={inputRef}
          value={query}
          onChange={(e) => setQuery(e.target.value)}
          onKeyDown={onKey}
          placeholder="Buscar comando, card ou opção…"
          role="combobox"
          aria-expanded
          aria-controls="cmd-list"
          aria-activedescendant={filtered[active] ? `cmd-${filtered[active].id}` : undefined}
          className="h-14 flex-1 bg-transparent text-[14px] text-txt-hi placeholder:text-txt-lo focus-visible:!outline-none focus-visible:!shadow-none"
        />
        <kbd className="rounded-md border border-fg/10 bg-fg/5 px-1.5 py-0.5 font-mono text-[10px] text-txt-lo">ESC</kbd>
      </div>
      <div ref={listRef} id="cmd-list" role="listbox" className="max-h-[50vh] overflow-y-auto p-2">
        {filtered.length === 0 && (
          <p className="px-3 py-8 text-center text-body text-txt-lo">Nada encontrado para “{query}”.</p>
        )}
        {filtered.map((c, i) => {
          const header = c.section !== lastSection ? c.section : null;
          lastSection = c.section;
          return (
            <div key={c.id}>
              {header && <div className="px-3 pb-1 pt-3 text-label uppercase text-txt-lo">{header}</div>}
              <div
                id={`cmd-${c.id}`}
                data-idx={i}
                role="option"
                aria-selected={i === active}
                onMouseMove={() => setActive(i)}
                onClick={() => run(c)}
                className={cn(
                  "flex cursor-pointer items-center gap-3 rounded-xl px-3 py-2.5 text-[13px] transition-colors duration-100",
                  i === active ? "bg-accent/15 text-txt-hi" : "text-txt-mid",
                )}
              >
                <span className="flex-1 truncate">{c.label}</span>
                {c.hint && (
                  <span
                    className={cn(
                      "rounded-full px-2 py-0.5 font-mono text-[10px]",
                      c.hint === "ON" ? "bg-accent/20 text-accent" : "bg-fg/5 text-txt-lo",
                    )}
                  >
                    {c.hint}
                  </span>
                )}
              </div>
            </div>
          );
        })}
      </div>
      <div className="flex gap-4 border-t border-fg/10 px-4 py-2.5 text-[10.5px] text-txt-lo">
        <span>↑↓ navegar</span>
        <span>Enter executar</span>
        <span>Esc fechar</span>
      </div>
    </Modal>
  );
}
