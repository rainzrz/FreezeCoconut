import { useState } from "react";
import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { Button } from "../components/ui/Button";
import type { HotkeyBinding } from "../bridge/useBridge";
import { codeToVk, vkToLabel } from "../lib/keys";
import { cn } from "../lib/cn";
import type { Bridge } from "./types";

export function Hotkeys({ bridge }: { bridge: Bridge }) {
  const { settings, meta, setHotkeys } = bridge;
  const list = settings.hotkeys;
  const [capturing, setCapturing] = useState<number | null>(null);

  function update(i: number, patch: Partial<HotkeyBinding>) {
    setHotkeys(list.map((b, idx) => (idx === i ? { ...b, ...patch } : b)));
  }
  function remove(i: number) {
    setHotkeys(list.filter((_, idx) => idx !== i));
  }
  function add() {
    setHotkeys([...list, { vk: 0, action: 0, enabled: true }]);
  }

  function onCaptureKey(i: number, e: React.KeyboardEvent) {
    e.preventDefault();
    const vk = codeToVk(e.code);
    if (vk != null) update(i, { vk });
    setCapturing(null);
  }

  return (
    <Card delay={0.3} className="[grid-column:1/-1]">
      <CardHeader
        icon="⌨"
        title="Hotkeys"
        extra={<Button variant="subtle" onClick={add}>+ Adicionar</Button>}
      />
      <CardBody className="space-y-1.5 px-4">
        {list.length === 0 && (
          <p className="px-1 py-2 text-[12px] text-txt-lo">
            Nenhuma hotkey. Adicione uma para controlar o overlay por teclas globais.
          </p>
        )}
        {list.map((b, i) => (
          <div
            key={i}
            className={cn(
              "flex flex-wrap items-center gap-2 rounded-xl border border-white/8 px-3 py-2",
              b.enabled ? "bg-white/5" : "bg-white/[0.02] opacity-60",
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
                  : "border-white/12 bg-white/5 text-txt-hi hover:border-white/25",
              )}
            >
              {capturing === i ? "…" : b.vk ? vkToLabel(b.vk) : "—"}
            </button>

            {/* Seletor de ação */}
            <select
              value={b.action}
              onChange={(e) => update(i, { action: parseInt(e.target.value, 10) })}
              className={cn(
                "flex-1 min-w-[140px] rounded-lg border border-white/12 bg-ink-2 px-2 py-1.5",
                "text-[12.5px] text-txt-hi focus:border-accent/60 focus:outline-none",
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
                b.enabled ? "bg-accent/15 text-accent" : "bg-white/5 text-txt-lo",
              )}
            >
              {b.enabled ? "ON" : "OFF"}
            </button>

            {/* Remover */}
            <button
              type="button"
              onClick={() => remove(i)}
              className="rounded-full px-2 py-1 text-[11px] text-txt-lo transition-colors hover:text-red-400"
              title="Remover"
            >
              ✕
            </button>
          </div>
        ))}
        <p className="px-1 pt-1 text-[10.5px] text-txt-lo">
          Clique na tecla e pressione a nova. As teclas funcionam globalmente, com o CS2 em foco.
        </p>
      </CardBody>
    </Card>
  );
}
