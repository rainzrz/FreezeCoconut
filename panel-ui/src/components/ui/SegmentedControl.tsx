import { motion } from "framer-motion";
import { cn } from "../../lib/cn";

export function SegmentedControl({
  options,
  value,
  onChange,
}: {
  options: string[];
  value: number;
  onChange: (i: number) => void;
}) {
  return (
    <div className="grid gap-1 rounded-xl glass p-1" style={{ gridTemplateColumns: `repeat(${options.length}, 1fr)` }}>
      {options.map((opt, i) => (
        <button
          key={opt}
          type="button"
          onClick={() => onChange(i)}
          className={cn(
            "relative rounded-lg px-2 py-2 text-xs transition-colors duration-150",
            value === i ? "text-txt-hi" : "text-txt-mid hover:text-txt-hi",
          )}
        >
          {value === i && (
            <motion.span
              layoutId="seg-active"
              className="absolute inset-0 rounded-lg bg-white/10 shadow-[0_2px_8px_rgba(0,0,0,0.3)]"
              transition={{ type: "spring", stiffness: 500, damping: 35 }}
            />
          )}
          <span className="relative">{opt}</span>
        </button>
      ))}
    </div>
  );
}
