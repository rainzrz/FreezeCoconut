import { motion } from "framer-motion";
import type { ReactNode } from "react";
import { cn } from "../../lib/cn";

export function Card({
  children,
  className,
  delay = 0,
}: {
  children: ReactNode;
  className?: string;
  delay?: number;
}) {
  return (
    <motion.section
      initial={{ opacity: 0, y: 14 }}
      animate={{ opacity: 1, y: 0 }}
      transition={{ duration: 0.4, delay, ease: [0.4, 0, 0.2, 1] }}
      className={cn(
        "relative rounded-3xl glass shadow-card overflow-hidden",
        "transition-shadow duration-300 hover:shadow-glow",
        className,
      )}
    >
      {/* sheen highlight no topo */}
      <div className="pointer-events-none absolute inset-x-0 top-0 h-px bg-gradient-to-r from-transparent via-white/25 to-transparent" />
      {children}
    </motion.section>
  );
}

export function CardHeader({ icon, title, extra }: { icon?: ReactNode; title: string; extra?: ReactNode }) {
  return (
    <div className="flex items-center gap-3 px-5 py-4">
      {icon && (
        <span className="grid h-8 w-8 place-items-center rounded-xl glass text-accent text-sm">
          {icon}
        </span>
      )}
      <h3 className="flex-1 text-[15px] font-semibold text-txt-hi">{title}</h3>
      {extra}
    </div>
  );
}

export function CardBody({ children, className }: { children: ReactNode; className?: string }) {
  return <div className={cn("px-4 pb-4", className)}>{children}</div>;
}
