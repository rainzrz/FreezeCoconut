import { MotionConfig, motion } from "framer-motion";
import { useCallback, useEffect, useState } from "react";
import { ThemeProvider } from "./theme/ThemeProvider";
import { ToastProvider } from "./components/ui/Toast";
import { useBridge } from "./bridge/useBridge";
import { Skeleton } from "./components/ui/Skeleton";
import { Visibility } from "./features/Visibility";
import { Info } from "./features/Info";
import { Appearance } from "./features/Appearance";
import { Radar } from "./features/Radar";
import { Profiles } from "./features/Profiles";
import { Hotkeys } from "./features/Hotkeys";
import { ThemeCard } from "./features/ThemeCard";
import { CommandPalette } from "./features/CommandPalette";
import { LogDrawer } from "./features/LogDrawer";
import { PlayerPreview } from "./features/preview/PlayerPreview";
import { AppHeader } from "./layout/AppHeader";
import { AppFooter } from "./layout/AppFooter";

export function App() {
  const bridge = useBridge();
  const { settings, set } = bridge;
  const [scrolled, setScrolled] = useState(false);
  const [paletteOpen, setPaletteOpen] = useState(false);
  const [logOpen, setLogOpen] = useState(false);

  const openPalette = useCallback(() => setPaletteOpen(true), []);
  const closePalette = useCallback(() => setPaletteOpen(false), []);
  const openLog = useCallback(() => setLogOpen(true), []);
  const closeLog = useCallback(() => setLogOpen(false), []);

  // Atalhos globais do painel.
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => {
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
      }
    };
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, []);

  return (
    <ThemeProvider initialAccent={settings.AccentColor} onAccentChange={(hex) => set("AccentColor", hex)}>
      <MotionConfig reducedMotion="user">
        <ToastProvider>
          <div className="ambient" />

          {/* Rolagem única e suave: header (fixo), preview, cards e footer.
              `app-shell` fica inert quando um modal/drawer abre (Overlay.tsx). */}
          <div
            id="app-shell"
            className="h-screen overflow-y-auto scroll-smooth"
            onScroll={(e) => setScrolled(e.currentTarget.scrollTop > 8)}
          >
            <AppHeader bridge={bridge} scrolled={scrolled} onOpenPalette={openPalette} onOpenLog={openLog} />

            <div className="mx-auto flex min-h-[calc(100%-70px)] max-w-[1500px] flex-col px-4 sm:px-6">
              <div className="flex flex-1 flex-col gap-6 py-6 short:py-4 lg:flex-row lg:items-start">
                {/* ── Hero + preview ── */}
                <motion.aside
                  initial={{ opacity: 0, x: -16 }}
                  animate={{ opacity: 1, x: 0 }}
                  transition={{ duration: 0.4 }}
                  className="w-full max-w-[520px] shrink-0 lg:w-[350px] xl:w-[390px]"
                >
                  <h1 className="text-display font-light text-txt-hi short:text-[clamp(22px,2.6vw,30px)]">
                    Domine cada <span className="font-black text-grad">frame</span>{" "}
                    <span className="text-txt-mid">do jogo</span>
                  </h1>
                  <p className="mt-3 max-w-sm text-body text-txt-mid short:hidden">
                    Configure o overlay em tempo real. Cada ajuste reflete instantaneamente sobre o CS2.
                  </p>
                  <div className="mt-5 short:mt-3">
                    <PlayerPreview bridge={bridge} />
                  </div>
                </motion.aside>

                {/* ── Cards (recolhidos por padrão; items-start evita esticar card fechado) ── */}
                <main className="grid min-w-0 flex-1 auto-rows-min content-start items-start gap-4 [grid-template-columns:repeat(auto-fill,minmax(270px,1fr))]">
                  {bridge.ready ? (
                    <>
                      <Visibility bridge={bridge} />
                      <Info bridge={bridge} />
                      <Appearance bridge={bridge} />
                      <Radar bridge={bridge} />
                      <Profiles bridge={bridge} />
                      <ThemeCard />
                      <Hotkeys bridge={bridge} />
                    </>
                  ) : (
                    Array.from({ length: 7 }, (_, i) => (
                      <div key={i} className="flex items-center gap-3 rounded-3xl glass px-5 py-4" aria-hidden>
                        <Skeleton className="h-8 w-8 rounded-xl" />
                        <Skeleton className="h-3.5 flex-1" />
                        <Skeleton className="h-3.5 w-14" />
                      </div>
                    ))
                  )}
                </main>
              </div>

              <AppFooter lastLog={bridge.log[bridge.log.length - 1]} onOpenLog={openLog} />
            </div>
          </div>

          <CommandPalette open={paletteOpen} onClose={closePalette} bridge={bridge} onOpenLog={openLog} />
          <LogDrawer open={logOpen} onClose={closeLog} log={bridge.log} ready={bridge.ready} />
        </ToastProvider>
      </MotionConfig>
    </ThemeProvider>
  );
}
