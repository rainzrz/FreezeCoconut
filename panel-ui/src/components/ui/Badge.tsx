import type { ReactNode } from "react";
import { cn } from "../../lib/cn";

export function Badge({
  children,
  dot,
  className,
}: {
  children: ReactNode;
  dot?: "live" | "accent";
  className?: string;
}) {
  return (
    <span
      className={cn(
        "inline-flex items-center gap-2 rounded-full glass px-3 py-1.5 text-[10.5px] font-semibold tracking-wide text-txt-mid",
        className,
      )}
    >
      {dot && (
        <span
          className={cn(
            "h-1.5 w-1.5 rounded-full",
            dot === "live" ? "bg-emerald-400 shadow-[0_0_8px_#34d399] animate-pulse" : "bg-accent shadow-[0_0_8px_var(--accent)]",
          )}
        />
      )}
      {children}
    </span>
  );
}
