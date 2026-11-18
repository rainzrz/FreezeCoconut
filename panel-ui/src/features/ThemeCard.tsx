import { useRef } from "react";
import { Icons } from "../components/ui/icons";
import { Card, CardBody, CardHeader } from "../components/ui/Card";
import { ColorPicker } from "../components/ui/ColorPicker";
import { Badge } from "../components/ui/Badge";
import { useTheme } from "../theme/ThemeProvider";
import { useToast } from "../components/ui/Toast";

export function ThemeCard() {
  const { accent, setAccent } = useTheme();
  const { toast } = useToast();
  const toastTimer = useRef<number>();

  return (
    <Card id="theme" delay={0.2}>
      <CardHeader
        icon={Icons.palette}
        title="Tema" subtitle="Cor de acento do painel inteiro"
        summary={accent.toUpperCase()}
        extra={<Badge dot="accent">LIVE</Badge>}
      />
      <CardBody className="px-5 pt-1">
        <p className="mb-4 text-[12px] leading-relaxed text-txt-mid">
          Escolha qualquer cor — a interface inteira se adapta instantaneamente.
        </p>
        <ColorPicker
          value={accent}
          onChange={(hex) => {
            setAccent(hex);
            // debounce do toast (evita spam durante o drag do color wheel)
            window.clearTimeout(toastTimer.current);
            toastTimer.current = window.setTimeout(
              () => toast(`Tema atualizado · ${hex.toUpperCase()}`),
              400,
            );
          }}
        />
      </CardBody>
    </Card>
  );
}
