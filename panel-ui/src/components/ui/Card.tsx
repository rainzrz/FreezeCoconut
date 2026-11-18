import { AnimatePresence, motion } from "framer-motion";
import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import { cn } from "../../lib/cn";

// Um Card com `id` é recolhível: começa fechado (a menos que defaultOpen) e
// lembra o último estado por card no localStorage deste painel.
interface CardState {
  collapsible: boolean;
  open: boolean;
  toggle: () => void;
}
const CardCtx = createContext<CardState>({ collapsible: false, open: true, toggle: () => {} });

const storageKey = (id: string) => `fc.v2.card.${id}.open`;

function readOpen(id: string, fallback: boolean): boolean {
  try {
    const v = localStorage.getItem(storageKey(id));
    return v === null ? fallback : v === "1";
  } catch {
    return fallback;
  }
}
function writeOpen(id: string, open: boolean) {
  try {
    localStorage.setItem(storageKey(id), open ? "1" : "0");
  } catch {
    /* storage indisponível: só não lembra */
  }
}

const ALL_CARDS_EVENT = "fc:cards";

/** Abre ou fecha todos os cards recolhíveis (botões do header). */
export function setAllCards(open: boolean) {
  window.dispatchEvent(new CustomEvent<boolean>(ALL_CARDS_EVENT, { detail: open }));
}

const ONE_CARD_EVENT = "fc:card-open";

/** Abre um card pelo id e rola suavemente até ele (command palette). */
export function revealCard(id: string) {
  window.dispatchEvent(new CustomEvent<string>(ONE_CARD_EVENT, { detail: id }));
  requestAnimationFrame(() =>
    document.getElementById(`card-${id}`)?.scrollIntoView({ behavior: "smooth", block: "start" }),
  );
}

export function Card({
  children,
  className,
  delay = 0,
  id,
  defaultOpen = true,
}: {
  children: ReactNode;
  className?: string;
  delay?: number;
  /** Se definido, o card vira recolhível e o estado é lembrado com essa chave. */
  id?: string;
  defaultOpen?: boolean;
}) {
  const collapsible = !!id;
  const [open, setOpen] = useState(() => (id ? readOpen(id, defaultOpen) : true));
  useEffect(() => {
    if (!id) return;
    const onAll = (e: Event) => {
      const next = (e as CustomEvent<boolean>).detail;
      setOpen(next);
      writeOpen(id, next);
    };
    const onOne = (e: Event) => {
      if ((e as CustomEvent<string>).detail !== id) return;
      setOpen(true);
      writeOpen(id, true);
    };
    window.addEventListener(ALL_CARDS_EVENT, onAll);
    window.addEventListener(ONE_CARD_EVENT, onOne);
    return () => {
      window.removeEventListener(ALL_CARDS_EVENT, onAll);
      window.removeEventListener(ONE_CARD_EVENT, onOne);
    };
  }, [id]);

  const toggle = () => {
    if (!id) return;
    setOpen((o) => {
      writeOpen(id, !o);
      return !o;
    });
  };

  return (
    <CardCtx.Provider value={{ collapsible, open, toggle }}>
      <motion.section
        id={id ? `card-${id}` : undefined}
        initial={{ opacity: 0, y: 14 }}
        animate={{ opacity: 1, y: 0, transition: { duration: 0.4, delay, ease: [0.4, 0, 0.2, 1] } }}
        whileHover={{ y: -3, transition: { duration: 0.2, ease: [0.4, 0, 0.2, 1] } }}
        className={cn(
          "relative scroll-mt-24 overflow-hidden rounded-2xl border border-border bg-surface shadow-card",
          "transition-[box-shadow,border-color] duration-200 hover:border-fg/15 hover:shadow-card-hover",
          className,
        )}
      >
        {children}
      </motion.section>
    </CardCtx.Provider>
  );
}

export function CardHeader({
  icon,
  title,
  subtitle,
  extra,
  summary,
}: {
  icon?: ReactNode;
  title: string;
  /** Linha secundária sempre visível (ex.: "Inimigos, aliados e overlay"). */
  subtitle?: ReactNode;
  extra?: ReactNode;
  /** Resumo mostrado só com o card fechado (ex.: "3/10 ativos"). */
  summary?: ReactNode;
}) {
  const { collapsible, open, toggle } = useContext(CardCtx);

  const content = (
    <>
      {icon && (
        <span className="grid h-9 w-9 shrink-0 place-items-center rounded-xl border border-border bg-surface2 text-sm text-txt-hi">
          {icon}
        </span>
      )}
      <span className="flex min-w-0 flex-1 flex-col items-start text-left">
        <h3 className="w-full truncate text-title text-txt-hi">{title}</h3>
        {subtitle && <span className="w-full truncate text-caption text-txt-lo">{subtitle}</span>}
        <AnimatePresence initial={false}>
          {collapsible && !open && summary && (
            <motion.span
              key="summary"
              initial={{ opacity: 0, height: 0 }}
              animate={{ opacity: 1, height: "auto" }}
              exit={{ opacity: 0, height: 0 }}
              transition={{ duration: 0.18 }}
              className="w-full truncate font-mono text-[10.5px] text-accent"
            >
              {summary}
            </motion.span>
          )}
        </AnimatePresence>
      </span>
    </>
  );

  if (!collapsible) {
    return (
      <div className="flex items-center gap-3 px-5 py-4">
        {content}
        {extra}
      </div>
    );
  }

  return (
    <div className="flex items-center gap-3 px-5 py-4">
      <button
        type="button"
        onClick={toggle}
        aria-expanded={open}
        className="flex min-w-0 flex-1 items-center gap-3"
      >
        {content}
      </button>
      {open && extra}
      <button
        type="button"
        onClick={toggle}
        aria-label={open ? "Recolher" : "Expandir"}
        className="grid h-7 w-7 shrink-0 place-items-center rounded-full text-txt-mid transition-colors hover:bg-fg/10 hover:text-txt-hi"
      >
        <motion.svg
          animate={{ rotate: open ? 180 : 0 }}
          transition={{ duration: 0.2 }}
          width="14"
          height="14"
          viewBox="0 0 24 24"
          fill="none"
          stroke="currentColor"
          strokeWidth="2.5"
          strokeLinecap="round"
          strokeLinejoin="round"
        >
          <path d="m6 9 6 6 6-6" />
        </motion.svg>
      </button>
    </div>
  );
}

export function CardBody({ children, className }: { children: ReactNode; className?: string }) {
  const { collapsible, open } = useContext(CardCtx);
  const body = <div className={cn("px-4 pb-4", className)}>{children}</div>;
  if (!collapsible) return body;

  return (
    <AnimatePresence initial={false}>
      {open && (
        <motion.div
          key="body"
          initial={{ height: 0, opacity: 0 }}
          animate={{ height: "auto", opacity: 1 }}
          exit={{ height: 0, opacity: 0 }}
          transition={{ duration: 0.22, ease: [0.4, 0, 0.2, 1] }}
          className="overflow-hidden"
        >
          {body}
        </motion.div>
      )}
    </AnimatePresence>
  );
}
