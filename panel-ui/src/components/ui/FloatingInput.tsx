import { AnimatePresence, motion } from "framer-motion";
import { forwardRef, useId, useState, type InputHTMLAttributes } from "react";
import { cn } from "../../lib/cn";

export type FieldStatus = { kind: "error" | "warning" | "hint"; text: string } | null;

type Props = Omit<InputHTMLAttributes<HTMLInputElement>, "placeholder"> & {
  label: string;
  value: string;
  status?: FieldStatus;
  mono?: boolean;
};

/**
 * Input com label flutuante e mensagem inline. O erro só aparece depois que
 * o campo foi tocado (digitou ou saiu), para não acusar erro no campo vazio.
 */
export const FloatingInput = forwardRef<HTMLInputElement, Props>(function FloatingInput(
  { label, value, status, mono, className, onBlur, onChange, ...rest },
  ref,
) {
  const id = useId();
  const msgId = `${id}-msg`;
  const [touched, setTouched] = useState(false);
  const shown = status && (status.kind !== "error" || touched) ? status : null;
  const invalid = shown?.kind === "error";

  return (
    <div className={cn("min-w-0", className)}>
      <div className="relative">
        <input
          ref={ref}
          id={id}
          value={value}
          placeholder=" "
          aria-invalid={invalid || undefined}
          aria-describedby={shown ? msgId : undefined}
          onChange={(e) => {
            setTouched(true);
            onChange?.(e);
          }}
          onBlur={(e) => {
            setTouched(true);
            onBlur?.(e);
          }}
          className={cn(
            "peer block w-full rounded-xl border bg-fg/5 px-3.5 pb-2 pt-5 text-[13px] text-txt-hi transition-[border-color,box-shadow] duration-150",
            mono && "font-mono",
            invalid
              ? "border-red-400/70 focus:border-red-400 focus:shadow-[0_0_0_3px_rgba(248,113,113,0.25)]"
              : "border-fg/10 hover:border-fg/20 focus:border-accent focus:shadow-[0_0_0_3px_var(--accent-soft)]",
            "focus-visible:!outline-none",
          )}
          {...rest}
        />
        <label
          htmlFor={id}
          className={cn(
            "pointer-events-none absolute left-3.5 top-1/2 origin-left -translate-y-1/2 text-[13px] text-txt-lo transition-all duration-150",
            "peer-focus:top-2.5 peer-focus:translate-y-0 peer-focus:text-[10px] peer-focus:font-semibold peer-focus:uppercase peer-focus:tracking-wide",
            "peer-[:not(:placeholder-shown)]:top-2.5 peer-[:not(:placeholder-shown)]:translate-y-0 peer-[:not(:placeholder-shown)]:text-[10px] peer-[:not(:placeholder-shown)]:font-semibold peer-[:not(:placeholder-shown)]:uppercase peer-[:not(:placeholder-shown)]:tracking-wide",
            invalid ? "peer-focus:text-red-400" : "peer-focus:text-accent",
          )}
        >
          {label}
        </label>
      </div>
      <AnimatePresence initial={false}>
        {shown && (
          <motion.p
            key={shown.kind + shown.text}
            id={msgId}
            role={shown.kind === "error" ? "alert" : undefined}
            initial={{ opacity: 0, height: 0 }}
            animate={{ opacity: 1, height: "auto" }}
            exit={{ opacity: 0, height: 0 }}
            transition={{ duration: 0.16 }}
            className={cn(
              "overflow-hidden px-1 pt-1 text-[11px]",
              shown.kind === "error" ? "text-red-400" : shown.kind === "warning" ? "text-amber-400" : "text-txt-lo",
            )}
          >
            {shown.text}
          </motion.p>
        )}
      </AnimatePresence>
    </div>
  );
});
