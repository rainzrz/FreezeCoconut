import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import { applyPalette, derivePalette, DEFAULT_ACCENT } from "./palette";

interface ThemeCtx {
  accent: string;
  setAccent: (hex: string) => void;
}

const Ctx = createContext<ThemeCtx>({ accent: DEFAULT_ACCENT, setAccent: () => {} });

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

  // Aplica sempre que muda
  useEffect(() => {
    applyPalette(derivePalette(accent));
  }, [accent]);

  // Sincroniza se a cor inicial vier depois (do backend via ponte)
  useEffect(() => {
    if (initialAccent && initialAccent !== accent) setAccentState(initialAccent);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [initialAccent]);

  const setAccent = (hex: string) => {
    setAccentState(hex);
    onAccentChange?.(hex);
  };

  return <Ctx.Provider value={{ accent, setAccent }}>{children}</Ctx.Provider>;
}

export const useTheme = () => useContext(Ctx);
