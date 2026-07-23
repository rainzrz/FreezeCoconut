import { motion } from "framer-motion";
import { ThemeProvider } from "./theme/ThemeProvider";
import { ToastProvider } from "./components/ui/Toast";
import { useBridge } from "./bridge/useBridge";
import { Badge } from "./components/ui/Badge";
import { Button } from "./components/ui/Button";
import { Visibility } from "./features/Visibility";
import { Info } from "./features/Info";
import { Appearance } from "./features/Appearance";
import { Radar } from "./features/Radar";
import { Profiles } from "./features/Profiles";
import { Hotkeys } from "./features/Hotkeys";
import { ThemeCard } from "./features/ThemeCard";
import { LogCard } from "./features/LogCard";

export function App() {
  const bridge = useBridge();
  const { settings, set } = bridge;

  return (
    <ThemeProvider
      initialAccent={settings.AccentColor}
      onAccentChange={(hex) => set("AccentColor", hex)}
    >
      <ToastProvider>
        <div className="ambient" />

        {/* Shell responsivo: hero à esquerda, grid de cards à direita.
            Em telas estreitas, empilha (hero em cima, cards embaixo). */}
        <div className="h-screen overflow-y-auto">
          <div className="mx-auto flex min-h-full max-w-[1400px] flex-col gap-6 p-6 lg:flex-row lg:gap-8 lg:p-8">

            {/* ── HERO / brand (coluna lateral) ── */}
            <motion.aside
              initial={{ opacity: 0, x: -16 }}
              animate={{ opacity: 1, x: 0 }}
              transition={{ duration: 0.4 }}
              className="shrink-0 lg:w-[300px] lg:sticky lg:top-0 lg:self-start"
            >
              <Badge dot="live" className="mb-5">
                ESP ATIVO · CS2 OVERLAY
              </Badge>
              <h1 className="text-[clamp(30px,4vw,44px)] font-light leading-[1.08] tracking-tight">
                Domine cada <span className="font-black text-grad">frame</span>{" "}
                <span className="text-txt-mid">do jogo</span>
              </h1>
              <p className="mt-4 max-w-sm text-[13px] leading-relaxed text-txt-mid">
                Configure o overlay em tempo real. Cada ajuste reflete instantaneamente sobre o CS2.
              </p>
              <div className="mt-6 flex flex-wrap gap-2.5">
                <Button variant="primary" onClick={() => set("ShowOverlay", !settings.ShowOverlay)}>
                  F5 · Alternar overlay
                </Button>
                <Button variant="ghost">F6 · Fechar</Button>
              </div>

              <p className="mt-8 hidden text-[10.5px] text-txt-lo lg:block">
                Arraste as bordas para redimensionar · ESC fecha
              </p>
            </motion.aside>

            {/* ── GRID de cards (se reorganiza sozinho conforme a largura) ── */}
            <main className="grid flex-1 auto-rows-min content-start gap-4 [grid-template-columns:repeat(auto-fill,minmax(260px,1fr))]">
              <Visibility bridge={bridge} />
              <Info bridge={bridge} />
              <Appearance bridge={bridge} />
              <Radar bridge={bridge} />
              <Profiles bridge={bridge} />
              <ThemeCard />
              <Hotkeys bridge={bridge} />
              {/* Log ocupa a linha inteira do grid */}
              <div className="[grid-column:1/-1]">
                <LogCard log={bridge.log} ready={bridge.ready} />
              </div>
            </main>
          </div>
        </div>
      </ToastProvider>
    </ThemeProvider>
  );
}
