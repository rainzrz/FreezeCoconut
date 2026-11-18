import pkg from "../../package.json";
import { IS_EMBEDDED } from "../bridge/useBridge";

// Servido pelo Vite (dev.bat) = http; buildado no app = https://app.local.
const IS_DEV_SERVER = window.location.protocol === "http:";

const SHORTCUTS: [string, string][] = [
  ["F5", "overlay"],
  ["F6", "fechar tudo"],
  ["ESC", "fechar painel"],
];

export function AppFooter({ lastLog, onOpenLog }: { lastLog?: string; onOpenLog: () => void }) {
  return (
    <footer className="mt-2 flex flex-wrap items-center gap-x-5 gap-y-2 border-t border-border py-5 text-[10.5px] text-txt-lo">
      <div className="flex flex-wrap items-center gap-3">
        {SHORTCUTS.map(([k, label]) => (
          <span key={k} className="inline-flex items-center gap-1.5">
            <kbd className="rounded-md border border-fg/10 bg-fg/5 px-1.5 py-0.5 font-mono text-[10px] text-txt-mid">{k}</kbd>
            {label}
          </span>
        ))}
      </div>
      <button
        type="button"
        onClick={onOpenLog}
        className="min-w-0 max-w-full truncate rounded-full px-2 py-0.5 text-left font-mono text-[10.5px] text-txt-lo hover:bg-fg/5 hover:text-txt-mid md:max-w-[420px]"
        title="Abrir log (Ctrl+L)"
      >
        ≡ {lastLog ?? "sem eventos"}
      </button>
      <div className="ml-auto flex items-center gap-3">
        {IS_DEV_SERVER && (
          <span className="rounded-full bg-amber-400/10 px-2 py-0.5 font-semibold text-amber-300">MODO DEV · HMR</span>
        )}
        {!IS_EMBEDDED && <span className="rounded-full bg-fg/5 px-2 py-0.5">fora do app · dados de exemplo</span>}
        <span className="font-mono">painel v{pkg.version}</span>
      </div>
    </footer>
  );
}
