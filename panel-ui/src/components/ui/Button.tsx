import { motion } from "framer-motion";
import type { ReactNode } from "react";
import { cn } from "../../lib/cn";

type Variant = "primary" | "ghost" | "subtle";

export function Button({
  children,
  onClick,
  variant = "primary",
  className,
  disabled,
}: {
  children: ReactNode;
  onClick?: () => void;
  variant?: Variant;
  className?: string;
  disabled?: boolean;
}) {
  const base =
    "inline-flex items-center justify-center gap-2 rounded-full px-4 py-2.5 text-[12.5px] font-semibold transition-all duration-200 focus:outline-none disabled:opacity-40 disabled:pointer-events-none";
  const variants: Record<Variant, string> = {
    primary: "grad-accent text-[color:var(--accent-fg)] hover:shadow-glow",
    ghost: "glass text-txt-mid hover:text-txt-hi hover:border-white/20",
    subtle: "bg-white/5 text-txt-hi hover:bg-white/10",
  };
  return (
    <motion.button
      type="button"
      whileHover={{ y: -1 }}
      whileTap={{ scale: 0.97 }}
      disabled={disabled}
      onClick={onClick}
      className={cn(base, variants[variant], className)}
    >
      {children}
    </motion.button>
  );
}
