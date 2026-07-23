import { cn } from "../../lib/cn";

export function SliderRow({
  label,
  value,
  min,
  max,
  step = 1,
  format,
  onChange,
}: {
  label: string;
  value: number;
  min: number;
  max: number;
  step?: number;
  format: (v: number) => string;
  onChange: (v: number) => void;
}) {
  const pct = ((value - min) / (max - min)) * 100;
  return (
    <div className="py-1.5">
      <div className="mb-2 flex items-baseline justify-between">
        <label className="text-[10.5px] font-semibold uppercase tracking-wide text-txt-mid">{label}</label>
        <span className="font-mono text-xs text-accent">{format(value)}</span>
      </div>
      <div className="relative flex h-5 items-center">
        {/* trilho */}
        <div className="absolute h-1.5 w-full rounded-full bg-white/5 border border-white/10" />
        {/* preenchido */}
        <div
          className="absolute h-1.5 rounded-full grad-accent"
          style={{ width: `${pct}%` }}
        />
        <input
          type="range"
          min={min}
          max={max}
          step={step}
          value={value}
          onChange={(e) => onChange(parseFloat(e.target.value))}
          className={cn(
            "slider-input absolute h-5 w-full cursor-pointer appearance-none bg-transparent",
          )}
        />
      </div>
    </div>
  );
}
