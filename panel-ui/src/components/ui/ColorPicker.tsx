import { cn } from "../../lib/cn";
import { PRESET_ACCENTS } from "../../theme/palette";

const HEX_RE = /^#([0-9a-fA-F]{6})$/;

export function ColorPicker({
  value,
  onChange,
}: {
  value: string;
  onChange: (hex: string) => void;
}) {
  return (
    <div className="space-y-4">
      {/* Campo livre: swatch grande + input HEX + color wheel nativo */}
      <div className="flex items-center gap-3">
        <label className="relative h-14 w-14 shrink-0 cursor-pointer overflow-hidden rounded-2xl border border-white/15 glow-accent">
          <span className="block h-full w-full" style={{ background: value }} />
          <input
            type="color"
            value={value}
            onChange={(e) => onChange(e.target.value)}
            className="absolute inset-0 h-full w-full cursor-pointer opacity-0"
          />
        </label>
        <div className="flex-1">
          <label className="mb-1.5 block text-[10.5px] font-semibold uppercase tracking-wide text-txt-mid">
            Cor de acento
          </label>
          <input
            type="text"
            value={value.toUpperCase()}
            onChange={(e) => {
              const v = e.target.value;
              if (HEX_RE.test(v)) onChange(v);
              else if (v.startsWith("#")) onChange(v); // permite digitar; aplica quando válido
            }}
            spellCheck={false}
            className={cn(
              "w-full rounded-xl border border-white/10 bg-white/5 px-3 py-2.5 font-mono text-sm text-txt-hi",
              "outline-none transition focus:border-accent focus:shadow-[0_0_0_3px_var(--accent-soft)]",
            )}
          />
        </div>
      </div>

      {/* Presets rápidos */}
      <div className="flex flex-wrap gap-2">
        {PRESET_ACCENTS.map((c) => (
          <button
            key={c}
            type="button"
            title={c}
            onClick={() => onChange(c)}
            className={cn(
              "h-7 w-7 rounded-lg border-2 transition-transform hover:scale-110",
              value.toLowerCase() === c.toLowerCase() ? "border-white shadow-[0_0_0_3px_rgba(255,255,255,0.15)]" : "border-transparent",
            )}
            style={{ background: c }}
          />
        ))}
      </div>
    </div>
  );
}
