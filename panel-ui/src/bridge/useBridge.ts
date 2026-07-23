import { useEffect, useRef, useState } from "react";

// ── Tipos do estado espelhado do OverlaySettings (C#) ──
export interface Settings {
  ShowOverlay: boolean;
  ShowEnemies: boolean;
  ShowAllies: boolean;
  ShowMarker: boolean;
  ShowHpBar: boolean;
  ShowName: boolean;
  ShowDistance: boolean;
  ShowSkeleton: boolean;
  Marker: number;
  DotRadius: number;
  Opacity: number;
  VisDistMax: number;
  EnemyColorIndex: number;
  AllyColorIndex: number;
  SkeletonColorIndex: number;
  AccentColor: string;
  ShowBox: boolean;
  BoxStyle: number;
  BoxColorIndex: number;
}

export interface Meta {
  markerNames: string[];
  boxStyleNames: string[];
  colorPresets: { name: string; r: number; g: number; b: number }[];
  limits: {
    DotRadiusMin: number; DotRadiusMax: number;
    OpacityMin: number; OpacityMax: number;
    VisDistAbsMin: number; VisDistAbsMax: number;
  };
}

const DEFAULT_SETTINGS: Settings = {
  ShowOverlay: true, ShowEnemies: true, ShowAllies: false,
  ShowMarker: true, ShowHpBar: true, ShowName: false, ShowDistance: false, ShowSkeleton: true,
  Marker: 0, DotRadius: 6, Opacity: 0.85, VisDistMax: 150,
  EnemyColorIndex: 0, AllyColorIndex: 1, SkeletonColorIndex: 0,
  AccentColor: "#FF4FD8",
  ShowBox: false, BoxStyle: 0, BoxColorIndex: 2,
};

const DEFAULT_META: Meta = {
  markerNames: ["Círculo", "Cruz", "Losango", "Quadrado"],
  boxStyleNames: ["Contorno", "Preenchido", "Cantos"],
  colorPresets: [
    { name: "Vermelho", r: 1, g: 0.3, b: 0.3 },
    { name: "Verde", r: 0.3, g: 1, b: 0.4 },
    { name: "Ciano", r: 0, g: 1, b: 1 },
    { name: "Amarelo", r: 1, g: 1, b: 0 },
    { name: "Laranja", r: 1, g: 0.6, b: 0 },
    { name: "Rosa", r: 1, g: 0.3, b: 0.8 },
    { name: "Branco", r: 1, g: 1, b: 1 },
    { name: "Roxo", r: 0.6, g: 0.3, b: 1 },
  ],
  limits: { DotRadiusMin: 2, DotRadiusMax: 20, OpacityMin: 0.2, OpacityMax: 1, VisDistAbsMin: 0, VisDistAbsMax: 150 },
};

// eslint-disable-next-line @typescript-eslint/no-explicit-any
const wv = (window as any).chrome?.webview;
export const IS_EMBEDDED = !!wv;

export function useBridge() {
  const [settings, setSettings] = useState<Settings>(DEFAULT_SETTINGS);
  const [meta, setMeta] = useState<Meta>(DEFAULT_META);
  const [log, setLog] = useState<string[]>([]);
  const [ready, setReady] = useState(!IS_EMBEDDED); // no browser, já "pronto" com defaults

  const settingsRef = useRef(settings);
  settingsRef.current = settings;

  useEffect(() => {
    if (!IS_EMBEDDED) {
      // Mock de dev: alimenta log para visualizar o skeleton→conteúdo
      const demo = ["Resolucao: 1920x1080", "Offsets baixados OK", "Conectado ao CS2", "Players: 5 encontrado(s)"];
      demo.forEach((l, i) => setTimeout(() => setLog((cur) => [...cur, `${ts()}  ${l}`]), 400 * (i + 1)));
      return;
    }

    const handler = (e: MessageEvent) => {
      const m = e.data;
      if (!m || !m.type) return;
      if (m.type === "state") {
        setSettings({ ...DEFAULT_SETTINGS, ...m.payload });
        if (m.meta) setMeta(m.meta);
        setReady(true);
      } else if (m.type === "patch") {
        setSettings((cur) => ({ ...cur, [m.key]: m.value }));
      } else if (m.type === "log") {
        setLog((cur) => [...cur.slice(-59), m.line]);
      }
    };
    wv.addEventListener("message", handler);
    wv.postMessage({ type: "ready" });
    return () => wv.removeEventListener("message", handler);
  }, []);

  function set<K extends keyof Settings>(key: K, value: Settings[K]) {
    setSettings((cur) => ({ ...cur, [key]: value }));
    if (IS_EMBEDDED) wv.postMessage({ type: "set", key, value });
  }

  return { settings, meta, log, ready, set };
}

function ts() {
  return new Date().toLocaleTimeString("pt-BR", { hour12: false });
}
