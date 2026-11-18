// Descompila funções inteiras por endereço. Somente leitura.
// Args: <arquivo_saida> <0xVA> [...]
//@category CS2
import ghidra.app.decompiler.DecompInterface;
import ghidra.app.decompiler.DecompileResults;
import ghidra.app.script.GhidraScript;
import ghidra.program.model.listing.Function;
import java.io.PrintWriter;

public class Decomp extends GhidraScript {
    @Override
    protected void run() throws Exception {
        String[] a = getScriptArgs();
        DecompInterface dec = new DecompInterface();
        dec.openProgram(currentProgram);
        try (PrintWriter out = new PrintWriter(a[0], "UTF-8")) {
            for (int i = 1; i < a.length; i++) {
                Function f = getFunctionContaining(toAddr(Long.decode(a[i])));
                if (f == null) { out.println("// no function at " + a[i]); continue; }
                DecompileResults r = dec.decompileFunction(f, 120, monitor);
                out.printf("// ===== %s @ %s =====%n", f.getName(), f.getEntryPoint());
                out.println(r != null && r.decompileCompleted() ? r.getDecompiledFunction().getC() : "// decompile failed");
            }
        }
        dec.dispose();
    }
}
