import { useEffect, useRef } from "react";
import { Drawer } from "../components/ui/Overlay";
import { Skeleton } from "../components/ui/Skeleton";
import { EmptyState, Icon } from "../components/ui/EmptyState";
import { Button } from "../components/ui/Button";
import { useToast } from "../components/ui/Toast";

export function LogDrawer({
  open,
  onClose,
  log,
  ready,
}: {
  open: boolean;
  onClose: () => void;
  log: string[];
  ready: boolean;
}) {
  const boxRef = useRef<HTMLDivElement>(null);
  const { toast } = useToast();

  useEffect(() => {
    if (open && boxRef.current) boxRef.current.scrollTop = boxRef.current.scrollHeight;
  }, [log, open]);

  const copy = async () => {
    try {
      await navigator.clipboard.writeText(log.join("\n"));
      toast("Log copiado");
    } catch {
      toast("Não foi possível copiar");
    }
  };

  return (
    <Drawer open={open} onClose={onClose} title="Log do overlay">
      {!ready ? (
        <div className="space-y-2.5">
          <Skeleton className="h-3 w-3/4" />
          <Skeleton className="h-3 w-1/2" />
          <Skeleton className="h-3 w-2/3" />
          <Skeleton className="h-3 w-5/12" />
        </div>
      ) : log.length === 0 ? (
        <EmptyState icon={Icon.terminal} title="Sem eventos ainda" text="As mensagens do overlay (offsets, conexão com o CS2, jogadores) aparecem aqui." />
      ) : (
        <div className="flex h-full flex-col gap-3">
          <div
            ref={boxRef}
            className="min-h-0 flex-1 overflow-y-auto rounded-2xl border border-fg/10 bg-fg/5 p-3 font-mono text-[11px] leading-relaxed text-txt-mid"
          >
            {log.map((l, i) => (
              <div key={i} className="whitespace-pre-wrap break-words">
                {l}
              </div>
            ))}
          </div>
          <div className="flex justify-end">
            <Button variant="subtle" onClick={copy}>
              Copiar log
            </Button>
          </div>
        </div>
      )}
    </Drawer>
  );
}
