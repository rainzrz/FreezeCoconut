// Descompila todas as funções que referenciam um endereço e imprime cada linha que casa o regex.
// Args: <arquivo_saida> <0xVA> <regex>   Somente leitura.
//@category CS2
import ghidra.app.decompiler.DecompInterface;
import ghidra.app.decompiler.DecompileResults;
import ghidra.app.script.GhidraScript;
import ghidra.program.model.listing.Function;
import ghidra.program.model.symbol.Reference;
import java.io.PrintWriter;
import java.util.LinkedHashSet;
import java.util.Set;
import java.util.regex.Pattern;

public class LineGrep extends GhidraScript {
    @Override
    protected void run() throws Exception {
        String[] a = getScriptArgs();
        Pattern p = Pattern.compile(a[2]);
        Set<Function> fs = new LinkedHashSet<>();
        for (Reference r : getReferencesTo(toAddr(Long.decode(a[1])))) {
            Function f = getFunctionContaining(r.getFromAddress());
            if (f != null) fs.add(f);
        }
        DecompInterface dec = new DecompInterface();
        dec.openProgram(currentProgram);
        try (PrintWriter out = new PrintWriter(a[0], "UTF-8")) {
            for (Function f : fs) {
                DecompileResults r = dec.decompileFunction(f, 60, monitor);
                if (r == null || !r.decompileCompleted()) continue;
                for (String line : r.getDecompiledFunction().getC().split("\n"))
                    if (p.matcher(line).find()) out.println(f.getEntryPoint() + "\t" + line.trim());
            }
        }
        dec.dispose();
    }
}
