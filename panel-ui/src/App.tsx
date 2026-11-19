import { AnimatePresence, MotionConfig, motion } from "framer-motion";
import { useCallback, useEffect, useRef, useState } from "react";
import { ThemeProvider } from "./theme/ThemeProvider";
import { ToastProvider } from "./components/ui/Toast";
import { useBridge } from "./bridge/useBridge";
import { CommandPalette } from "./features/CommandPalette";
import { LogDrawer } from "./features/LogDrawer";
import type { Bridge } from "./features/types";
import { Sidebar } from "./layout/Sidebar";
import { Topbar } from "./layout/Topbar";
import { AppFooter } from "./layout/AppFooter";
import { NavProvider, PAGES, useNav, type PageId } from "./nav/NavProvider";
import { Overview } from "./pages/Overview";
import { AimPage, EspPage, HotkeysPage, LogPage, ProfilesPage, RadarPage, ThemePage } from "./pages/Pages";
import { ShortcutsModal } from "./pages/parts";

export function App() {
  const bridge = useBridge();
  return (
    <ThemeProvider initialAccent={bridge.settings.AccentColor} onAccentChange={(hex) => bridge.set("AccentColor", hex)}>
      <MotionConfig reducedMotion="user">
        <ToastProvider>
          <NavProvider>
            <Shell bridge={bridge} />
          </NavProvider>
        </ToastProvider>
      </MotionConfig>
    </ThemeProvider>
  );
}

function Shell({ bridge }: { bridge: Bridge }) {
  const { page, go, back, forward } = useNav();
  const [scrolled, setScrolled] = useState(false);
  const [paletteOpen, setPaletteOpen] = useState(false);
  const [logOpen, setLogOpen] = useState(false);
  const [shortcutsOpen, setShortcutsOpen] = useState(false);
  const mainRef = useRef<HTMLDivElement>(null);

  const openPalette = useCallback(() => setPaletteOpen(true), []);
  const closePalette = useCallback(() => setPaletteOpen(false), []);
  const openLog = useCallback(() => setLogOpen(true), []);
  const closeLog = useCallback(() => setLogOpen(false), []);
  const openShortcuts = useCallback(() => setShortcutsOpen(true), []);
  const closeShortcuts = useCallback(() => setShortcutsOpen(false), []);

  // Nova página começa do topo.
  useEffect(() => {
    mainRef.current?.scrollTo({ top: 0 });
    setScrolled(false);
  }, [page]);

  // Atalhos globais do painel.
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
      if (e.altKey && !e.ctrlKey && (e.key === "ArrowLeft" || e.key === "ArrowRight")) {
        e.preventDefault();
        if (e.key === "ArrowLeft") back();
        else forward();
        return;
      }
      if (!e.ctrlKey || e.altKey || e.metaKey) return;
      const k = e.key.toLowerCase();
      if (k === "k") {
        e.preventDefault();
        setLogOpen(false);
        setPaletteOpen((o) => !o);
      } else if (k === "l") {
        e.preventDefault();
        setPaletteOpen(false);
        setLogOpen((o) => !o);
      } else if (/^[1-8]$/.test(k)) {
        e.preventDefault();
        go(PAGES[Number(k) - 1].id);
      }
    };
    // Botões laterais do mouse: no WebView2 eles disparam o voltar/avançar do navegador,
    // que sairia do painel (tela preta). Viram navegação entre as páginas do painel.
    const onMouseUp = (e: MouseEvent) => {
      if (e.button !== 3 && e.button !== 4) return;
      e.preventDefault();
      if (e.button === 3) back();
      else forward();
    };
    const blockSide = (e: MouseEvent) => {
      if (e.button === 3 || e.button === 4) e.preventDefault();
    };
    window.addEventListener("keydown", onKey);
    window.addEventListener("mouseup", onMouseUp);
    window.addEventListener("mousedown", blockSide);
    window.addEventListener("auxclick", blockSide);
    return () => {
      window.removeEventListener("keydown", onKey);
      window.removeEventListener("mouseup", onMouseUp);
      window.removeEventListener("mousedown", blockSide);
      window.removeEventListener("auxclick", blockSide);
    };
  }, [go, back, forward]);

  return (
    <>
      <div className="ambient" />
      {/* app-shell fica inert quando um modal/drawer abre (Overlay.tsx). */}
      <div id="app-shell" className="flex h-screen">
        <Sidebar bridge={bridge} onOpenPalette={openPalette} onOpenShortcuts={openShortcuts} />

        {/* Uma única rolagem: topbar (fixa), página e footer. */}
        <div
          ref={mainRef}
          className="min-w-0 flex-1 overflow-y-auto scroll-smooth"
          onScroll={(e) => setScrolled(e.currentTarget.scrollTop > 8)}
        >
          <Topbar bridge={bridge} scrolled={scrolled} onOpenPalette={openPalette} onOpenLog={openLog} onOpenShortcuts={openShortcuts} />
          <div className="mx-auto flex min-h-[calc(100vh-64px)] max-w-[1320px] flex-col px-4 sm:px-6">
            <AnimatePresence mode="wait" initial={false}>
              <motion.main
                key={page}
                initial={{ opacity: 0, y: 8 }}
                animate={{ opacity: 1, y: 0 }}
                exit={{ opacity: 0, y: -6 }}
                transition={{ duration: 0.18, ease: [0.4, 0, 0.2, 1] }}
                className="flex-1 py-6 short:py-4"
              >
                <Page id={page} bridge={bridge} />
              </motion.main>
            </AnimatePresence>
            <AppFooter lastLog={bridge.log[bridge.log.length - 1]} onOpenLog={openLog} />
          </div>
        </div>
      </div>

      <CommandPalette open={paletteOpen} onClose={closePalette} bridge={bridge} onOpenLog={openLog} />
      <LogDrawer open={logOpen} onClose={closeLog} log={bridge.log} ready={bridge.ready} />
      <ShortcutsModal open={shortcutsOpen} onClose={closeShortcuts} bridge={bridge} />
    </>
  );
}

function Page({ id, bridge }: { id: PageId; bridge: Bridge }) {
  switch (id) {
    case "esp":
      return <EspPage bridge={bridge} />;
    case "aim":
      return <AimPage bridge={bridge} />;
    case "radar":
      return <RadarPage bridge={bridge} />;
    case "profiles":
      return <ProfilesPage bridge={bridge} />;
    case "hotkeys":
      return <HotkeysPage bridge={bridge} />;
    case "theme":
      return <ThemePage />;
    case "log":
      return <LogPage bridge={bridge} />;
    default:
      return <Overview bridge={bridge} />;
  }
}
