// Imprime N instruções antes e depois de cada endereço dado. Somente leitura.
// Args: <arquivo_saida> <antes> <depois> <0xVA> [<0xVA> ...]
//@category CS2
import ghidra.app.script.GhidraScript;
import ghidra.program.model.listing.Function;
import ghidra.program.model.listing.Instruction;
import java.io.PrintWriter;

public class Disasm extends GhidraScript {
    @Override
    protected void run() throws Exception {
        String[] a = getScriptArgs();
        int before = Integer.parseInt(a[1]), after = Integer.parseInt(a[2]);
        try (PrintWriter out = new PrintWriter(a[0], "UTF-8")) {
            for (int i = 3; i < a.length; i++) {
                Instruction at = getInstructionAt(toAddr(Long.decode(a[i])));
                Function f = getFunctionContaining(toAddr(Long.decode(a[i])));
                out.printf("==== %s (func %s @ %s)%n", a[i], f != null ? f.getName() : "?", f != null ? f.getEntryPoint() : "?");
                if (at == null) { out.println("  no instruction"); continue; }
                Instruction s = at;
                for (int k = 0; k < before && s.getPrevious() != null; k++) s = s.getPrevious();
                for (Instruction x = s; x != null; x = x.getNext()) {
                    out.printf("  %s%s  %s%n", x.getAddress().equals(at.getAddress()) ? ">" : " ", x.getAddress(), x);
                    if (x.getAddress().compareTo(at.getAddress()) > 0 && --after < 0) break;
                }
                after = Integer.parseInt(a[2]);
            }
        }
    }
}
