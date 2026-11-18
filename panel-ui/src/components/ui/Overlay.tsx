import { AnimatePresence, motion } from "framer-motion";
import { useEffect, useId, useRef, type ReactNode, type RefObject } from "react";
import { createPortal } from "react-dom";
import { notifyHostOverlay } from "../../bridge/useBridge";
import { cn } from "../../lib/cn";

const FOCUSABLE =
  'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

// Modal/drawer abertos: o shell do app fica `inert` (fora do alcance do Tab e do leitor de tela).
let inertCount = 0;
function setShellInert(delta: number) {
  inertCount = Math.max(0, inertCount + delta);
  const shell = document.getElementById("app-shell");
  if (!shell) return;
  if (inertCount > 0) shell.setAttribute("inert", "");
  else shell.removeAttribute("inert");
}

// Qualquer camada que fecha com ESC (modal, drawer, menu). O host WPF fecha o app
// com ESC; enquanto houver camada aberta ele deve ignorar a tecla.
let escLayers = 0;
function trackEscLayer(delta: number) {
  const was = escLayers > 0;
  escLayers = Math.max(0, escLayers + delta);
  const now = escLayers > 0;
  if (was !== now) notifyHostOverlay(now);
}

/** Marca uma camada que consome ESC enquanto `active`. */
export function useEscLayer(active: boolean) {
  useEffect(() => {
    if (!active) return;
    trackEscLayer(1);
    return () => trackEscLayer(-1);
  }, [active]);
}

/**
 * Prende o foco dentro de `ref` enquanto ativo e devolve o foco ao elemento
 * que estava focado antes de abrir.
 */
export function useFocusTrap(ref: RefObject<HTMLElement>, active: boolean, initialFocus?: RefObject<HTMLElement>) {
  useEffect(() => {
    if (!active) return;
    const previous = document.activeElement as HTMLElement | null;
    const node = ref.current;
    setShellInert(1);

    const focusFirst = () => {
      const target = initialFocus?.current ?? node?.querySelector<HTMLElement>(FOCUSABLE) ?? node;
      target?.focus({ preventScroll: true });
    };
    const raf = requestAnimationFrame(focusFirst);

    const onKey = (e: KeyboardEvent) => {
      if (e.key !== "Tab" || !node) return;
      const items = Array.from(node.querySelectorAll<HTMLElement>(FOCUSABLE)).filter((el) => el.offsetParent !== null);
      if (items.length === 0) {
        e.preventDefault();
        return;
      }
      const first = items[0];
      const last = items[items.length - 1];
      if (e.shiftKey && document.activeElement === first) {
        e.preventDefault();
        last.focus();
      } else if (!e.shiftKey && document.activeElement === last) {
        e.preventDefault();
        first.focus();
      }
    };
    document.addEventListener("keydown", onKey);

    return () => {
      cancelAnimationFrame(raf);
      document.removeEventListener("keydown", onKey);
      setShellInert(-1);
      previous?.focus?.({ preventScroll: true });
    };
  }, [active, ref, initialFocus]);
}

export function useEscape(active: boolean, onClose: () => void) {
  useEscLayer(active);
  useEffect(() => {
    if (!active) return;
    const onKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") {
        e.stopPropagation();
        onClose();
      }
    };
    document.addEventListener("keydown", onKey, true);
    return () => document.removeEventListener("keydown", onKey, true);
  }, [active, onClose]);
}

/** Fundo do modo foco: escurece e desfoca o resto da tela. */
function Scrim({ onClick }: { onClick: () => void }) {
  return (
    <motion.div
      initial={{ opacity: 0 }}
      animate={{ opacity: 1 }}
      exit={{ opacity: 0 }}
      transition={{ duration: 0.2 }}
      onClick={onClick}
      className="fixed inset-0 z-40 backdrop-blur-[6px]"
      style={{ background: "var(--scrim)" }}
      aria-hidden
    />
  );
}

export function Modal({
  open,
  onClose,
  title,
  description,
  children,
  initialFocus,
  className,
  hideHeader,
}: {
  open: boolean;
  onClose: () => void;
  title: string;
  description?: string;
  children: ReactNode;
  initialFocus?: RefObject<HTMLElement>;
  className?: string;
  /** Para layouts próprios (ex.: command palette); o título vira só aria-label. */
  hideHeader?: boolean;
}) {
  return createPortal(
    <AnimatePresence>
      {open && (
        <ModalBody onClose={onClose} title={title} description={description} initialFocus={initialFocus} className={className} hideHeader={hideHeader}>
          {children}
        </ModalBody>
      )}
    </AnimatePresence>,
    document.body,
  );
}

function ModalBody({
  onClose,
  title,
  description,
  children,
  initialFocus,
  className,
  hideHeader,
}: {
  onClose: () => void;
  title: string;
  description?: string;
  children: ReactNode;
  initialFocus?: RefObject<HTMLElement>;
  className?: string;
  hideHeader?: boolean;
}) {
  const ref = useRef<HTMLDivElement>(null);
  const titleId = useId();
  useFocusTrap(ref, true, initialFocus);
  useEscape(true, onClose);

  return (
    <>
      <Scrim onClick={onClose} />
      <div className="pointer-events-none fixed inset-0 z-50 flex items-start justify-center overflow-y-auto p-4 pt-[12vh]">
        <motion.div
          ref={ref}
          role="dialog"
          aria-modal="true"
          aria-labelledby={hideHeader ? undefined : titleId}
          aria-label={hideHeader ? title : undefined}
          initial={{ opacity: 0, y: 12, scale: 0.97 }}
          animate={{ opacity: 1, y: 0, scale: 1 }}
          exit={{ opacity: 0, y: 8, scale: 0.98 }}
          transition={{ duration: 0.2, ease: [0.4, 0, 0.2, 1] }}
          className={cn("pointer-events-auto w-full max-w-md rounded-3xl glass-strong shadow-pop", className)}
        >
          {!hideHeader && (
            <div className="flex items-start gap-3 px-6 pt-5">
              <div className="min-w-0 flex-1">
                <h2 id={titleId} className="text-title text-txt-hi">
                  {title}
                </h2>
                {description && <p className="mt-1 text-body text-txt-mid">{description}</p>}
              </div>
              <CloseButton onClick={onClose} />
            </div>
          )}
          {children}
        </motion.div>
      </div>
    </>
  );
}

export function Drawer({
  open,
  onClose,
  title,
  children,
  width = 440,
}: {
  open: boolean;
  onClose: () => void;
  title: string;
  children: ReactNode;
  width?: number;
}) {
  return createPortal(
    <AnimatePresence>
      {open && (
        <DrawerBody onClose={onClose} title={title} width={width}>
          {children}
        </DrawerBody>
      )}
    </AnimatePresence>,
    document.body,
  );
}

function DrawerBody({ onClose, title, children, width }: { onClose: () => void; title: string; children: ReactNode; width: number }) {
  const ref = useRef<HTMLDivElement>(null);
  const titleId = useId();
  useFocusTrap(ref, true);
  useEscape(true, onClose);

  return (
    <>
      <Scrim onClick={onClose} />
      <motion.aside
        ref={ref}
        role="dialog"
        aria-modal="true"
        aria-labelledby={titleId}
        initial={{ x: "100%" }}
        animate={{ x: 0 }}
        exit={{ x: "100%" }}
        transition={{ duration: 0.26, ease: [0.4, 0, 0.2, 1] }}
        className="fixed inset-y-0 right-0 z-50 flex w-full flex-col glass-strong shadow-pop"
        style={{ maxWidth: width }}
      >
        <div className="flex items-center gap-3 border-b border-fg/5 px-5 py-4">
          <h2 id={titleId} className="flex-1 text-title text-txt-hi">
            {title}
          </h2>
          <CloseButton onClick={onClose} />
        </div>
        <div className="min-h-0 flex-1 overflow-y-auto p-5">{children}</div>
      </motion.aside>
    </>
  );
}

export function CloseButton({ onClick }: { onClick: () => void }) {
  return (
    <button
      type="button"
      onClick={onClick}
      aria-label="Fechar"
      className="grid h-8 w-8 shrink-0 place-items-center rounded-full text-txt-mid hover:bg-fg/10 hover:text-txt-hi"
    >
      <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.5" strokeLinecap="round">
        <path d="M18 6 6 18M6 6l12 12" />
      </svg>
    </button>
  );
}
