import { motion } from "framer-motion";
import { ThemeProvider } from "./theme/ThemeProvider";
import { ToastProvider } from "./components/ui/Toast";
import { useBridge } from "./bridge/useBridge";
import { Badge } from "./components/ui/Badge";
import { Button } from "./components/ui/Button";
import { Visibility } from "./features/Visibility";
import { Info } from "./features/Info";
import { Appearance } from "./features/Appearance";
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
        <div className="h-screen overflow-y-auto px-5 pb-8">
          {/* Hero */}
          <motion.header
            initial={{ opacity: 0, y: 12 }}
            animate={{ opacity: 1, y: 0 }}
            transition={{ duration: 0.4 }}
            className="pt-5 pb-6"
          >
            <Badge dot="live" className="mb-4">
              ESP ATIVO · CS2 OVERLAY
            </Badge>
            <h1 className="text-[34px] font-light leading-[1.1] tracking-tight">
              Domine cada <span className="font-black text-grad">frame</span>
              <br />
              <span className="text-txt-mid">do jogo</span>
            </h1>
            <p className="mt-3 max-w-sm text-[13px] leading-relaxed text-txt-mid">
              Configure o overlay em tempo real. Cada ajuste reflete instantaneamente sobre o CS2.
            </p>
            <div className="mt-5 flex gap-2.5">
              <Button variant="primary" onClick={() => set("ShowOverlay", !settings.ShowOverlay)}>
                F5 · Alternar overlay
              </Button>
              <Button variant="ghost">F6 · Fechar</Button>
            </div>
          </motion.header>

          {/* Seções */}
          <div className="space-y-3.5">
            <Visibility bridge={bridge} />
            <Info bridge={bridge} />
            <Appearance bridge={bridge} />
            <ThemeCard />
            <LogCard log={bridge.log} ready={bridge.ready} />
          </div>

          <p className="mt-5 text-center text-[10.5px] text-txt-lo">
            ESC fechar · arraste o topo para mover
          </p>
        </div>
      </ToastProvider>
    </ThemeProvider>
  );
}
