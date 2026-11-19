import { AnimatePresence, motion } from "framer-motion";
import { useMemo, useState, type ReactNode } from "react";
import { Dropdown } from "../components/ui/Dropdown";
import { EmptyState } from "../components/ui/EmptyState";
import { Icons } from "../components/ui/icons";
import { Modal } from "../components/ui/Overlay";
import { Skeleton } from "../components/ui/Skeleton";
import { useToast } from "../components/ui/Toast";
import { cn } from "../lib/cn";
import { vkToLabel } from "../lib/keys";
import type { Bridge } from "../features/types";

export function PageHeader({ title, subtitle, actions }: { title: string; subtitle: string; actions?: ReactNode }) {
  return (
    <div className="mb-6 flex flex-wrap items-end justify-between gap-4 short:mb-4">
      <div className="min-w-0">
        <h1 className="text-[26px] font-bold leading-tight tracking-tight text-txt-hi">{title}</h1>
        <p className="mt-1 text-[13.5px] text-txt-lo">{subtitle}</p>
      </div>
      {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
    </div>
  );
}

export function GhostButton({ onClick, children, icon }: { onClick: () => void; children: ReactNode; icon?: ReactNode }) {
  return (
    <button
      type="button"
      onClick={onClick}
      className="inline-flex h-9 items-center gap-2 rounded-xl border border-border bg-surface px-3.5 text-[13px] text-txt-mid hover:border-fg/15 hover:text-txt-hi"
    >
      {icon}
      {children}
    </button>
  );
}

/** Card de KPI. `highlight` = o card laranja de destaque da referência. */
export function StatCard({
  highlight,
  icon,
  title,
  subtitle,
  value,
  delta,
  link,
  menu,
}: {
  highlight?: boolean;
  icon: ReactNode;
  title: string;
  subtitle: string;
  value: ReactNode;
  delta?: { text: string; tone: "up" | "down" | "muted" };
  link: { label: string; onClick: () => void };
  menu?: ReactNode;
}) {
  return (
    <motion.div
      whileHover={{ y: -3 }}
      transition={{ duration: 0.2 }}
      className={cn(
        "relative flex min-h-[156px] flex-col overflow-hidden rounded-2xl border p-5 transition-shadow duration-200",
        highlight
          ? "border-transparent grad-accent text-[color:var(--accent-fg)] shadow-[0_14px_40px_var(--accent-soft)]"
          : "border-border bg-surface shadow-card hover:border-fg/15 hover:shadow-card-hover",
      )}
    >
      {highlight && <div className="pointer-events-none absolute -right-10 -top-16 h-44 w-44 rounded-full bg-white/10 blur-2xl" />}
      <div className="relative flex items-start gap-3">
        <span
          className={cn(
            "grid h-10 w-10 shrink-0 place-items-center rounded-xl",
            highlight ? "bg-white/20" : "border border-border bg-surface2 text-txt-hi",
          )}
        >
          {icon}
        </span>
        <div className="min-w-0 flex-1">
          <div className={cn("truncate text-[14px] font-semibold", highlight ? "" : "text-txt-hi")}>{title}</div>
          <div className={cn("truncate text-[12px]", highlight ? "opacity-80" : "text-txt-lo")}>{subtitle}</div>
        </div>
        {menu}
      </div>
      <div className={cn("relative mt-4 text-[28px] font-bold leading-none tracking-tight", highlight ? "" : "text-txt-hi")}>{value}</div>
      {delta && (
        <div
          className={cn(
            "relative mt-2 text-[12px] font-medium",
            highlight ? "opacity-90" : delta.tone === "up" ? "text-emerald-400" : delta.tone === "down" ? "text-rose-400" : "text-txt-lo",
          )}
        >
          {delta.text}
        </div>
      )}
      <button
        type="button"
        onClick={link.onClick}
        className={cn(
          "group relative mt-auto inline-flex w-fit items-center gap-1.5 pt-4 text-[13px] font-medium",
          highlight ? "opacity-95 hover:opacity-100" : "text-txt-mid hover:text-txt-hi",
        )}
      >
        {link.label}
        <span className="transition-transform duration-200 group-hover:translate-x-0.5">{Icons.arrowRight}</span>
      </button>
    </motion.div>
  );
}

// ── Atividade (linhas do log do overlay) ──

type Kind = "Info" | "Aviso" | "Erro";
const KINDS: Kind[] = ["Info", "Aviso", "Erro"];

/** Classifica a linha só por palavras literais do próprio log. */
function kindOf(text: string): Kind {
  if (/\b(erro|falha|falhou|exception)\b/i.test(text)) return "Erro";
  if (/\b(aviso|warn|mantendo|sem jogo|nao encontrad|não encontrad|minimizado)\b/i.test(text)) return "Aviso";
  return "Info";
}

function parse(line: string) {
  const m = /^(\d{2}:\d{2}:\d{2})\s+(.*)$/.exec(line);
  const time = m ? m[1] : "—";
  const text = m ? m[2] : line;
  return { time, text, kind: kindOf(text) };
}

export function ActivityTable({
  bridge,
  limit,
  title = "Atividade recente",
  subtitle,
  onSeeAll,
}: {
  bridge: Bridge;
  limit?: number;
  title?: string;
  subtitle?: string;
  onSeeAll?: () => void;
}) {
  const { log, ready } = bridge;
  const { toast } = useToast();
  const [query, setQuery] = useState("");
  const [filter, setFilter] = useState<Kind | "Todos">("Todos");

  const rows = useMemo(() => {
    const q = query.trim().toLowerCase();
    const all = log.map(parse).reverse(); // mais recente primeiro
    const f = all.filter((r) => (filter === "Todos" || r.kind === filter) && (!q || r.text.toLowerCase().includes(q)));
    return limit ? f.slice(0, limit) : f;
  }, [log, query, filter, limit]);

  const copy = async (text: string) => {
    try {
      await navigator.clipboard.writeText(text);
      toast("Copiado");
    } catch {
      toast("Não foi possível copiar");
    }
  };

  return (
    <div className="overflow-hidden rounded-2xl border border-border bg-surface shadow-card">
      <div className="flex flex-wrap items-center gap-3 px-5 pb-3 pt-5">
        <div className="min-w-0 flex-1">
          <h3 className="text-[17px] font-semibold text-txt-hi">{title}</h3>
          {subtitle && <p className="text-caption text-txt-lo">{subtitle}</p>}
        </div>
        <label className="flex h-9 w-full items-center gap-2 rounded-xl border border-border bg-surface2 px-3 text-txt-lo focus-within:border-accent sm:w-56">
          {Icons.search}
          <input
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            placeholder="Buscar"
            aria-label="Buscar na atividade"
            className="min-w-0 flex-1 bg-transparent text-[13px] text-txt-hi placeholder:text-txt-lo focus-visible:!shadow-none focus-visible:!outline-none"
          />
        </label>
        <Dropdown
          label="Filtrar por tipo"
          trigger={
            <span className="inline-flex h-9 items-center gap-2 rounded-xl border border-border px-3 text-[13px] text-txt-mid">
              {filter === "Todos" ? "Filtro" : filter} {Icons.filter}
            </span>
          }
          items={[
            { label: "Todos", checked: filter === "Todos", onSelect: () => setFilter("Todos") },
            ...KINDS.map((k) => ({ label: k, checked: filter === k, onSelect: () => setFilter(k) })),
          ]}
        />
      </div>

      <div className="overflow-x-auto">
        <table className="w-full min-w-[520px] text-left text-[13px]">
          <thead>
            <tr className="border-b border-border text-[12.5px] text-txt-lo">
              <th className="px-5 py-2.5 font-medium">Evento</th>
              <th className="w-28 px-3 py-2.5 font-medium">Hora</th>
              <th className="w-28 px-3 py-2.5 font-medium">Tipo</th>
              <th className="w-12 px-3 py-2.5" aria-label="Ações" />
            </tr>
          </thead>
          <tbody>
            {!ready &&
              Array.from({ length: 4 }, (_, i) => (
                <tr key={i} className="border-b border-border">
                  <td className="px-5 py-3.5"><Skeleton className="h-3 w-3/4" /></td>
                  <td className="px-3"><Skeleton className="h-3 w-14" /></td>
                  <td className="px-3"><Skeleton className="h-3 w-12" /></td>
                  <td />
                </tr>
              ))}
            <AnimatePresence initial={false}>
              {ready &&
                rows.map((r, i) => (
                  <motion.tr
                    key={`${r.time}-${r.text}-${i}`}
                    initial={{ opacity: 0, y: -4 }}
                    animate={{ opacity: 1, y: 0 }}
                    exit={{ opacity: 0 }}
                    transition={{ duration: 0.18 }}
                    className="group border-b border-border last:border-0 hover:bg-fg/[0.025]"
                  >
                    <td className="max-w-0 px-5 py-3">
                      <div className="flex items-center gap-3">
                        <span className={cn("grid h-7 w-7 shrink-0 place-items-center rounded-lg", toneBg(r.kind))}>{Icons.terminal}</span>
                        <span className="truncate text-txt-hi" title={r.text}>{r.text}</span>
                      </div>
                    </td>
                    <td className="px-3 font-mono text-[12px] text-txt-mid">{r.time}</td>
                    <td className="px-3">
                      <span className={cn("inline-flex items-center gap-1.5 text-[12.5px] font-medium", toneText(r.kind))}>
                        <span className="h-1.5 w-1.5 rounded-full bg-current" />
                        {r.kind}
                      </span>
                    </td>
                    <td className="px-3 text-right">
                      <button
                        type="button"
                        aria-label="Copiar linha"
                        onClick={() => copy(`${r.time}  ${r.text}`)}
                        className="grid h-7 w-7 place-items-center rounded-lg text-txt-lo opacity-0 hover:bg-fg/10 hover:text-txt-hi focus-visible:opacity-100 group-hover:opacity-100"
                      >
                        {Icons.copy}
                      </button>
                    </td>
                  </motion.tr>
                ))}
            </AnimatePresence>
          </tbody>
        </table>
      </div>

      {ready && rows.length === 0 && (
        <div className="p-5">
          <EmptyState
            icon={Icons.terminal}
            title={log.length ? "Nada encontrado" : "Sem eventos ainda"}
            text={log.length ? "Ajuste a busca ou o filtro." : "Offsets, conexão com o CS2 e jogadores detectados aparecem aqui."}
            action={log.length ? { label: "Limpar filtros", onClick: () => { setQuery(""); setFilter("Todos"); } } : undefined}
          />
        </div>
      )}
      {onSeeAll && ready && log.length > (limit ?? 0) && (
        <button type="button" onClick={onSeeAll} className="group flex w-full items-center justify-center gap-1.5 border-t border-border py-3 text-[13px] text-txt-mid hover:text-txt-hi">
          Ver toda a atividade <span className="transition-transform group-hover:translate-x-0.5">{Icons.arrowRight}</span>
        </button>
      )}
    </div>
  );
}

const toneText = (k: Kind) => (k === "Erro" ? "text-rose-400" : k === "Aviso" ? "text-amber-400" : "text-emerald-400");
const toneBg = (k: Kind) => (k === "Erro" ? "bg-rose-400/10 text-rose-400" : k === "Aviso" ? "bg-amber-400/10 text-amber-400" : "bg-accent/10 text-accent");

// ── Atalhos ──

export function ShortcutsModal({ open, onClose, bridge }: { open: boolean; onClose: () => void; bridge: Bridge }) {
  const fixed: [string, string][] = [
    ["F5", "Liga/desliga o overlay"],
    ["F6", "Fecha overlay e app"],
    ["Ctrl K", "Paleta de comandos"],
    ["Ctrl L", "Atividade (log)"],
    ["Ctrl 1–8", "Ir para as páginas da barra lateral"],
    ["Alt ← / Alt →", "Voltar / avançar página"],
    ["ESC", "Fecha a camada aberta; sem camada, fecha o painel"],
  ];
  const user = bridge.settings.hotkeys.filter((h) => h.enabled && h.vk);
  return (
    <Modal open={open} onClose={onClose} title="Atalhos de teclado" description="Painel e teclas globais configuradas" className="max-w-lg">
      <div className="max-h-[60vh] space-y-5 overflow-y-auto px-6 pb-6 pt-4">
        <ShortcutList rows={fixed} />
        <div>
          <div className="mb-2 text-label uppercase text-txt-lo">Hotkeys globais</div>
          {user.length ? (
            <ShortcutList rows={user.map((h) => [vkToLabel(h.vk), bridge.meta.hotkeyActions[h.action] ?? `Ação ${h.action}`])} />
          ) : (
            <p className="text-caption text-txt-lo">Nenhuma hotkey ativa.</p>
          )}
        </div>
      </div>
    </Modal>
  );
}

function ShortcutList({ rows }: { rows: [string, string][] }) {
  return (
    <div className="divide-y divide-border rounded-xl border border-border">
      {rows.map(([k, label]) => (
        <div key={k + label} className="flex items-center justify-between gap-4 px-3.5 py-2.5">
          <span className="text-[13px] text-txt-mid">{label}</span>
          <kbd className="shrink-0 rounded-md border border-border bg-surface2 px-2 py-0.5 font-mono text-[11px] text-txt-hi">{k}</kbd>
        </div>
      ))}
    </div>
  );
}
