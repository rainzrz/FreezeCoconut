import { cn } from "../../lib/cn";

export function Skeleton({ className }: { className?: string }) {
  return (
    <div
      className={cn(
        "animate-pulse rounded-lg bg-gradient-to-r from-fg/5 via-fg/10 to-fg/5 bg-[length:200%_100%]",
        className,
      )}
    />
  );
}
