import { AnimatePresence, motion } from "framer-motion";
import { Icons } from "../components/ui/icons";
import { useRef, useState } from "react";
import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { Button } from "../components/ui/Button";
import { EmptyState, Icon } from "../components/ui/EmptyState";
import { FloatingInput, type FieldStatus } from "../components/ui/FloatingInput";
import { Modal } from "../components/ui/Overlay";
import { Tooltip } from "../components/ui/Tooltip";
import { useToast } from "../components/ui/Toast";
import type { Bridge } from "./types";

const MAX_LEN = 32;
// Path.GetInvalidFileNameChars() no Windows: < > : " / \ | ? * e controles 0–31.
// O ProfileStore.Sanitize remove esses caracteres; aqui bloqueamos antes para o
// nome salvo ser exatamente o digitado.
const INVALID = /[<>:"/\\|?*\u0000-\u001f]/;

function validate(raw: string, existing: string[]): FieldStatus {
  const n = raw.trim();
  if (!n) return { kind: "error", text: "Dê um nome ao perfil." };
  if (INVALID.test(n)) return { kind: "error", text: 'Não use < > : " / \\ | ? *' };
  if (n.length > MAX_LEN) return { kind: "error", text: `Máximo de ${MAX_LEN} caracteres (${n.length}).` };
  if (existing.some((p) => p.toLowerCase() === n.toLowerCase()))
    return { kind: "warning", text: "Já existe um perfil com esse nome — salvar vai sobrescrever." };
  return { kind: "hint", text: `${n.length}/${MAX_LEN}` };
}

export function Profiles({ bridge }: { bridge: Bridge }) {
  const { profiles, saveProfile, applyProfile, deleteProfile } = bridge;
  const { toast } = useToast();
  const [name, setName] = useState("");
  const [pendingDelete, setPendingDelete] = useState<string | null>(null);
  const inputRef = useRef<HTMLInputElement>(null);
  const cancelRef = useRef<HTMLButtonElement>(null);

  const status = validate(name, profiles);
  const canSave = status?.kind !== "error";

  function onSave() {
    if (!canSave) {
      inputRef.current?.focus();
      return;
    }
    const n = name.trim();
    saveProfile(n);
    toast(`Perfil "${n}" salvo`);
    setName("");
  }

  function confirmDelete() {
    if (!pendingDelete) return;
    deleteProfile(pendingDelete);
    toast(`Perfil "${pendingDelete}" removido`);
    setPendingDelete(null);
  }

  return (
    <Card id="profiles" delay={0.25}>
      <CardHeader icon={Icons.bookmark} title="Perfis" subtitle="Presets de configuração" summary={`${profiles.length} salvo(s)`} />
      <CardBody className="space-y-3 px-5">
        <form
          className="flex items-start gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            onSave();
          }}
        >
          <FloatingInput
            ref={inputRef}
            label="Nome do perfil"
            value={name}
            maxLength={64}
            onChange={(e) => setName(e.target.value)}
            status={name ? status : null}
            className="flex-1"
          />
          <Button variant="primary" className="mt-1" disabled={!name.trim() || !canSave} onClick={onSave}>
            Salvar
          </Button>
        </form>

        {profiles.length === 0 ? (
          <EmptyState
            icon={Icon.bookmark}
            title="Nenhum perfil salvo"
            text="Ajuste o overlay do seu jeito e salve como preset para trocar com um clique ou pela hotkey."
            action={{ label: "Salvar configuração atual", onClick: () => inputRef.current?.focus() }}
          />
        ) : (
          <motion.ul layout className="space-y-1.5">
            <AnimatePresence initial={false}>
              {profiles.map((p) => (
                <motion.li
                  key={p}
                  layout
                  initial={{ opacity: 0, height: 0, y: -6 }}
                  animate={{ opacity: 1, height: "auto", y: 0 }}
                  exit={{ opacity: 0, height: 0, x: 16 }}
                  transition={{ duration: 0.22, ease: [0.4, 0, 0.2, 1] }}
                  className="overflow-hidden"
                >
                  <div className="flex items-center justify-between rounded-xl border border-fg/8 bg-fg/5 px-3 py-2">
                    <span className="truncate text-[13px] text-txt-hi">{p}</span>
                    <span className="flex shrink-0 items-center gap-1.5">
                      <button
                        type="button"
                        onClick={() => {
                          applyProfile(p);
                          toast(`Perfil "${p}" aplicado`);
                        }}
                        className="rounded-full bg-accent/15 px-3 py-1 text-[11px] font-semibold text-accent hover:bg-accent/25"
                      >
                        Aplicar
                      </button>
                      <Tooltip label="Remover perfil">
                        <button
                          type="button"
                          aria-label={`Remover perfil ${p}`}
                          onClick={() => setPendingDelete(p)}
                          className="grid h-7 w-7 place-items-center rounded-full text-[11px] text-txt-lo hover:bg-red-400/10 hover:text-red-400"
                        >
                          ✕
                        </button>
                      </Tooltip>
                    </span>
                  </div>
                </motion.li>
              ))}
            </AnimatePresence>
          </motion.ul>
        )}
      </CardBody>

      <Modal
        open={pendingDelete !== null}
        onClose={() => setPendingDelete(null)}
        title="Remover perfil?"
        description={pendingDelete ? `O perfil "${pendingDelete}" será apagado do disco. Isso não pode ser desfeito.` : undefined}
        initialFocus={cancelRef}
      >
        <div className="flex justify-end gap-2 px-6 pb-5 pt-5">
          <Button ref={cancelRef} variant="ghost" onClick={() => setPendingDelete(null)}>
            Cancelar
          </Button>
          <Button variant="danger" onClick={confirmDelete}>
            Remover
          </Button>
        </div>
      </Modal>
    </Card>
  );
}
