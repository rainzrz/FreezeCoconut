"""Scanner estático de assinaturas no estilo do a2x/cs2-dumper, sobre o PE em disco.

Tokens de padrão (sintaxe do pattern! do a2x):
  hh      byte literal              ?      byte qualquer
  ${'}    disp32 RIP-relativo: o RESULTADO é o alvo (fim do campo + disp)
  ${}     disp32 RIP-relativo seguido só para casar (qualquer 4 bytes aqui)
  [N]     N bytes quaisquer         uN     inteiro de N bytes capturado (valor)
Saída: RVA do alvo (para ${'}) ou valor capturado (para uN). Uso: python -I sigscan.py <dll>
"""
import re, struct, sys, json

def sections(pe):
    e = struct.unpack_from("<I", pe, 0x3C)[0]
    assert pe[e:e+4] == b"PE\0\0"
    nsec = struct.unpack_from("<H", pe, e + 6)[0]
    optsz = struct.unpack_from("<H", pe, e + 20)[0]
    base = struct.unpack_from("<Q", pe, e + 24 + 24)[0]
    out = []
    for i in range(nsec):
        o = e + 24 + optsz + 40 * i
        name = pe[o:o+8].rstrip(b"\0").decode()
        vsize, va, rsize, rptr, chars = struct.unpack_from("<IIII", pe, o + 8) + (struct.unpack_from("<I", pe, o + 36)[0],)
        out.append(dict(name=name, va=va, vsize=vsize, rptr=rptr, rsize=rsize, chars=chars))
    return base, out

def compile_pattern(p):
    toks = re.findall(r"\$\{'\}|\$\{\}|\[\d+\]|u\d|\?|[0-9a-fA-F]{2}", p.replace(" ", ""))
    rx, groups = b"", []
    for t in toks:
        if t == "${'}": rx += b"(.{4})"; groups.append(("target", 4))
        elif t == "${}": rx += b".{4}"
        elif t.startswith("["): rx += b".{%d}" % int(t[1:-1])
        elif t.startswith("u"): n = int(t[1:]); rx += b"(.{%d})" % n; groups.append(("value", n))
        elif t == "?": rx += b"."
        else: rx += re.escape(bytes([int(t, 16)]))
    return re.compile(rx, re.S), groups

SIGS = {
    "dwEntityList": "48890d${'} e9${} cc",
    "dwGameEntitySystem": "488b1d${'} 48891d[4] 4c63b3",
    "dwGameEntitySystem_highestEntityIndex": "ff81u4 4885d2",
    "dwGlobalVars": "488915${'} 488942",
    "dwLocalPlayerController": "488b05${'} 4189be",
    "dwPlantedC4": "488b05${'} 4532c0 4885c0 74? 443880",
    "dwViewMatrix": "488d0d${'} 48c1e006",
}

def main(path):
    pe = open(path, "rb").read()
    base, secs = sections(pe)
    text = [s for s in secs if s["chars"] & 0x20000000]  # executáveis
    res = {"image_base": hex(base), "sections": [(s["name"], hex(s["va"]), hex(s["vsize"])) for s in secs], "results": {}}
    for name, pat in SIGS.items():
        rx, groups = compile_pattern(pat)
        hits = []
        for s in text:
            blob = pe[s["rptr"]:s["rptr"] + s["rsize"]]
            for m in rx.finditer(blob):
                h = {"match_rva": hex(s["va"] + m.start())}
                for gi, (kind, n) in enumerate(groups, 1):
                    raw = m.group(gi)
                    if kind == "target":
                        disp = struct.unpack("<i", raw)[0]
                        field_rva = s["va"] + m.start(gi)
                        h["target_rva"] = hex(field_rva + 4 + disp)
                    else:
                        h["value"] = hex(int.from_bytes(raw, "little"))
                hits.append(h)
        uniq = sorted({h.get("target_rva") or h.get("value") for h in hits})
        res["results"][name] = {"pattern": pat, "matches": len(hits), "distinct": uniq, "first_hits": hits[:4]}
    print(json.dumps(res, indent=1))

if __name__ == "__main__":
    main(sys.argv[1])
