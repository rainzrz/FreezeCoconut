import { motion } from "framer-motion";
import { cn } from "../../lib/cn";

export function ToggleRow({
  label,
  checked,
  onChange,
}: {
  label: string;
  checked: boolean;
  onChange: (v: boolean) => void;
}) {
  return (
    <button
      type="button"
      onClick={() => onChange(!checked)}
      className={cn(
        "group flex w-full items-center justify-between rounded-xl px-3 py-2.5",
        "transition-colors duration-200 hover:bg-fg/5",
      )}
    >
      <span className="text-[13.5px] text-txt-hi">{label}</span>
      <span className="flex items-center gap-3">
        <span
          className={cn(
            "relative h-6 w-11 rounded-full border transition-colors duration-200",
            checked ? "border-accent bg-accent/20" : "border-fg/10 bg-fg/5",
          )}
        >
          <motion.span
            layout
            transition={{ type: "spring", stiffness: 500, damping: 30 }}
            className={cn(
              "absolute top-[3px] h-[18px] w-[18px] rounded-full bg-white shadow-[0_1px_3px_rgba(0,0,0,0.35)]",
              checked ? "left-[23px] shadow-[0_0_12px_var(--accent)]" : "left-[3px]",
            )}
          />
        </span>
        <span
          className={cn(
            "w-8 text-right font-mono text-[10px] font-bold",
            checked ? "text-accent" : "text-txt-lo",
          )}
        >
          {checked ? "ON" : "OFF"}
        </span>
      </span>
    </button>
  );
}
