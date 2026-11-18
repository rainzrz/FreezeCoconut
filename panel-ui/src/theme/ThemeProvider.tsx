import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import { applyPalette, derivePalette, DEFAULT_ACCENT } from "./palette";

export type ThemeMode = "dark" | "light" | "system";
export type ResolvedTheme = "dark" | "light";

interface ThemeCtx {
  accent: string;
  setAccent: (hex: string) => void;
  mode: ThemeMode;
  resolved: ResolvedTheme;
  setMode: (m: ThemeMode) => void;
}

const Ctx = createContext<ThemeCtx>({
  accent: DEFAULT_ACCENT,
  setAccent: () => {},
  mode: "dark",
  resolved: "dark",
  setMode: () => {},
});

const MODE_KEY = "fc.theme.mode";

function readMode(): ThemeMode {
  try {
    // ?theme=light|dark|system tem prioridade (útil no navegador durante o dev).
    const v = new URLSearchParams(window.location.search).get("theme") ?? localStorage.getItem(MODE_KEY);
    return v === "light" || v === "system" || v === "dark" ? v : "dark";
  } catch {
    return "dark";
  }
}

function systemTheme(): ResolvedTheme {
  return window.matchMedia?.("(prefers-color-scheme: light)").matches ? "light" : "dark";
}

export function ThemeProvider({
  children,
  initialAccent = DEFAULT_ACCENT,
  onAccentChange,
}: {
  children: ReactNode;
  initialAccent?: string;
  onAccentChange?: (hex: string) => void;
}) {
  const [accent, setAccentState] = useState(initialAccent);
  const [mode, setModeState] = useState<ThemeMode>(readMode);
  const [sys, setSys] = useState<ResolvedTheme>(systemTheme);
  const resolved: ResolvedTheme = mode === "system" ? sys : mode;

  useEffect(() => {
    applyPalette(derivePalette(accent));
  }, [accent]);

  // Cor vinda do backend depois do primeiro render.
  useEffect(() => {
    if (initialAccent && initialAccent !== accent) setAccentState(initialAccent);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [initialAccent]);

  useEffect(() => {
    const mq = window.matchMedia?.("(prefers-color-scheme: light)");
    if (!mq) return;
    const on = () => setSys(mq.matches ? "light" : "dark");
    mq.addEventListener("change", on);
    return () => mq.removeEventListener("change", on);
  }, []);

  useEffect(() => {
    document.documentElement.dataset.theme = resolved;
  }, [resolved]);

  const setAccent = (hex: string) => {
    setAccentState(hex);
    onAccentChange?.(hex);
  };

  const setMode = (m: ThemeMode) => {
    setModeState(m);
    try {
      localStorage.setItem(MODE_KEY, m);
    } catch {
      /* sem storage: vale só nesta sessão */
    }
  };

  return <Ctx.Provider value={{ accent, setAccent, mode, resolved, setMode }}>{children}</Ctx.Provider>;
}

export const useTheme = () => useContext(Ctx);
