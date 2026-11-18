import { useEffect, useRef, useState, type MutableRefObject, type ReactNode } from "react";
import { Icons } from "../../components/ui/icons";
import * as THREE from "three";
import { Card, CardBody, CardHeader } from "../../components/ui/Card";
import { SliderRow } from "../../components/ui/Slider";
import { Skeleton } from "../../components/ui/Skeleton";
import { Tabs } from "../../components/ui/Tabs";
import { Tooltip } from "../../components/ui/Tooltip";
import { Carousel } from "../../components/ui/Carousel";
import { cn } from "../../lib/cn";
import type { Bridge } from "../types";
import {
  BoneIndex, GAME, distanceFade, drawEsp, inVisibleRange,
  type Projected, type Pt, type PreviewPlayer,
} from "./esp2d";
import { BODY_SEGMENTS, POSE_BONES, STANCES, lerpPose, type Pose, type Vec3 } from "./humanoid";

const WEAPONS = ["AK-47", "M4A1-S", "AWP"]; // nomes como em Game/WeaponNames.cs
const CAM_DEFAULT = { az: 0.55, el: 0.08, radius: 170 };
const CAM_LIMITS = { elMin: -0.35, elMax: 1.1, rMin: 90, rMax: 340 };
const TRANSITION_S = 0.35;

type Team = "enemy" | "ally";

export function PlayerPreview({ bridge }: { bridge: Bridge }) {
  const { settings, meta } = bridge;

  const [team, setTeam] = useState<Team>("enemy");
  const [stanceIdx, setStanceIdx] = useState(0);
  const [health, setHealth] = useState(76);
  const [armor, setArmor] = useState(100);
  const [distM, setDistM] = useState(18);
  const [weaponIdx, setWeaponIdx] = useState(0);
  const [autoRotate, setAutoRotate] = useState(true);
  const [showModel, setShowModel] = useState(true);

  const resetRef = useRef<() => void>(() => {});

  // Estado lido pelo loop de render sem recriar a cena.
  const live = useRef({ settings, meta, team, stanceIdx, health, armor, distM, weaponIdx, autoRotate, showModel });
  live.current = { settings, meta, team, stanceIdx, health, armor, distM, weaponIdx, autoRotate, showModel };


  // ── Avisos: por que o ESP não aparece (mesmos gates do overlay) ──
  const isEnemy = team === "enemy";
  const notice = !settings.ShowOverlay
    ? "Overlay desligado (F5)"
    : isEnemy && !settings.ShowEnemies
      ? "Inimigos ocultos em Visibilidade"
      : !isEnemy && !settings.ShowAllies
        ? "Aliados ocultos em Visibilidade"
        : !inVisibleRange(distM, 0, settings.VisDistMax)
          ? `Fora do alcance: ${distM}m > ${settings.VisDistMax}m`
          : null;
  const fadePct = Math.round(distanceFade(distM, settings.DistanceFade, settings.VisDistMax) * 100);

  return (
    <Card id="preview" defaultOpen>
      <CardHeader
        icon={Icons.target}
        title="Preview" subtitle="Modelo 3D com o ESP do overlay"
        summary={`${team === "enemy" ? "Inimigo" : "Aliado"} · ${STANCES[stanceIdx].label}`}
        extra={
          <Tabs
            label="Time do jogador no preview"
            layoutId="preview-team"
            value={team}
            onChange={setTeam}
            items={[
              { id: "enemy", label: "Inimigo" },
              { id: "ally", label: "Aliado" },
            ]}
          />
        }
      />
      <CardBody className="space-y-3">
        <PreviewStage live={live} resetRef={resetRef}>

          <div className="pointer-events-none absolute left-3 top-3 flex flex-col gap-1.5">
            {notice && (
              <span className="rounded-full bg-black/55 px-2.5 py-1 text-[10.5px] font-semibold text-amber-300">
                {notice}
              </span>
            )}
            {settings.DistanceFade && !notice && (
              <span className="rounded-full bg-black/40 px-2.5 py-1 font-mono text-[10px] text-txt-mid">
                fade {fadePct}%
              </span>
            )}
          </div>

          <div className="absolute right-3 top-3 flex gap-1.5">
            <IconBtn title="Girar automaticamente" pressed={autoRotate} onClick={() => setAutoRotate((v) => !v)}>⟳</IconBtn>
            <IconBtn title="Mostrar modelo (desligado = só ESP)" pressed={showModel} onClick={() => setShowModel((v) => !v)}>◍</IconBtn>
            <IconBtn title="Resetar câmera (duplo clique)" onClick={() => resetRef.current()}>⌖</IconBtn>
          </div>

          <div className="absolute inset-x-0 bottom-3 flex justify-center px-3" data-no-orbit>
            <Carousel
              label="Pose do jogador"
              items={STANCES.map((st) => st.label)}
              index={stanceIdx}
              onChange={setStanceIdx}
              className="w-full max-w-[260px]"
            />
          </div>
        </PreviewStage>

        <p className="text-center text-[10px] text-txt-lo">
          Arraste para girar · roda para zoom · modelo ilustrativo, ESP idêntico ao overlay
        </p>

        <div className="space-y-1 px-1">
          <SliderRow label="HP simulado" value={health} min={0} max={100} format={(v) => `${v}`} onChange={setHealth} />
          <SliderRow label="Armadura simulada" value={armor} min={0} max={100} format={(v) => `${v}`} onChange={setArmor} />
          <SliderRow label="Distância simulada" value={distM} min={1} max={200} format={(v) => `${v}m`} onChange={setDistM} />
          <div className="flex items-center justify-between pt-1">
            <span className="text-[10.5px] font-semibold uppercase tracking-wide text-txt-mid">Arma</span>
            <div className="flex gap-1">
              {WEAPONS.map((w, i) => (
                <button
                  key={w}
                  type="button"
                  aria-pressed={weaponIdx === i}
                  onClick={() => setWeaponIdx(i)}
                  className={cn(
                    "rounded-lg px-2 py-1 font-mono text-[10.5px] transition-colors",
                    weaponIdx === i ? "bg-fg/10 text-txt-hi" : "text-txt-mid hover:text-txt-hi",
                  )}
                >
                  {w}
                </button>
              ))}
            </div>
          </div>
        </div>
      </CardBody>
    </Card>
  );
}

function IconBtn({ title, pressed, onClick, children }: { title: string; pressed?: boolean; onClick: () => void; children: string }) {
  return (
    <Tooltip label={title}>
      <button
        type="button"
        aria-label={title}
        aria-pressed={pressed}
        onClick={onClick}
        className={cn(
          "grid h-7 w-7 place-items-center rounded-full border text-[13px] backdrop-blur",
          pressed === false
            ? "border-fg/10 bg-black/40 text-txt-lo hover:text-txt-hi"
            : "border-fg/15 bg-black/45 text-txt-hi hover:border-[color:var(--accent)]",
        )}
      >
        {children}
      </button>
    </Tooltip>
  );
}

function makeShadowTexture(): THREE.CanvasTexture {
  const c = document.createElement("canvas");
  c.width = c.height = 128;
  const g = c.getContext("2d")!;
  const grd = g.createRadialGradient(64, 64, 4, 64, 64, 64);
  grd.addColorStop(0, "rgba(0,0,0,0.55)");
  grd.addColorStop(0.55, "rgba(0,0,0,0.25)");
  grd.addColorStop(1, "rgba(0,0,0,0)");
  g.fillStyle = grd;
  g.fillRect(0, 0, 128, 128);
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace;
  return t;
}


type LiveState = {
  settings: Bridge["settings"];
  meta: Bridge["meta"];
  team: Team;
  stanceIdx: number;
  health: number;
  armor: number;
  distM: number;
  weaponIdx: number;
  autoRotate: boolean;
  showModel: boolean;
};

// Área 3D: componente próprio para montar a cena quando o card abre e
// liberar WebGL/listeners quando ele fecha.
function PreviewStage({
  live,
  resetRef,
  children,
}: {
  live: MutableRefObject<LiveState>;
  resetRef: MutableRefObject<() => void>;
  children: ReactNode;
}) {
  const hostRef = useRef<HTMLDivElement>(null);
  const espRef = useRef<HTMLCanvasElement>(null);
  const [loaded, setLoaded] = useState(false);

  useEffect(() => {
    const host = hostRef.current;
    const espCanvas = espRef.current;
    if (!host || !espCanvas) return;
    const ctx2d = espCanvas.getContext("2d");
    if (!ctx2d) return;

    // ── Three.js: renderer, câmera, luzes ──
    const renderer = new THREE.WebGLRenderer({ antialias: true, alpha: true });
    renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
    renderer.outputColorSpace = THREE.SRGBColorSpace;
    renderer.domElement.className = "absolute inset-0 h-full w-full";
    host.prepend(renderer.domElement);

    const scene = new THREE.Scene();
    const camera = new THREE.PerspectiveCamera(34, 1, 1, 2000);

    scene.add(new THREE.HemisphereLight(0xc8ccff, 0x15151c, 1.25));
    const key = new THREE.DirectionalLight(0xffffff, 1.7);
    key.position.set(70, 140, 110);
    scene.add(key);
    const rim = new THREE.DirectionalLight(0xff5050, 2.2);
    rim.position.set(-90, 70, -120);
    scene.add(rim);

    // ── Manequim ──
    const disposables: { dispose: () => void }[] = [];
    const track = <T extends { dispose: () => void }>(x: T) => (disposables.push(x), x);

    const bodyMat = track(new THREE.MeshStandardMaterial({ color: 0x7c8194, roughness: 0.62, metalness: 0.08 }));
    const darkMat = track(new THREE.MeshStandardMaterial({ color: 0x24252c, roughness: 0.45, metalness: 0.35 }));
    const cylGeo = track(new THREE.CylinderGeometry(1, 1, 1, 16, 1, true));
    const sphGeo = track(new THREE.SphereGeometry(1, 20, 14));
    const boxGeo = track(new THREE.BoxGeometry(1, 1, 1));

    const model = new THREE.Group();
    scene.add(model);

    const segMeshes = BODY_SEGMENTS.map(([, , r]) => {
      const m = new THREE.Mesh(cylGeo, bodyMat);
      m.userData.r = r;
      model.add(m);
      return m;
    });

    // Junta = esfera com o maior raio dos segmentos conectados (fecha o "capsule").
    const jointRadius = new Map<number, number>();
    for (const [a, b, r] of BODY_SEGMENTS) {
      jointRadius.set(a, Math.max(jointRadius.get(a) ?? 0, r));
      jointRadius.set(b, Math.max(jointRadius.get(b) ?? 0, r));
    }
    const jointMeshes = new Map<number, THREE.Mesh>();
    for (const [bone, r] of jointRadius) {
      const m = new THREE.Mesh(sphGeo, bodyMat);
      m.scale.setScalar(r);
      model.add(m);
      jointMeshes.set(bone, m);
    }

    const head = new THREE.Mesh(sphGeo, bodyMat);
    head.scale.set(4.4, 4.9, 4.6);
    model.add(head);
    const visor = new THREE.Mesh(boxGeo, darkMat);
    visor.scale.set(6.2, 1.6, 1.2);
    model.add(visor);

    const handL = new THREE.Mesh(sphGeo, bodyMat);
    const handR = new THREE.Mesh(sphGeo, bodyMat);
    handL.scale.setScalar(2.1);
    handR.scale.setScalar(2.1);
    model.add(handL, handR);

    const footL = new THREE.Mesh(boxGeo, darkMat);
    const footR = new THREE.Mesh(boxGeo, darkMat);
    footL.scale.set(3.8, 2.6, 8.5);
    footR.scale.set(3.8, 2.6, 8.5);
    model.add(footL, footR);

    const rifle = new THREE.Mesh(boxGeo, darkMat);
    model.add(rifle);

    // Chão: sombra radial + anel.
    const shadowTex = track(makeShadowTexture());
    const shadowMat = track(new THREE.MeshBasicMaterial({ map: shadowTex, transparent: true, depthWrite: false }));
    const ground = new THREE.Mesh(track(new THREE.CircleGeometry(34, 48)), shadowMat);
    ground.rotation.x = -Math.PI / 2;
    ground.position.y = 0.05;
    scene.add(ground);
    const ringMat = track(new THREE.MeshBasicMaterial({ color: 0xffffff, transparent: true, opacity: 0.08, side: THREE.DoubleSide }));
    const ring = new THREE.Mesh(track(new THREE.RingGeometry(33, 34, 64)), ringMat);
    ring.rotation.x = -Math.PI / 2;
    ring.position.y = 0.06;
    scene.add(ring);

    // ── Pose atual + transição ──
    let fromPose: Pose = STANCES[live.current.stanceIdx].pose;
    let toIdx = live.current.stanceIdx;
    let blend = 1;
    let pose: Pose = fromPose;

    const tmpA = new THREE.Vector3();
    const tmpB = new THREE.Vector3();
    const UP = new THREE.Vector3(0, 1, 0);
    const v3 = (p: Vec3, out: THREE.Vector3) => out.set(p[0], p[1], p[2]);

    function placeBetween(mesh: THREE.Mesh, a: Vec3, b: Vec3, rx: number, rz: number) {
      v3(a, tmpA);
      v3(b, tmpB);
      const dir = tmpB.sub(tmpA);
      const len = dir.length();
      if (len < 1e-4) return;
      mesh.position.copy(tmpA).addScaledVector(dir, 0.5);
      mesh.quaternion.setFromUnitVectors(UP, dir.normalize());
      mesh.scale.set(rx, len, rz);
    }

    function applyPose(p: Pose, rifleSeg: readonly [Vec3, Vec3] | null) {
      BODY_SEGMENTS.forEach(([a, b, r], i) => placeBetween(segMeshes[i], p[a], p[b], r, r * 0.92));
      for (const [bone, m] of jointMeshes) v3(p[bone], m.position);
      v3(p[BoneIndex.Head], head.position);
      visor.position.set(p[BoneIndex.Head][0], p[BoneIndex.Head][1] + 0.6, p[BoneIndex.Head][2] + 3.9);
      v3(p[BoneIndex.HandL], handL.position);
      v3(p[BoneIndex.HandR], handR.position);
      const fl = p[BoneIndex.FootL];
      const fr = p[BoneIndex.FootR];
      footL.position.set(fl[0], Math.max(fl[1] - 1.7, 1.3), fl[2] + 2.2);
      footR.position.set(fr[0], Math.max(fr[1] - 1.7, 1.3), fr[2] + 2.2);
      rifle.visible = !!rifleSeg;
      if (rifleSeg) placeBetween(rifle, rifleSeg[0], rifleSeg[1], 1.5, 3.2);
    }

    // ── Câmera orbital ──
    const cam = { ...CAM_DEFAULT };
    let dragging = false;
    let lastX = 0;
    let lastY = 0;

    const onControl = (e: Event) => (e.target as Element | null)?.closest("button, [data-no-orbit]") != null;
    const onDown = (e: PointerEvent) => {
      if (onControl(e)) return;
      dragging = true;
      lastX = e.clientX;
      lastY = e.clientY;
      host.setPointerCapture(e.pointerId);
    };
    const onMove = (e: PointerEvent) => {
      if (!dragging) return;
      cam.az -= (e.clientX - lastX) * 0.01;
      cam.el = THREE.MathUtils.clamp(cam.el + (e.clientY - lastY) * 0.006, CAM_LIMITS.elMin, CAM_LIMITS.elMax);
      lastX = e.clientX;
      lastY = e.clientY;
    };
    const onUp = (e: PointerEvent) => {
      dragging = false;
      if (host.hasPointerCapture(e.pointerId)) host.releasePointerCapture(e.pointerId);
    };
    const onWheel = (e: WheelEvent) => {
      e.preventDefault();
      cam.radius = THREE.MathUtils.clamp(cam.radius * Math.exp(e.deltaY * 0.0012), CAM_LIMITS.rMin, CAM_LIMITS.rMax);
    };
    const reset = () => Object.assign(cam, CAM_DEFAULT);
    const onDbl = (e: MouseEvent) => { if (!onControl(e)) reset(); };
    resetRef.current = reset;

    host.addEventListener("pointerdown", onDown);
    host.addEventListener("pointermove", onMove);
    host.addEventListener("pointerup", onUp);
    host.addEventListener("pointercancel", onUp);
    host.addEventListener("wheel", onWheel, { passive: false });
    host.addEventListener("dblclick", onDbl);

    // ── Tamanho (renderer + canvas do ESP em pixels CSS) ──
    let cssW = 1;
    let cssH = 1;
    let dpr = 1;
    const resize = () => {
      const r = host.getBoundingClientRect();
      cssW = Math.max(1, Math.round(r.width));
      cssH = Math.max(1, Math.round(r.height));
      dpr = Math.min(window.devicePixelRatio || 1, 2);
      renderer.setPixelRatio(dpr);
      renderer.setSize(cssW, cssH, false);
      camera.aspect = cssW / cssH;
      camera.updateProjectionMatrix();
      espCanvas.width = Math.round(cssW * dpr);
      espCanvas.height = Math.round(cssH * dpr);
    };
    const ro = new ResizeObserver(resize);
    ro.observe(host);
    resize();

    // Projeção equivalente ao MathUtil.WorldToScreen: ponto atrás da câmera → null.
    const projV = new THREE.Vector3();
    const project = (p: Vec3): Pt | null => {
      projV.set(p[0], p[1], p[2]).applyMatrix4(camera.matrixWorldInverse);
      if (projV.z > -camera.near) return null;
      projV.applyMatrix4(camera.projectionMatrix);
      return { x: (cssW / 2) * (1 + projV.x), y: (cssH / 2) * (1 - projV.y) };
    };

    // ── Loop ──
    let raf = 0;
    let firstFrameDone = false;
    let last = performance.now();
    const tint = new THREE.Color();

    const frame = (now: number) => {
      raf = requestAnimationFrame(frame);
      const dt = Math.min((now - last) / 1000, 0.1);
      last = now;
      const L = live.current;

      if (L.stanceIdx !== toIdx) {
        fromPose = pose;
        toIdx = L.stanceIdx;
        blend = 0;
      }
      if (blend < 1) {
        blend = Math.min(1, blend + dt / TRANSITION_S);
        const e = blend * blend * (3 - 2 * blend);
        pose = lerpPose(fromPose, STANCES[toIdx].pose, e);
      } else {
        pose = STANCES[toIdx].pose;
      }
      applyPose(pose, STANCES[toIdx].rifle);
      model.visible = L.showModel;
      ground.visible = L.showModel;

      if (L.autoRotate && !dragging) cam.az += dt * 0.35;
      const targetY = pose[BoneIndex.Head][1] * 0.58;
      camera.position.set(
        Math.sin(cam.az) * Math.cos(cam.el) * cam.radius,
        targetY + Math.sin(cam.el) * cam.radius,
        Math.cos(cam.az) * Math.cos(cam.el) * cam.radius,
      );
      camera.lookAt(0, targetY, 0);
      camera.updateMatrixWorld();

      const presets = L.meta.colorPresets;
      const s = L.settings;
      const pc = presets[THREE.MathUtils.clamp(L.team === "enemy" ? s.EnemyColorIndex : s.AllyColorIndex, 0, presets.length - 1)];
      if (pc) rim.color.copy(tint.setRGB(pc.r, pc.g, pc.b, THREE.SRGBColorSpace));

      renderer.render(scene, camera);
      if (!firstFrameDone) {
        firstFrameDone = true;
        setLoaded(true);
      }

      // ESP: mesmos gates do EspScene.Draw.
      ctx2d.setTransform(1, 0, 0, 1, 0, 0);
      ctx2d.clearRect(0, 0, espCanvas.width, espCanvas.height);
      ctx2d.setTransform(dpr, 0, 0, dpr, 0, 0);

      const isEnemy = L.team === "enemy";
      const teamOn = isEnemy ? s.ShowEnemies : s.ShowAllies;
      if (!s.ShowOverlay || !teamOn || !inVisibleRange(L.distM, 0, s.VisDistMax)) return;

      const bones: (Pt | null)[] = [];
      for (const b of POSE_BONES) bones[b] = project(pose[b]);
      const proj: Projected = {
        head: project([0, GAME.HeadOffsetZ, 0]),
        feet: project([0, 0, 0]),
        boxTop: project([0, GAME.HeadOffsetZ + GAME.BoxHeadPad, 0]),
        bones,
      };
      const player: PreviewPlayer = {
        name: isEnemy ? "Inimigo_07" : "Aliado_03",
        weapon: WEAPONS[L.weaponIdx],
        health: L.health,
        armor: L.armor,
        distM: L.distM,
        isEnemy,
      };
      drawEsp(ctx2d, s, presets, player, proj);
    };
    raf = requestAnimationFrame(frame);

    return () => {
      cancelAnimationFrame(raf);
      ro.disconnect();
      host.removeEventListener("pointerdown", onDown);
      host.removeEventListener("pointermove", onMove);
      host.removeEventListener("pointerup", onUp);
      host.removeEventListener("pointercancel", onUp);
      host.removeEventListener("wheel", onWheel);
      host.removeEventListener("dblclick", onDbl);
      for (const d of disposables) d.dispose();
      renderer.dispose();
      renderer.domElement.remove();
    };
  }, []);

  return (
        <div
          ref={hostRef}
          data-theme="dark"
          className="relative h-[clamp(240px,46vh,420px)] cursor-grab touch-none overflow-hidden rounded-2xl border border-fg/5 active:cursor-grabbing"
          style={{ background: "radial-gradient(85% 70% at 50% 42%, #3a3d52 0%, #22232f 55%, #15151c 100%)" }}
        >
          <canvas ref={espRef} className="pointer-events-none absolute inset-0 h-full w-full" />
          {!loaded && (
            <div className="pointer-events-none absolute inset-0 flex flex-col items-center justify-center gap-3" aria-label="Carregando preview">
              <Skeleton className="h-10 w-10 rounded-full" />
              <Skeleton className="h-28 w-16 rounded-2xl" />
              <Skeleton className="h-3 w-24" />
            </div>
          )}
          {children}
        </div>
  );
}
