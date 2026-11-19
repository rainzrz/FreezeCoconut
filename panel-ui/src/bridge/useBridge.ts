import { useEffect, useRef, useState } from "react";

// ── Tipos do estado espelhado do OverlaySettings (C#) ──
export interface HotkeyBinding {
  vk: number;
  action: number;
  enabled: boolean;
}

export interface Settings {
  ShowOverlay: boolean;
  ShowEnemies: boolean;
  ShowAllies: boolean;
  ShowMarker: boolean;
  ShowHpBar: boolean;
  ShowName: boolean;
  ShowDistance: boolean;
  ShowSkeleton: boolean;
  ShowArmor: boolean;
  ShowWeapon: boolean;
  DistanceFade: boolean;
  ShowRadar: boolean;
  RadarSize: number;
  RadarScale: number;
  ShowBombTimer: boolean;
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
  AimEnabled: boolean;
  AimKey: number;
  AimHitbox: number;
  AimHitboxMask: number;
  AimFov: number;
  AimSmooth: number;
  AimDynamicFov: boolean;
  AimFovCurve: boolean;
  AimFovNear: number;
  AimFovFar: number;
  AimDrawFov: boolean;
  AimSticky: boolean;
  AimVisibleOnly: boolean;
  AimSensitivity: number;
  hotkeys: HotkeyBinding[];
}

export interface Meta {
  markerNames: string[];
  boxStyleNames: string[];
  hotkeyActions: string[];
  aimHitboxNames: string[];
  colorPresets: { name: string; r: number; g: number; b: number }[];
  limits: {
    DotRadiusMin: number; DotRadiusMax: number;
    OpacityMin: number; OpacityMax: number;
    VisDistAbsMin: number; VisDistAbsMax: number;
    RadarSizeMin: number; RadarSizeMax: number;
    RadarScaleMin: number; RadarScaleMax: number;
    AimFovMin: number; AimFovMax: number;
    AimSmoothMin: number; AimSmoothMax: number;
    AimSensMin: number; AimSensMax: number;
  };
}

const DEFAULT_SETTINGS: Settings = {
  ShowOverlay: true, ShowEnemies: true, ShowAllies: false,
  ShowMarker: true, ShowHpBar: true, ShowName: false, ShowDistance: false, ShowSkeleton: true,
  ShowArmor: false, ShowWeapon: false, DistanceFade: false,
  ShowRadar: false, RadarSize: 220, RadarScale: 12, ShowBombTimer: true,
  Marker: 0, DotRadius: 6, Opacity: 0.85, VisDistMax: 150,
  EnemyColorIndex: 0, AllyColorIndex: 1, SkeletonColorIndex: 0,
  AccentColor: "#FF5A1F",
  ShowBox: false, BoxStyle: 0, BoxColorIndex: 2,
  AimEnabled: false, AimKey: 0x05, AimHitbox: 0, AimHitboxMask: 1 | 4,
  AimFov: 2.2, AimSmooth: 0.075, AimDynamicFov: false, AimFovCurve: false, AimFovNear: 6, AimFovFar: 1.5,
  AimDrawFov: true, AimSticky: true, AimVisibleOnly: true, AimSensitivity: 1,
  hotkeys: [],
};

const DEFAULT_META: Meta = {
  markerNames: ["Círculo", "Cruz", "Losango", "Quadrado"],
  boxStyleNames: ["Contorno", "Preenchido", "Cantos"],
  hotkeyActions: [
    "Toggle overlay", "Toggle inimigos", "Toggle aliados", "Toggle skeleton",
    "Toggle box", "Toggle radar", "Toggle nome", "Toggle arma",
    "Toggle fade", "Modo limpo",
    "Distância +", "Distância −", "Tamanho +", "Tamanho −",
    "Opacidade +", "Opacidade −", "Próximo perfil", "Toggle mira",
  ],
  aimHitboxNames: ["Cabeça (headshot)", "Pescoço", "Peito", "Estômago", "Pélvis", "Multi-hitbox"],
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
  limits: {
    DotRadiusMin: 2, DotRadiusMax: 20, OpacityMin: 0.2, OpacityMax: 1,
    VisDistAbsMin: 0, VisDistAbsMax: 150,
    RadarSizeMin: 140, RadarSizeMax: 360, RadarScaleMin: 5, RadarScaleMax: 30,
    AimFovMin: 0.2, AimFovMax: 20, AimSmoothMin: 0, AimSmoothMax: 0.5, AimSensMin: 0.1, AimSensMax: 10,
  },
};

// eslint-disable-next-line @typescript-eslint/no-explicit-any
const wv = (window as any).chrome?.webview;
export const IS_EMBEDDED = !!wv;

/** Avisa o host que há modal/drawer/menu aberto (o host então não fecha o app no ESC). */
export function notifyHostOverlay(open: boolean) {
  if (IS_EMBEDDED) wv.postMessage({ type: "uiOverlay", open });
}

export function useBridge() {
  const [settings, setSettings] = useState<Settings>(DEFAULT_SETTINGS);
  const [meta, setMeta] = useState<Meta>(DEFAULT_META);
  const [log, setLog] = useState<string[]>([]);
  const [profiles, setProfiles] = useState<string[]>([]);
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
        if (m.meta) setMeta({ ...DEFAULT_META, ...m.meta, limits: { ...DEFAULT_META.limits, ...m.meta.limits } });
        setReady(true);
      } else if (m.type === "patch") {
        setSettings((cur) => ({ ...cur, [m.key]: m.value }));
      } else if (m.type === "log") {
        setLog((cur) => [...cur.slice(-59), m.line]);
      } else if (m.type === "profiles") {
        setProfiles(m.list ?? []);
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

  function saveProfile(name: string) {
    if (IS_EMBEDDED) wv.postMessage({ type: "profileSave", name });
    else setProfiles((cur) => (cur.includes(name) ? cur : [...cur, name].sort()));
  }
  function applyProfile(name: string) {
    if (IS_EMBEDDED) wv.postMessage({ type: "profileApply", name });
  }
  function deleteProfile(name: string) {
    if (IS_EMBEDDED) wv.postMessage({ type: "profileDelete", name });
    else setProfiles((cur) => cur.filter((n) => n !== name));
  }
  function setHotkeys(bindings: HotkeyBinding[]) {
    setSettings((cur) => ({ ...cur, hotkeys: bindings }));
    if (IS_EMBEDDED) wv.postMessage({ type: "hotkeySet", bindings });
  }

  return { settings, meta, log, ready, profiles, set, saveProfile, applyProfile, deleteProfile, setHotkeys };
}

function ts() {
  return new Date().toLocaleTimeString("pt-BR", { hour12: false });
}
