// Mapeia códigos de tecla do navegador (KeyboardEvent) para Virtual-Key codes
// do Windows (usados pelo RegisterHotKey no C#) e vice-versa para exibição.

// event.code → VK do Windows (subset comum: F1-F12, letras, dígitos, alguns OEM).
export function codeToVk(code: string): number | null {
  // Fn keys
  const fn = /^F(\d{1,2})$/.exec(code);
  if (fn) {
    const n = parseInt(fn[1], 10);
    if (n >= 1 && n <= 12) return 0x70 + (n - 1); // VK_F1 = 0x70
  }
  // Letras A-Z
  const letter = /^Key([A-Z])$/.exec(code);
  if (letter) return letter[1].charCodeAt(0); // 'A' = 0x41
  // Dígitos 0-9 (topo)
  const digit = /^Digit(\d)$/.exec(code);
  if (digit) return digit[1].charCodeAt(0); // '0' = 0x30
  // Alguns OEM úteis
  const oem: Record<string, number> = {
    Equal: 0xbb, // + =
    Minus: 0xbd, // - _
    BracketLeft: 0xdb,
    BracketRight: 0xdd,
    Semicolon: 0xba,
    Backslash: 0xdc,
    Comma: 0xbc,
    Period: 0xbe,
    Slash: 0xbf,
    Space: 0x20,
    Insert: 0x2d,
    Delete: 0x2e,
    Home: 0x24,
    End: 0x23,
    PageUp: 0x21,
    PageDown: 0x22,
  };
  return oem[code] ?? null;
}

// VK do Windows → rótulo legível.
export function vkToLabel(vk: number): string {
  if (vk >= 0x70 && vk <= 0x7b) return `F${vk - 0x70 + 1}`;
  if (vk >= 0x41 && vk <= 0x5a) return String.fromCharCode(vk);
  if (vk >= 0x30 && vk <= 0x39) return String.fromCharCode(vk);
  const map: Record<number, string> = {
    0xbb: "+", 0xbd: "-", 0xdb: "[", 0xdd: "]", 0xba: ";", 0xdc: "\\",
    0xbc: ",", 0xbe: ".", 0xbf: "/", 0x20: "Space", 0x2d: "Insert",
    0x2e: "Delete", 0x24: "Home", 0x23: "End", 0x21: "PgUp", 0x22: "PgDn",
  };
  return map[vk] ?? `0x${vk.toString(16).toUpperCase()}`;
}
