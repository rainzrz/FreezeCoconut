// Descompila todas as funções que referenciam um endereço e imprime por inteiro
// as que casam TODOS os regex dados. Somente leitura.
// Args: <arquivo_saida> <0xVA> <maxImpressas> <regex1> [<regex2> ...]
//@category CS2
import ghidra.app.decompiler.DecompInterface;
import ghidra.app.decompiler.DecompileResults;
import ghidra.app.script.GhidraScript;
import ghidra.program.model.address.Address;
import ghidra.program.model.listing.Function;
import ghidra.program.model.symbol.Reference;
import java.io.PrintWriter;
import java.util.LinkedHashSet;
import java.util.Set;
import java.util.regex.Pattern;

public class FuncGrep extends GhidraScript {
    @Override
    protected void run() throws Exception {
        String[] a = getScriptArgs();
        Address target = toAddr(Long.decode(a[1]));
        int max = Integer.parseInt(a[2]);
        Pattern[] pats = new Pattern[a.length - 3];
        for (int i = 3; i < a.length; i++) pats[i - 3] = Pattern.compile(a[i]);

        Set<Function> funcs = new LinkedHashSet<>();
        for (Reference r : getReferencesTo(target)) {
            Function f = getFunctionContaining(r.getFromAddress());
            if (f != null) funcs.add(f);
        }
        DecompInterface dec = new DecompInterface();
        dec.openProgram(currentProgram);
        int matched = 0, printed = 0;
        try (PrintWriter out = new PrintWriter(a[0], "UTF-8")) {
            out.printf("target=%s funcs=%d patterns=%d%n", target, funcs.size(), pats.length);
            for (Function f : funcs) {
                DecompileResults res = dec.decompileFunction(f, 60, monitor);
                if (res == null || !res.decompileCompleted()) continue;
                String c = res.getDecompiledFunction().getC();
                boolean all = true;
                for (Pattern p : pats) if (!p.matcher(c).find()) { all = false; break; }
                if (!all) continue;
                matched++;
                out.printf("MATCH %s @ %s%n", f.getName(), f.getEntryPoint());
                if (printed++ < max) out.println(c);
            }
            out.printf("matched=%d%n", matched);
        }
        dec.dispose();
    }
}
