import { useEffect, useState } from "react";
import { cn } from "../../lib/cn";
import { PRESET_ACCENTS } from "../../theme/palette";
import { FloatingInput } from "./FloatingInput";
import { Tooltip } from "./Tooltip";

const HEX_RE = /^#[0-9a-fA-F]{6}$/;

export function ColorPicker({
  value,
  onChange,
}: {
  value: string;
  onChange: (hex: string) => void;
}) {
  // Rascunho do texto: só propaga quando é um HEX válido (#RRGGBB).
  const [draft, setDraft] = useState(value.toUpperCase());
  useEffect(() => setDraft(value.toUpperCase()), [value]);

  const valid = HEX_RE.test(draft);

  return (
    <div className="space-y-4">
      <div className="flex items-start gap-3">
        <Tooltip label="Abrir seletor de cor">
          <label className="relative h-14 w-14 shrink-0 cursor-pointer overflow-hidden rounded-2xl border border-fg/15 glow-accent transition-transform duration-150 hover:scale-105 focus-within:scale-105">
            <span className="block h-full w-full" style={{ background: value }} />
            <input
              type="color"
              aria-label="Seletor de cor de acento"
              value={value}
              onChange={(e) => onChange(e.target.value)}
              className="absolute inset-0 h-full w-full cursor-pointer opacity-0"
            />
          </label>
        </Tooltip>
        <FloatingInput
          label="Cor de acento (HEX)"
          mono
          spellCheck={false}
          maxLength={7}
          value={draft}
          className="flex-1"
          onChange={(e) => {
            let v = e.target.value.trim().toUpperCase();
            if (v && !v.startsWith("#")) v = "#" + v;
            setDraft(v);
            if (HEX_RE.test(v)) onChange(v);
          }}
          onBlur={() => {
            if (!HEX_RE.test(draft)) setDraft(value.toUpperCase());
          }}
          status={valid ? null : { kind: "error", text: "Use o formato #RRGGBB (ex.: #FF4FD8)." }}
        />
      </div>

      <div className="flex flex-wrap gap-2" role="radiogroup" aria-label="Cores prontas">
        {PRESET_ACCENTS.map((c) => {
          const active = value.toLowerCase() === c.toLowerCase();
          return (
            <Tooltip key={c} label={c}>
              <button
                type="button"
                role="radio"
                aria-checked={active}
                aria-label={c}
                onClick={() => onChange(c)}
                className={cn(
                  "h-7 w-7 rounded-lg border-2 transition-transform duration-150 hover:scale-110",
                  active ? "border-fg shadow-[0_0_0_3px_rgb(var(--fg)/0.15)]" : "border-transparent",
                )}
                style={{ background: c }}
              />
            </Tooltip>
          );
        })}
      </div>
    </div>
  );
}
