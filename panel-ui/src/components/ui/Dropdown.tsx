import { AnimatePresence, motion } from "framer-motion";
import { useEffect, useId, useLayoutEffect, useRef, useState, type ReactNode } from "react";
import { createPortal } from "react-dom";
import { cn } from "../../lib/cn";
import { useEscape } from "./Overlay";

export type MenuItem =
  | { kind?: "item"; label: string; hint?: string; icon?: ReactNode; checked?: boolean; onSelect: () => void }
  | { kind: "separator" }
  | { kind: "heading"; label: string };

export function Dropdown({
  label,
  trigger,
  items,
  align = "end",
}: {
  /** Nome acessível do botão. */
  label: string;
  trigger: ReactNode;
  items: MenuItem[];
  align?: "start" | "end";
}) {
  const [open, setOpen] = useState(false);
  const [pos, setPos] = useState({ top: 0, left: 0, right: 0 });
  const btnRef = useRef<HTMLButtonElement>(null);
  const menuRef = useRef<HTMLDivElement>(null);
  const menuId = useId();

  const close = (refocus = true) => {
    setOpen(false);
    if (refocus) btnRef.current?.focus();
  };
  useEscape(open, () => close());

  useLayoutEffect(() => {
    if (!open || !btnRef.current) return;
    const r = btnRef.current.getBoundingClientRect();
    setPos({ top: r.bottom + 8, left: r.left, right: window.innerWidth - r.right });
  }, [open]);

  useEffect(() => {
    if (!open) return;
    const onDown = (e: PointerEvent) => {
      const t = e.target as Node;
      if (!menuRef.current?.contains(t) && !btnRef.current?.contains(t)) close(false);
    };
    const onResize = () => close(false);
    document.addEventListener("pointerdown", onDown);
    window.addEventListener("resize", onResize);
    requestAnimationFrame(() => menuRef.current?.querySelector<HTMLElement>('[role^="menuitem"]')?.focus());
    return () => {
      document.removeEventListener("pointerdown", onDown);
      window.removeEventListener("resize", onResize);
    };
  }, [open]);

  const onMenuKey = (e: React.KeyboardEvent) => {
    const els = Array.from(menuRef.current?.querySelectorAll<HTMLElement>('[role^="menuitem"]') ?? []);
    const i = els.indexOf(document.activeElement as HTMLElement);
    const go = (n: number) => {
      e.preventDefault();
      els[(n + els.length) % els.length]?.focus();
    };
    if (e.key === "ArrowDown") go(i + 1);
    else if (e.key === "ArrowUp") go(i - 1);
    else if (e.key === "Home") go(0);
    else if (e.key === "End") go(els.length - 1);
    else if (e.key === "Tab") close(false);
  };

  return (
    <>
      <button
        ref={btnRef}
        type="button"
        aria-label={label}
        aria-haspopup="menu"
        aria-expanded={open}
        aria-controls={open ? menuId : undefined}
        onClick={() => setOpen((o) => !o)}
        onKeyDown={(e) => {
          if (e.key === "ArrowDown" && !open) {
            e.preventDefault();
            setOpen(true);
          }
        }}
        className={cn(
          "grid h-9 min-w-9 place-items-center rounded-full px-2 text-txt-mid hover:bg-fg/10 hover:text-txt-hi",
          open && "bg-fg/10 text-txt-hi",
        )}
      >
        {trigger}
      </button>
      {createPortal(
        <AnimatePresence>
          {open && (
            <motion.div
              ref={menuRef}
              id={menuId}
              role="menu"
              aria-label={label}
              onKeyDown={onMenuKey}
              initial={{ opacity: 0, y: -6, scale: 0.97 }}
              animate={{ opacity: 1, y: 0, scale: 1 }}
              exit={{ opacity: 0, y: -4, scale: 0.98 }}
              transition={{ duration: 0.16, ease: [0.4, 0, 0.2, 1] }}
              style={align === "end" ? { top: pos.top, right: pos.right } : { top: pos.top, left: pos.left }}
              className={cn(
                "fixed z-50 min-w-[230px] rounded-2xl glass-strong p-1.5 shadow-pop",
                align === "end" ? "origin-top-right" : "origin-top-left",
              )}
            >
              {items.map((it, i) =>
                it.kind === "separator" ? (
                  <div key={i} role="separator" className="my-1 h-px bg-fg/10" />
                ) : it.kind === "heading" ? (
                  <div key={i} className="px-3 pb-1 pt-2 text-label uppercase text-txt-lo">
                    {it.label}
                  </div>
                ) : (
                  <button
                    key={i}
                    type="button"
                    role={it.checked === undefined ? "menuitem" : "menuitemradio"}
                    aria-checked={it.checked}
                    tabIndex={-1}
                    onClick={() => {
                      close();
                      it.onSelect();
                    }}
                    className="flex w-full items-center gap-2.5 rounded-xl px-3 py-2 text-left text-[12.5px] text-txt-hi hover:bg-fg/10 focus-visible:bg-fg/10"
                  >
                    <span className="grid w-4 place-items-center text-txt-mid">{it.checked ? "✓" : it.icon}</span>
                    <span className="flex-1">{it.label}</span>
                    {it.hint && <kbd className="font-mono text-[10px] text-txt-lo">{it.hint}</kbd>}
                  </button>
                ),
              )}
            </motion.div>
          )}
        </AnimatePresence>,
        document.body,
      )}
    </>
  );
}
