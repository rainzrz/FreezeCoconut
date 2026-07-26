import { useState } from "react";
import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { Button } from "../components/ui/Button";
import { useToast } from "../components/ui/Toast";
import { cn } from "../lib/cn";
import type { Bridge } from "./types";

export function Profiles({ bridge }: { bridge: Bridge }) {
  const { profiles, saveProfile, applyProfile, deleteProfile } = bridge;
  const { toast } = useToast();
  const [name, setName] = useState("");

  function onSave() {
    const n = name.trim();
    if (!n) return;
    saveProfile(n);
    toast(`Perfil "${n}" salvo`);
    setName("");
  }

  return (
    <Card delay={0.25}>
      <CardHeader icon="❐" title="Perfis" />
      <CardBody className="space-y-3 px-5">
        <div className="flex gap-2">
          <input
            value={name}
            onChange={(e) => setName(e.target.value)}
            onKeyDown={(e) => e.key === "Enter" && onSave()}
            placeholder="Nome do perfil…"
            className={cn(
              "flex-1 rounded-full border border-white/10 bg-white/5 px-4 py-2",
              "text-[13px] text-txt-hi placeholder:text-txt-lo",
              "focus:border-accent/60 focus:outline-none",
            )}
          />
          <Button variant="primary" onClick={onSave} disabled={!name.trim()}>
            Salvar
          </Button>
        </div>

        {profiles.length === 0 ? (
          <p className="px-1 py-2 text-[12px] text-txt-lo">
            Nenhum perfil salvo. Configure o overlay e salve como preset.
          </p>
        ) : (
          <div className="space-y-1.5">
            {profiles.map((p) => (
              <div
                key={p}
                className="flex items-center justify-between rounded-xl border border-white/8 bg-white/5 px-3 py-2"
              >
                <span className="truncate text-[13px] text-txt-hi">{p}</span>
                <span className="flex shrink-0 items-center gap-1.5">
                  <button
                    type="button"
                    onClick={() => {
                      applyProfile(p);
                      toast(`Perfil "${p}" aplicado`);
                    }}
                    className="rounded-full bg-accent/15 px-3 py-1 text-[11px] font-semibold text-accent transition-colors hover:bg-accent/25"
                  >
                    Aplicar
                  </button>
                  <button
                    type="button"
                    onClick={() => {
                      deleteProfile(p);
                      toast(`Perfil "${p}" removido`);
                    }}
                    className="rounded-full px-2 py-1 text-[11px] text-txt-lo transition-colors hover:text-red-400"
                    title="Remover"
                  >
                    ✕
                  </button>
                </span>
              </div>
            ))}
          </div>
        )}
      </CardBody>
    </Card>
  );
}
