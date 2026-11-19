import { Card, CardBody, CardHeader, setAllCards } from "../components/ui/Card";
import { Icons } from "../components/ui/icons";
import { Tabs } from "../components/ui/Tabs";
import { AimAssist, AimFovCard } from "../features/AimAssist";
import { Appearance } from "../features/Appearance";
import { Hotkeys } from "../features/Hotkeys";
import { Info } from "../features/Info";
import { PlayerPreview } from "../features/preview/PlayerPreview";
import { Profiles } from "../features/Profiles";
import { Radar } from "../features/Radar";
import { ThemeCard } from "../features/ThemeCard";
import { Visibility } from "../features/Visibility";
import { useTheme, type ThemeMode } from "../theme/ThemeProvider";
import { pageDef, useNav, type PageId } from "../nav/NavProvider";
import type { Bridge } from "../features/types";
import { ActivityTable, GhostButton, PageHeader } from "./parts";

function Header({ id, actions }: { id: PageId; actions?: React.ReactNode }) {
  const d = pageDef(id);
  return <PageHeader title={d.label} subtitle={d.subtitle} actions={actions} />;
}

const CollapseActions = () => (
  <>
    <GhostButton onClick={() => setAllCards(true)}>Expandir tudo</GhostButton>
    <GhostButton onClick={() => setAllCards(false)}>Recolher tudo</GhostButton>
  </>
);

export function EspPage({ bridge }: { bridge: Bridge }) {
  return (
    <>
      <Header id="esp" actions={<CollapseActions />} />
      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1fr)_minmax(340px,420px)]">
        <div className="grid items-start gap-4 lg:grid-cols-2">
          <div className="grid gap-4">
            <Visibility bridge={bridge} />
            <Info bridge={bridge} />
          </div>
          <Appearance bridge={bridge} />
        </div>
        <PlayerPreview bridge={bridge} />
      </div>
    </>
  );
}

export function AimPage({ bridge }: { bridge: Bridge }) {
  const s = bridge.settings;
  return (
    <>
      <Header id="aim" />
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <AimAssist bridge={bridge} />
        <div className="grid gap-4">
          <AimFovCard bridge={bridge} />
          <Card>
            <CardHeader icon={Icons.help} title="Como funciona" subtitle="AimAssistService no overlay" />
            <CardBody className="space-y-2.5 px-5 pb-5 text-[13px] leading-relaxed text-txt-mid">
              <p>
                Só age enquanto você segura a tecla de ativação com a janela do CS2 em foco. Escolhe o inimigo vivo mais perto da mira dentro do FOV e
                move o mouse em passos suaves (movimento relativo, como um mouse real).
              </p>
              <p>
                <b className="text-txt-hi">Sensibilidade</b> precisa ser igual à do jogo (<code className="font-mono">sensitivity</code> no console); com{" "}
                {s.AimSensitivity.toFixed(2)} cada count gira {(s.AimSensitivity * 0.022).toFixed(4)}°. Conta com <code className="font-mono">m_yaw</code>/
                <code className="font-mono">m_pitch</code> no padrão 0,022.
              </p>
              <p>
                <b className="text-txt-hi">Apenas visíveis</b> usa a máscara de "spotted" do jogo; sem esses offsets no dump, nenhum alvo passa no filtro.
                Não compensa recoil.
              </p>
            </CardBody>
          </Card>
        </div>
      </div>
    </>
  );
}

export function RadarPage({ bridge }: { bridge: Bridge }) {
  const s = bridge.settings;
  return (
    <>
      <Header id="radar" />
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <Radar bridge={bridge} />
        <Card>
          <CardHeader icon={Icons.help} title="Como funciona" subtitle="Comportamento do EspScene.DrawRadar" />
          <CardBody className="space-y-2.5 px-5 text-[13px] leading-relaxed text-txt-mid">
            <p>O radar fica no canto superior direito da tela do jogo, gira com a direção da câmera (frente = para cima) e mostra você no centro.</p>
            <p>
              Tamanho atual <b className="text-txt-hi">{s.RadarSize}px</b> e zoom <b className="text-txt-hi">{s.RadarScale.toFixed(1)} unidades/px</b>: o
              raio cobre cerca de <b className="text-txt-hi">{Math.round(((s.RadarSize / 2) * s.RadarScale) / 39.37)} m</b>. Jogadores mais longe ficam
              presos na borda.
            </p>
            <p>Usa as mesmas cores e os mesmos filtros de inimigo/aliado do ESP.</p>
          </CardBody>
        </Card>
      </div>
    </>
  );
}

export function ProfilesPage({ bridge }: { bridge: Bridge }) {
  return (
    <>
      <Header id="profiles" />
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <Profiles bridge={bridge} />
        <Card>
          <CardHeader icon={Icons.help} title="Dica" subtitle="Trocar de perfil no jogo" />
          <CardBody className="px-5 text-[13px] leading-relaxed text-txt-mid">
            Crie uma hotkey com a ação <b className="text-txt-hi">Próximo perfil</b> na página Hotkeys para alternar entre os perfis salvos sem sair do CS2.
          </CardBody>
        </Card>
      </div>
    </>
  );
}

export function HotkeysPage({ bridge }: { bridge: Bridge }) {
  return (
    <>
      <Header id="hotkeys" />
      <Hotkeys bridge={bridge} />
    </>
  );
}

export function ThemePage() {
  const { mode, setMode } = useTheme();
  return (
    <>
      <Header id="theme" />
      <div className="grid items-start gap-4 lg:grid-cols-[minmax(0,1fr)_minmax(0,1fr)]">
        <ThemeCard />
        <Card>
          <CardHeader icon={Icons.moon} title="Modo" subtitle="Claro, escuro ou seguir o Windows" />
          <CardBody className="px-5 pb-5">
            <Tabs<ThemeMode>
              label="Modo do tema"
              layoutId="theme-mode"
              size="md"
              value={mode}
              onChange={setMode}
              items={[
                { id: "dark", label: "Escuro" },
                { id: "light", label: "Claro" },
                { id: "system", label: "Sistema" },
              ]}
            />
            <p className="mt-3 text-caption text-txt-lo">Vale só para este painel; o overlay no jogo não muda.</p>
          </CardBody>
        </Card>
      </div>
    </>
  );
}

export function LogPage({ bridge }: { bridge: Bridge }) {
  const { go } = useNav();
  return (
    <>
      <Header id="log" actions={<GhostButton onClick={() => go("overview")} icon={Icons.dashboard}>Visão geral</GhostButton>} />
      <ActivityTable bridge={bridge} title="Toda a atividade" subtitle={`${bridge.log.length} evento(s) nesta sessão (últimos 60)`} />
    </>
  );
}
