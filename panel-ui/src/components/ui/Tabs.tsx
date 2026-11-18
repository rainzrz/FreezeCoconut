import { motion } from "framer-motion";
import { useRef } from "react";
import { cn } from "../../lib/cn";

/** Abas com indicador deslizante. Setas/Home/End movem entre abas (padrão WAI-ARIA). */
export function Tabs<T extends string>({
  items,
  value,
  onChange,
  layoutId,
  label,
  size = "sm",
}: {
  items: { id: T; label: string }[];
  value: T;
  onChange: (id: T) => void;
  /** Único por instância, para o indicador animar só dentro dela. */
  layoutId: string;
  label: string;
  size?: "sm" | "md";
}) {
  const refs = useRef<(HTMLButtonElement | null)[]>([]);

  const onKey = (e: React.KeyboardEvent, i: number) => {
    let n = -1;
    if (e.key === "ArrowRight") n = (i + 1) % items.length;
    else if (e.key === "ArrowLeft") n = (i - 1 + items.length) % items.length;
    else if (e.key === "Home") n = 0;
    else if (e.key === "End") n = items.length - 1;
    if (n < 0) return;
    e.preventDefault();
    onChange(items[n].id);
    refs.current[n]?.focus();
  };

  return (
    <div role="tablist" aria-label={label} className="relative flex rounded-full glass p-0.5">
      {items.map((t, i) => {
        const active = t.id === value;
        return (
          <button
            key={t.id}
            ref={(el) => (refs.current[i] = el)}
            type="button"
            role="tab"
            aria-selected={active}
            tabIndex={active ? 0 : -1}
            onClick={() => onChange(t.id)}
            onKeyDown={(e) => onKey(e, i)}
            className={cn(
              "relative rounded-full font-semibold",
              size === "sm" ? "px-3 py-1 text-[11px]" : "px-4 py-1.5 text-[12px]",
              active ? "text-[color:var(--accent-fg)]" : "text-txt-mid hover:text-txt-hi",
            )}
          >
            {active && (
              <motion.span
                layoutId={layoutId}
                className="absolute inset-0 rounded-full grad-accent shadow-glow"
                transition={{ type: "spring", stiffness: 500, damping: 38 }}
              />
            )}
            <span className="relative">{t.label}</span>
          </button>
        );
      })}
    </div>
  );
}
