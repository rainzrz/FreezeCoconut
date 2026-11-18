import { AnimatePresence, motion } from "framer-motion";
import { cloneElement, useId, useRef, useState, type ReactElement } from "react";
import { createPortal } from "react-dom";

const SHOW_DELAY_MS = 350;

/**
 * Tooltip acessível: aparece no hover (com atraso) e no foco por teclado,
 * some ao sair, ao perder o foco ou com ESC. Renderiza em portal para não ser
 * cortado por containers com overflow-hidden.
 */
export function Tooltip({
  label,
  children,
  side = "top",
}: {
  label: string;
  children: ReactElement;
  side?: "top" | "bottom";
}) {
  const id = useId();
  const [pos, setPos] = useState<{ x: number; y: number } | null>(null);
  const timer = useRef<number>();
  const anchor = useRef<HTMLElement | null>(null);

  const show = (el: HTMLElement, delay: number) => {
    anchor.current = el;
    window.clearTimeout(timer.current);
    timer.current = window.setTimeout(() => {
      const r = el.getBoundingClientRect();
      setPos({ x: r.left + r.width / 2, y: side === "top" ? r.top - 8 : r.bottom + 8 });
    }, delay);
  };
  const hide = () => {
    window.clearTimeout(timer.current);
    setPos(null);
  };

  const p = children.props as Record<string, unknown>;
  const call = (name: string, e: unknown) => (p[name] as ((e: unknown) => void) | undefined)?.(e);

  const child = cloneElement(children, {
    "aria-describedby": pos ? id : undefined,
    onMouseEnter: (e: React.MouseEvent<HTMLElement>) => {
      call("onMouseEnter", e);
      show(e.currentTarget, SHOW_DELAY_MS);
    },
    onMouseLeave: (e: React.MouseEvent) => {
      call("onMouseLeave", e);
      hide();
    },
    onFocus: (e: React.FocusEvent<HTMLElement>) => {
      call("onFocus", e);
      if (e.currentTarget.matches(":focus-visible")) show(e.currentTarget, 0);
    },
    onBlur: (e: React.FocusEvent) => {
      call("onBlur", e);
      hide();
    },
    onKeyDown: (e: React.KeyboardEvent) => {
      call("onKeyDown", e);
      if (e.key === "Escape") hide();
    },
    onPointerDown: (e: React.PointerEvent) => {
      call("onPointerDown", e);
      hide();
    },
  } as Record<string, unknown>);

  return (
    <>
      {child}
      {createPortal(
        <AnimatePresence>
          {pos && (
            <motion.div
              key="tip"
              initial={{ opacity: 0 }}
              animate={{ opacity: 1 }}
              exit={{ opacity: 0 }}
              transition={{ duration: 0.14 }}
              style={{ left: pos.x, top: pos.y }}
              className={`pointer-events-none fixed z-[60] -translate-x-1/2 ${side === "top" ? "-translate-y-full" : ""}`}
            >
              <motion.div
                id={id}
                role="tooltip"
                initial={{ y: side === "top" ? 4 : -4 }}
                animate={{ y: 0 }}
                transition={{ duration: 0.14 }}
                className="whitespace-nowrap rounded-lg bg-[rgb(var(--txt-hi))] px-2.5 py-1 text-[11px] font-medium text-[rgb(var(--bg))] shadow-pop"
              >
                {label}
              </motion.div>
            </motion.div>
          )}
        </AnimatePresence>,
        document.body,
      )}
    </>
  );
}
