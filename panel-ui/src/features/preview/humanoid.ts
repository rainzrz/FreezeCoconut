// Manequim ilustrativo do preview. NÃO é o skeleton nem o mesh do CS2:
// as posições foram desenhadas à mão, em unidades do jogo (1 m = 39.37 u),
// com proporções próximas de um jogador (~72 u de altura em pé).
// Espaço do preview: Y para cima, modelo olhando para +Z, esquerda do modelo = +X.
// A origem (pés) fica em (0,0,0), como o Origin lido pelo EntityReader.

import { BoneIndex } from "./esp2d";

export type Vec3 = readonly [number, number, number];
export type Pose = Record<number, Vec3>;

export interface Stance {
  id: string;
  label: string;
  pose: Pose;
  /** Fuzil: coronha → cano, ou null se a pose não segura arma. */
  rifle: readonly [Vec3, Vec3] | null;
}

const B = BoneIndex;

const standing: Pose = {
  [B.Pelvis]: [0, 38, 0],
  [B.SpineMid]: [0, 46, 0],
  [B.SpineTop]: [0, 56, 0],
  [B.Neck]: [0, 61.5, 0],
  [B.Head]: [0, 66, 0.5],
  [B.ShoulderL]: [6.5, 57, 0],
  [B.ElbowL]: [8.5, 46, 1],
  [B.HandL]: [9, 36, 2],
  [B.ShoulderR]: [-6.5, 57, 0],
  [B.ElbowR]: [-8.5, 46, 1],
  [B.HandR]: [-9, 36, 2],
  [B.HipL]: [3.5, 37, 0],
  [B.KneeL]: [4, 20, 1.5],
  [B.FootL]: [4.5, 3, 0],
  [B.HipR]: [-3.5, 37, 0],
  [B.KneeR]: [-4, 20, 1.5],
  [B.FootR]: [-4.5, 3, 0],
};

const aiming: Pose = {
  [B.Pelvis]: [0, 37.5, 0],
  [B.SpineMid]: [0, 46, 0.5],
  [B.SpineTop]: [0, 56, 1.5],
  [B.Neck]: [-0.5, 61.5, 2],
  [B.Head]: [-1.5, 65.5, 3],
  [B.ShoulderL]: [6.5, 57, 1.5],
  [B.ElbowL]: [5, 50, 10],
  [B.HandL]: [-0.5, 54, 17],
  [B.ShoulderR]: [-6.5, 57, 1],
  [B.ElbowR]: [-10, 50, 4],
  [B.HandR]: [-4, 54, 9],
  [B.HipL]: [3.5, 37, 0],
  [B.KneeL]: [5, 20, 4],
  [B.FootL]: [6, 3, 5],
  [B.HipR]: [-3.5, 37, 0],
  [B.KneeR]: [-5, 20, -2],
  [B.FootR]: [-6, 3, -5],
};

const crouching: Pose = {
  [B.Pelvis]: [0, 22, -2],
  [B.SpineMid]: [0, 31, 0],
  [B.SpineTop]: [0, 40, 2],
  [B.Neck]: [0, 45.5, 3],
  [B.Head]: [-0.5, 50, 4.5],
  [B.ShoulderL]: [6.5, 41, 2.5],
  [B.ElbowL]: [5, 33, 10],
  [B.HandL]: [0, 37, 17],
  [B.ShoulderR]: [-6.5, 41, 2],
  [B.ElbowR]: [-9.5, 33, 5],
  [B.HandR]: [-4, 36, 10],
  [B.HipL]: [3.5, 21, -2],
  [B.KneeL]: [5, 18, 14],
  [B.FootL]: [5, 2, 10],
  [B.HipR]: [-3.5, 21, -2],
  [B.KneeR]: [-4, 5, 2],
  [B.FootR]: [-4, 3, -14],
};

const running: Pose = {
  [B.Pelvis]: [0, 37, 1],
  [B.SpineMid]: [0, 46, 2],
  [B.SpineTop]: [0, 56, 3.5],
  [B.Neck]: [0, 61.5, 4.5],
  [B.Head]: [0, 66, 5.5],
  [B.ShoulderL]: [6.5, 56.5, 3.5],
  [B.ElbowL]: [8, 47, -3],
  [B.HandL]: [8, 38, 1],
  [B.ShoulderR]: [-6.5, 56.5, 3.5],
  [B.ElbowR]: [-8, 48, 8],
  [B.HandR]: [-7, 52, 13],
  [B.HipL]: [3.5, 36, 1],
  [B.KneeL]: [4, 21, 9],
  [B.FootL]: [4.5, 6, 6],
  [B.HipR]: [-3.5, 36, 1],
  [B.KneeR]: [-4, 21, -4],
  [B.FootR]: [-4.5, 10, -17],
};

export const STANCES: readonly Stance[] = [
  { id: "aim", label: "Mirando", pose: aiming, rifle: [[-3.5, 55, -3], [-1, 56.5, 27]] },
  { id: "idle", label: "Parado", pose: standing, rifle: null },
  { id: "crouch", label: "Agachado", pose: crouching, rifle: [[-3.5, 37.5, 3], [-0.5, 40, 28]] },
  { id: "run", label: "Correndo", pose: running, rifle: null },
];

/** Bones usados pelo manequim, na ordem de BoneIndex. */
export const POSE_BONES: readonly number[] = Object.values(BoneIndex);

export function lerpPose(a: Pose, b: Pose, t: number): Pose {
  const out: Pose = {};
  for (const i of POSE_BONES) {
    const pa = a[i];
    const pb = b[i];
    out[i] = [pa[0] + (pb[0] - pa[0]) * t, pa[1] + (pb[1] - pa[1]) * t, pa[2] + (pb[2] - pa[2]) * t];
  }
  return out;
}

/** Segmentos do corpo: [bone A, bone B, raio]. Cobre os mesmos pares do skeleton + ombros/quadril. */
export const BODY_SEGMENTS: ReadonlyArray<readonly [number, number, number]> = [
  [B.Pelvis, B.SpineMid, 6.2],
  [B.SpineMid, B.SpineTop, 7.2],
  [B.SpineTop, B.Neck, 2.6],
  [B.ShoulderL, B.ShoulderR, 3.4],
  [B.HipL, B.HipR, 4.2],
  [B.ShoulderL, B.ElbowL, 2.5],
  [B.ElbowL, B.HandL, 2.1],
  [B.ShoulderR, B.ElbowR, 2.5],
  [B.ElbowR, B.HandR, 2.1],
  [B.HipL, B.KneeL, 3.5],
  [B.KneeL, B.FootL, 2.7],
  [B.HipR, B.KneeR, 3.5],
  [B.KneeR, B.FootR, 2.7],
];
