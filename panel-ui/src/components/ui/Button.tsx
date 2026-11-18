import { motion } from "framer-motion";
import { forwardRef, type ReactNode } from "react";
import { cn } from "../../lib/cn";

type Variant = "primary" | "ghost" | "subtle" | "danger";

export const Button = forwardRef<
  HTMLButtonElement,
  {
    children: ReactNode;
    onClick?: () => void;
    variant?: Variant;
    className?: string;
    disabled?: boolean;
    type?: "button" | "submit";
  }
>(function Button({ children, onClick, variant = "primary", className, disabled, type = "button" }, ref) {
  const base =
    "inline-flex items-center justify-center gap-2 rounded-full px-4 py-2.5 text-[12.5px] font-semibold transition-all duration-200 disabled:opacity-40 disabled:pointer-events-none";
  const variants: Record<Variant, string> = {
    primary: "grad-accent text-[color:var(--accent-fg)] hover:shadow-glow",
    ghost: "glass text-txt-mid hover:text-txt-hi hover:border-fg/20",
    subtle: "bg-fg/5 text-txt-hi hover:bg-fg/10",
    danger: "bg-red-500/90 text-white hover:bg-red-500 hover:shadow-[0_0_24px_rgba(239,68,68,0.35)]",
  };
  return (
    <motion.button
      ref={ref}
      type={type}
      whileHover={{ y: -1 }}
      whileTap={{ scale: 0.97 }}
      transition={{ duration: 0.15 }}
      disabled={disabled}
      onClick={onClick}
      className={cn(base, variants[variant], className)}
    >
      {children}
    </motion.button>
  );
});
