// Para cada global (VA), lista referências e descompila as funções que o usam,
// imprimindo só as linhas relevantes. Somente leitura: rodar com -readOnly -noanalysis.
// Args: <arquivo_saida> <nome:0xVA> [<nome:0xVA> ...]
//@category CS2
import ghidra.app.decompiler.DecompInterface;
import ghidra.app.decompiler.DecompileResults;
import ghidra.app.script.GhidraScript;
import ghidra.program.model.address.Address;
import ghidra.program.model.listing.Function;
import ghidra.program.model.listing.Instruction;
import ghidra.program.model.symbol.Reference;
import java.io.PrintWriter;
import java.util.LinkedHashMap;
import java.util.LinkedHashSet;
import java.util.Map;
import java.util.Set;

public class GlobalUsage extends GhidraScript {
    private static final int MAX_FUNCS = 8;
    private static final int CONTEXT = 3;

    @Override
    protected void run() throws Exception {
        String[] args = getScriptArgs();
        try (PrintWriter out = new PrintWriter(args[0], "UTF-8")) {
            DecompInterface dec = new DecompInterface();
            dec.openProgram(currentProgram);
            for (int i = 1; i < args.length; i++) {
                String[] kv = args[i].split(":");
                Address a = toAddr(Long.decode(kv[1]));
                Reference[] refs = getReferencesTo(a);
                out.printf("######## %s @ %s  refs=%d  block=%s%n", kv[0], a, refs.length,
                        currentProgram.getMemory().getBlock(a) != null ? currentProgram.getMemory().getBlock(a).getName() : "?");
                Map<Function, Set<Address>> byFunc = new LinkedHashMap<>();
                for (Reference r : refs) {
                    Instruction ins = getInstructionAt(r.getFromAddress());
                    out.printf("  ref %s %-6s %s%n", r.getFromAddress(), r.getReferenceType(), ins != null ? ins.toString() : "");
                    Function f = getFunctionContaining(r.getFromAddress());
                    if (f != null) byFunc.computeIfAbsent(f, k -> new LinkedHashSet<>()).add(r.getFromAddress());
                }
                int n = 0;
                String sym = "DAT_" + a.toString().replaceFirst("^0+", "");
                for (Function f : byFunc.keySet()) {
                    if (n++ >= MAX_FUNCS) break;
                    DecompileResults res = dec.decompileFunction(f, 60, monitor);
                    if (res == null || !res.decompileCompleted()) {
                        out.printf("  -- %s @ %s: decompile failed%n", f.getName(), f.getEntryPoint());
                        continue;
                    }
                    String[] lines = res.getDecompiledFunction().getC().split("\n");
                    out.printf("  ---- func %s @ %s (%d lines) ----%n", f.getName(), f.getEntryPoint(), lines.length);
                    boolean[] keep = new boolean[lines.length];
                    for (int j = 0; j < lines.length; j++) {
                        if (lines[j].contains(sym) || lines[j].toLowerCase().contains(a.toString().replaceFirst("^0+", ""))) {
                            for (int k = Math.max(0, j - CONTEXT); k <= Math.min(lines.length - 1, j + CONTEXT); k++) keep[k] = true;
                        }
                    }
                    for (int j = 0; j < lines.length; j++) if (keep[j] || j < 1) out.println("    " + lines[j]);
                }
                out.println();
            }
            dec.dispose();
        }
    }
}
