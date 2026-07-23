import { useEffect, useRef } from "react";
import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { Skeleton } from "../components/ui/Skeleton";

export function LogCard({ log, ready }: { log: string[]; ready: boolean }) {
  const boxRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (boxRef.current) boxRef.current.scrollTop = boxRef.current.scrollHeight;
  }, [log]);

  return (
    <Card delay={0.25}>
      <CardHeader icon="≡" title="Log" />
      <CardBody className="px-5">
        <div
          ref={boxRef}
          className="h-[150px] overflow-y-auto rounded-2xl border border-white/10 bg-black/35 p-3 font-mono text-[11px] leading-relaxed text-txt-mid"
        >
          {log.length === 0 ? (
            ready ? (
              <p className="text-txt-lo">Aguardando eventos…</p>
            ) : (
              <div className="space-y-2">
                <Skeleton className="h-3 w-3/4" />
                <Skeleton className="h-3 w-1/2" />
                <Skeleton className="h-3 w-2/3" />
              </div>
            )
          ) : (
            log.map((line, i) => (
              <div key={i} className="animate-[fadeIn_0.3s_ease]">
                {line}
              </div>
            ))
          )}
        </div>
      </CardBody>
    </Card>
  );
}
