// Recupera offsets de campos do schema a partir do código de registro gerado:
//   LEA reg,[nome_do_campo] ... MOV qword [rX+0x8],reg ... MOV dword [rX+0x10],<offset>
// Para cada "Classe.campo": acha a string do campo, cada referência de código a ela,
// e o primeiro "MOV dword ptr [r + 0x10], imm" nas 12 instruções seguintes.
// Marca se a função referencia a string da classe (associação classe↔campo).
// Args: <arquivo_saida> <Classe.campo> [...]   Somente leitura.
//@category CS2
import ghidra.app.script.GhidraScript;
import ghidra.program.model.address.Address;
import ghidra.program.model.listing.Function;
import ghidra.program.model.listing.Instruction;
import ghidra.program.model.scalar.Scalar;
import ghidra.program.model.symbol.Reference;
import java.io.PrintWriter;
import java.nio.charset.StandardCharsets;
import java.util.ArrayList;
import java.util.HashSet;
import java.util.List;
import java.util.Set;

public class SchemaFieldScan extends GhidraScript {
    private List<Address> findCString(String s) throws Exception {
        byte[] pat = ("\0" + s + "\0").getBytes(StandardCharsets.US_ASCII);
        List<Address> out = new ArrayList<>();
        Address start = currentProgram.getMinAddress();
        while (true) {
            Address a = currentProgram.getMemory().findBytes(start, pat, null, true, monitor);
            if (a == null) break;
            out.add(a.add(1));
            start = a.add(1);
        }
        return out;
    }

    private Set<Function> funcsReferencing(List<Address> addrs) {
        Set<Function> fs = new HashSet<>();
        for (Address a : addrs)
            for (Reference r : getReferencesTo(a)) {
                Function f = getFunctionContaining(r.getFromAddress());
                if (f != null) fs.add(f);
            }
        return fs;
    }

    @Override
    protected void run() throws Exception {
        String[] args = getScriptArgs();
        try (PrintWriter out = new PrintWriter(args[0], "UTF-8")) {
            for (int i = 1; i < args.length; i++) {
                String[] cf = args[i].split("\\.");
                String cls = cf[0], field = cf[1];
                Set<Function> classFuncs = funcsReferencing(findCString(cls));
                List<Address> fieldStrs = findCString(field);
                out.printf("## %s.%s  fieldStrings=%d classFuncs=%d%n", cls, field, fieldStrs.size(), classFuncs.size());
                for (Address s : fieldStrs) {
                    for (Reference r : getReferencesTo(s)) {
                        Instruction ins = getInstructionAt(r.getFromAddress());
                        if (ins == null || !ins.getMnemonicString().equals("LEA")) continue;
                        Function f = getFunctionContaining(ins.getAddress());
                        Long off = null;
                        Instruction x = ins.getNext();
                        for (int k = 0; k < 12 && x != null; k++, x = x.getNext()) {
                            if (!x.getMnemonicString().equals("MOV") || x.getNumOperands() != 2) continue;
                            String op0 = x.getDefaultOperandRepresentation(0);
                            if (!op0.startsWith("dword ptr [") || !op0.endsWith(" + 0x10]")) continue;
                            Object[] o1 = x.getOpObjects(1);
                            if (o1.length == 1 && o1[0] instanceof Scalar sc) { off = sc.getUnsignedValue(); break; }
                        }
                        // Padrão 2 (callbacks de campo de rede, hash MurmurHash2 do nome):
                        //   MOV dword ptr [RSP + 0x28],<offset> ... LEA RDX,[nome]
                        Long off2 = null;
                        Instruction y = ins.getPrevious();
                        for (int k = 0; k < 8 && y != null; k++, y = y.getPrevious()) {
                            if (!y.getMnemonicString().equals("MOV") || y.getNumOperands() != 2) continue;
                            if (!y.getDefaultOperandRepresentation(0).equals("dword ptr [RSP + 0x28]")) continue;
                            Object[] o1 = y.getOpObjects(1);
                            if (o1.length == 1 && o1[0] instanceof Scalar sc) { off2 = sc.getUnsignedValue(); break; }
                        }
                        out.printf("   ref %s func %s classMatch=%s offset=%s netcb=%s%n", ins.getAddress(),
                                f != null ? f.getEntryPoint() : "?", f != null && classFuncs.contains(f),
                                off != null ? "0x" + Long.toHexString(off) : "-",
                                off2 != null ? "0x" + Long.toHexString(off2) : "-");
                    }
                }
            }
        }
    }
}
