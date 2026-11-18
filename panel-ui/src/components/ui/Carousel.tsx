import { AnimatePresence, motion } from "framer-motion";
import { useEffect, useRef, useState } from "react";
import { cn } from "../../lib/cn";
import { Icon } from "./EmptyState";
import { Tooltip } from "./Tooltip";

const SWIPE_PX = 36;

/**
 * Carrossel compacto de rótulos: setas, indicadores, swipe (toque/arrasto),
 * teclado (←/→/Home/End com foco no carrossel) e autoplay opcional que pausa
 * com o ponteiro em cima ou com foco dentro.
 */
export function Carousel({
  items,
  index,
  onChange,
  label,
  autoplayMs = 2600,
  className,
}: {
  items: string[];
  index: number;
  onChange: (i: number) => void;
  label: string;
  autoplayMs?: number;
  className?: string;
}) {
  const [playing, setPlaying] = useState(false);
  const [hovered, setHovered] = useState(false);
  const [focused, setFocused] = useState(false);
  const [dir, setDir] = useState(1);
  const rootRef = useRef<HTMLDivElement>(null);
  const swipeX = useRef<number | null>(null);
  const n = items.length;

  const go = (i: number, d: number) => {
    setDir(d);
    onChange(((i % n) + n) % n);
  };
  const next = () => go(index + 1, 1);
  const prev = () => go(index - 1, -1);

  const paused = hovered || focused;
  useEffect(() => {
    if (!playing || paused) return;
    const t = window.setInterval(() => {
      setDir(1);
      onChange((index + 1) % n);
    }, autoplayMs);
    return () => window.clearInterval(t);
  }, [playing, paused, index, n, autoplayMs, onChange]);

  const onKey = (e: React.KeyboardEvent) => {
    if (e.key === "ArrowRight") next();
    else if (e.key === "ArrowLeft") prev();
    else if (e.key === "Home") go(0, -1);
    else if (e.key === "End") go(n - 1, 1);
    else return;
    e.preventDefault();
  };

  return (
    <div
      ref={rootRef}
      role="group"
      aria-roledescription="carrossel"
      aria-label={label}
      tabIndex={0}
      onKeyDown={onKey}
      onMouseEnter={() => setHovered(true)}
      onMouseLeave={() => setHovered(false)}
      onFocus={() => setFocused(true)}
      onBlur={(e) => {
        if (!rootRef.current?.contains(e.relatedTarget as Node)) setFocused(false);
      }}
      onPointerDown={(e) => {
        if ((e.target as Element).closest("button")) return;
        swipeX.current = e.clientX;
      }}
      onPointerUp={(e) => {
        if (swipeX.current == null) return;
        const dx = e.clientX - swipeX.current;
        swipeX.current = null;
        if (dx <= -SWIPE_PX) next();
        else if (dx >= SWIPE_PX) prev();
      }}
      onPointerCancel={() => (swipeX.current = null)}
      className={cn(
        "flex touch-pan-y select-none flex-col items-center gap-1.5 rounded-2xl border border-fg/10 bg-black/45 px-2 pb-1.5 pt-1.5 backdrop-blur",
        className,
      )}
    >
      <div className="flex w-full items-center gap-1">
        <ArrowBtn label="Anterior" onClick={prev} d="m15 18-6-6 6-6" />
        <div className="relative h-5 min-w-[110px] flex-1 overflow-hidden text-center" aria-live={playing ? "off" : "polite"}>
          <AnimatePresence initial={false} custom={dir} mode="popLayout">
            <motion.span
              key={index}
              custom={dir}
              variants={{
                enter: (d: number) => ({ x: d * 24, opacity: 0 }),
                center: { x: 0, opacity: 1 },
                exit: (d: number) => ({ x: d * -24, opacity: 0 }),
              }}
              initial="enter"
              animate="center"
              exit="exit"
              transition={{ duration: 0.2, ease: [0.4, 0, 0.2, 1] }}
              className="absolute inset-0 text-[11.5px] font-semibold leading-5 text-txt-hi"
            >
              {items[index]}
              <span className="ml-1.5 font-mono text-[10px] text-txt-lo">
                {index + 1}/{n}
              </span>
            </motion.span>
          </AnimatePresence>
        </div>
        <ArrowBtn label="Próximo" onClick={next} d="m9 18 6-6-6-6" />
        <Tooltip label={playing ? "Pausar autoplay" : "Autoplay (pausa no hover/foco)"}>
          <button
            type="button"
            aria-pressed={playing}
            aria-label={playing ? "Pausar autoplay" : "Iniciar autoplay"}
            onClick={() => setPlaying((p) => !p)}
            className={cn(
              "grid h-6 w-6 place-items-center rounded-full",
              playing ? "bg-accent/20 text-accent" : "text-txt-mid hover:bg-fg/10 hover:text-txt-hi",
            )}
          >
            {playing ? Icon.pause : Icon.play}
          </button>
        </Tooltip>
      </div>
      <div className="flex items-center gap-1.5" role="tablist" aria-label="Indicadores">
        {items.map((it, i) => (
          <button
            key={it}
            type="button"
            role="tab"
            aria-label={`Ir para ${it}`}
            aria-selected={i === index}
            tabIndex={-1}
            onClick={() => go(i, i > index ? 1 : -1)}
            className="grid h-3 w-4 place-items-center"
          >
            <motion.span
              animate={{ width: i === index ? 14 : 6, opacity: i === index ? 1 : 0.45 }}
              transition={{ duration: 0.2 }}
              className={cn("block h-1.5 rounded-full", i === index ? "bg-accent" : "bg-fg")}
            />
          </button>
        ))}
      </div>
    </div>
  );
}

function ArrowBtn({ label, onClick, d }: { label: string; onClick: () => void; d: string }) {
  return (
    <button
      type="button"
      aria-label={label}
      onClick={onClick}
      className="grid h-6 w-6 place-items-center rounded-full text-txt-mid hover:bg-fg/10 hover:text-txt-hi"
    >
      <svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round">
        <path d={d} />
      </svg>
    </button>
  );
}
