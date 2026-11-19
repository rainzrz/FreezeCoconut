import { createContext, useCallback, useContext, useState, type ReactNode } from "react";
import { revealCard } from "../components/ui/Card";
import { Icons } from "../components/ui/icons";

export type PageId = "overview" | "esp" | "aim" | "radar" | "profiles" | "hotkeys" | "theme" | "log";

export interface PageDef {
  id: PageId;
  label: string;
  subtitle: string;
  icon: ReactNode;
  section: "main" | "features";
}

export const PAGES: PageDef[] = [
  { id: "overview", label: "Visão geral", subtitle: "Resumo do overlay, do ESP e da atividade recente", icon: Icons.dashboard, section: "main" },
  { id: "esp", label: "ESP", subtitle: "Visibilidade, informações e aparência dos jogadores", icon: Icons.eye, section: "main" },
  { id: "aim", label: "Mira", subtitle: "Mira assistida: alvo, FOV, suavização e filtros", icon: Icons.target, section: "main" },
  { id: "radar", label: "Radar 2D", subtitle: "Minimapa próprio no canto da tela", icon: Icons.radar, section: "main" },
  { id: "log", label: "Atividade", subtitle: "Eventos do overlay: offsets, conexão, jogadores", icon: Icons.terminal, section: "main" },
  { id: "profiles", label: "Perfis", subtitle: "Salve e aplique conjuntos de configurações", icon: Icons.bookmark, section: "features" },
  { id: "hotkeys", label: "Hotkeys", subtitle: "Teclas globais que controlam o overlay no jogo", icon: Icons.keyboard, section: "features" },
  { id: "theme", label: "Aparência", subtitle: "Cor de acento e tema do painel", icon: Icons.palette, section: "features" },
];

/** Em que página cada card mora (para a command palette achar o card). */
export const CARD_PAGE: Record<string, PageId> = {
  preview: "esp",
  visibility: "esp",
  info: "esp",
  appearance: "esp",
  radar: "radar",
  aim: "aim",
  aimfov: "aim",
  profiles: "profiles",
  hotkeys: "hotkeys",
  theme: "theme",
};

const PAGE_KEY = "fc.v2.page";
const TRANSITION_MS = 260;

interface NavCtx {
  page: PageId;
  go: (p: PageId, cardId?: string) => void;
  back: () => void;
  forward: () => void;
  canBack: boolean;
  canForward: boolean;
}

const Ctx = createContext<NavCtx>({
  page: "overview",
  go: () => {},
  back: () => {},
  forward: () => {},
  canBack: false,
  canForward: false,
});

function readPage(): PageId {
  try {
    const v = localStorage.getItem(PAGE_KEY);
    return PAGES.some((p) => p.id === v) ? (v as PageId) : "overview";
  } catch {
    return "overview";
  }
}

export function NavProvider({ children }: { children: ReactNode }) {
  // Histórico simples: lista + posição atual.
  const [hist, setHist] = useState<{ stack: PageId[]; i: number }>(() => ({ stack: [readPage()], i: 0 }));
  const page = hist.stack[hist.i];

  const persist = (p: PageId) => {
    try {
      localStorage.setItem(PAGE_KEY, p);
    } catch {
      /* sem storage: volta para a visão geral na próxima vez */
    }
  };

  const go = useCallback((p: PageId, cardId?: string) => {
    setHist((h) => {
      if (h.stack[h.i] === p) return h;
      const stack = [...h.stack.slice(0, h.i + 1), p].slice(-30);
      return { stack, i: stack.length - 1 };
    });
    persist(p);
    if (cardId) window.setTimeout(() => revealCard(cardId), TRANSITION_MS);
  }, []);

  const back = useCallback(() => {
    setHist((h) => {
      if (h.i === 0) return h;
      persist(h.stack[h.i - 1]);
      return { ...h, i: h.i - 1 };
    });
  }, []);

  const forward = useCallback(() => {
    setHist((h) => {
      if (h.i >= h.stack.length - 1) return h;
      persist(h.stack[h.i + 1]);
      return { ...h, i: h.i + 1 };
    });
  }, []);

  return (
    <Ctx.Provider value={{ page, go, back, forward, canBack: hist.i > 0, canForward: hist.i < hist.stack.length - 1 }}>
      {children}
    </Ctx.Provider>
  );
}

export const useNav = () => useContext(Ctx);
export const pageDef = (id: PageId) => PAGES.find((p) => p.id === id) ?? PAGES[0];
