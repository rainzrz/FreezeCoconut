import { AnimatePresence, motion } from "framer-motion";
import { Icons } from "../components/ui/icons";
import { useEffect, useRef, useState } from "react";
import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { Button } from "../components/ui/Button";
import { EmptyState, Icon } from "../components/ui/EmptyState";
import { Tooltip } from "../components/ui/Tooltip";
import type { HotkeyBinding } from "../bridge/useBridge";
import { codeToVk, vkToLabel } from "../lib/keys";
import { cn } from "../lib/cn";
import type { Bridge } from "./types";

export function Hotkeys({ bridge }: { bridge: Bridge }) {
  const { settings, meta, setHotkeys } = bridge;
  const list = settings.hotkeys;
  const [capturing, setCapturing] = useState<number | null>(null);

  // Ids estáveis por linha (as bindings não têm id) para animar entrada/saída.
  const nextId = useRef(0);
  const [ids, setIds] = useState<number[]>(() => list.map(() => nextId.current++));
  useEffect(() => {
    // Lista trocada por fora (perfil aplicado, estado inicial): renumera.
    if (ids.length !== list.length) setIds(list.map(() => nextId.current++));
  }, [list.length, ids.length]);

  function update(i: number, patch: Partial<HotkeyBinding>) {
    setHotkeys(list.map((b, idx) => (idx === i ? { ...b, ...patch } : b)));
  }
  function remove(i: number) {
    setIds((cur) => cur.filter((_, idx) => idx !== i));
    setHotkeys(list.filter((_, idx) => idx !== i));
  }
  function add() {
    setIds((cur) => [...cur, nextId.current++]);
    setHotkeys([...list, { vk: 0, action: 0, enabled: true }]);
  }

  function onCaptureKey(i: number, e: React.KeyboardEvent) {
    e.preventDefault();
    const vk = codeToVk(e.code);
    if (vk != null) update(i, { vk });
    setCapturing(null);
  }

  return (
    <Card id="hotkeys" delay={0.3} className="[grid-column:1/-1]">
      <CardHeader
        summary={`${list.length} tecla(s)`}
        icon={Icons.keyboard}
        title="Hotkeys" subtitle="Teclas globais com o CS2 em foco"
        extra={<Button variant="subtle" onClick={add}>+ Adicionar</Button>}
      />
      <CardBody className="space-y-1.5 px-4">
        {list.length === 0 && (
          <EmptyState
            icon={Icon.keyboard}
            title="Nenhuma hotkey"
            text="Mapeie teclas globais para ligar/desligar recursos do overlay sem sair do jogo."
            action={{ label: "+ Adicionar hotkey", onClick: add }}
          />
        )}
        <AnimatePresence initial={false}>
        {list.map((b, i) => (
          <motion.div
            key={ids[i] ?? `tmp-${i}`}
            layout
            initial={{ opacity: 0, height: 0 }}
            animate={{ opacity: 1, height: "auto" }}
            exit={{ opacity: 0, height: 0, x: 16 }}
            transition={{ duration: 0.2, ease: [0.4, 0, 0.2, 1] }}
            className="overflow-hidden"
          >
          <div
            className={cn(
              "flex flex-wrap items-center gap-2 rounded-xl border border-fg/8 px-3 py-2",
              b.enabled ? "bg-fg/5" : "bg-white/[0.02] opacity-60",
            )}
          >
            {/* Botão de captura de tecla */}
            <button
              type="button"
              onClick={() => setCapturing(i)}
              onKeyDown={(e) => capturing === i && onCaptureKey(i, e)}
              onBlur={() => setCapturing(null)}
              className={cn(
                "min-w-[64px] rounded-lg border px-3 py-1.5 font-mono text-[12px] font-bold transition-colors",
                capturing === i
                  ? "border-accent bg-accent/15 text-accent"
                  : "border-fg/12 bg-fg/5 text-txt-hi hover:border-fg/25",
              )}
            >
              {capturing === i ? "…" : b.vk ? vkToLabel(b.vk) : "—"}
            </button>

            {/* Seletor de ação */}
            <select
              value={b.action}
              onChange={(e) => update(i, { action: parseInt(e.target.value, 10) })}
              className={cn(
                "flex-1 min-w-[140px] rounded-lg border border-fg/12 bg-ink-2 px-2 py-1.5",
                "text-[12.5px] text-txt-hi focus:border-accent/60",
              )}
            >
              {meta.hotkeyActions.map((label, idx) => (
                <option key={idx} value={idx} className="bg-ink-2">
                  {label}
                </option>
              ))}
            </select>

            {/* Liga/desliga */}
            <button
              type="button"
              onClick={() => update(i, { enabled: !b.enabled })}
              className={cn(
                "rounded-full px-2.5 py-1 text-[10px] font-bold transition-colors",
                b.enabled ? "bg-accent/15 text-accent" : "bg-fg/5 text-txt-lo",
              )}
            >
              {b.enabled ? "ON" : "OFF"}
            </button>

            {/* Remover */}
            <Tooltip label="Remover hotkey">
              <button
                type="button"
                aria-label="Remover hotkey"
                onClick={() => remove(i)}
                className="grid h-7 w-7 place-items-center rounded-full text-[11px] text-txt-lo hover:bg-red-400/10 hover:text-red-400"
              >
                ✕
              </button>
            </Tooltip>
          </div>
          </motion.div>
        ))}
        </AnimatePresence>
        <p className="px-1 pt-1 text-[10.5px] text-txt-lo">
          Clique na tecla e pressione a nova. As teclas funcionam globalmente, com o CS2 em foco.
        </p>
      </CardBody>
    </Card>
  );
}
