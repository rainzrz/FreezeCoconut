// Grava no projeto Ghidra os nomes e comentários dos achados da build 2000946.
// ESCREVE no projeto (não usar -readOnly). Não toca no binário do jogo.
// Args: <arquivo_relatorio>
//@category CS2
import ghidra.app.script.GhidraScript;
import ghidra.program.model.address.Address;
import ghidra.program.model.listing.CodeUnit;
import ghidra.program.model.listing.Function;
import ghidra.program.model.symbol.SourceType;
import java.io.PrintWriter;

public class ApplyNames extends GhidraScript {
    private static final String DOC = "docs/re (FreezeCoconut) build 2000946";

    private static final String[][] DATA = {
        {"0x18270c680", "g_pGameEntitySystem", "dwEntityList/dwGameEntitySystem RVA 0x270C680. CGameEntitySystem*. Escrito em GameEntitySystem_Create e GameEntitySystem_SetGlobalAndInit. " + DOC},
        {"0x1823612e0", "g_pEntityChunkTable", "= g_pGameEntitySystem + 0x10. chunk=*(t+((h&0x7FFF)>>9)*8); identity=chunk+(h&0x1FF)*0x70. " + DOC},
        {"0x1823ad148", "g_pGameEntitySystem_Copy", "Copia do ponteiro do sistema gravada em GameEntitySystem_Init. " + DOC},
        {"0x18252ed78", "g_LocalPlayerController", "dwLocalPlayerController RVA 0x252ED78. CCSPlayerController*[slot]; slot 0 = local. +0x6BC = m_hPawn. " + DOC},
        {"0x18255ce50", "g_ViewMatrix", "dwViewMatrix RVA 0x255CE50. float[4][4] por slot (passo 0x40), mundo->clip row-major. " + DOC},
        {"0x18255cdd0", "g_CameraMatrix0", "Hipotese: mundo->view. Gravada junto da view matrix por FUN_1803b6c00. " + DOC},
        {"0x18255ce10", "g_CameraMatrix1", "Hipotese: view->projecao. Gravada junto da view matrix por FUN_1803b6c00. " + DOC},
        {"0x182223ad0", "g_pGlobalVars", "dwGlobalVars RVA 0x2223AD0. CGlobalVarsBase*. +0x30 curtime (347 usos), +0x34 frametime (115 usos, multiplicacoes). " + DOC},
        {"0x1824bd9e8", "g_pPlantedC4Head", "dwPlantedC4 RVA 0x24BD9E8. C_PlantedC4* cabeca de lista ligada; no em +0x1270, next em +0x1280. NAO e CUtlVector. " + DOC},
    };

    private static final String[][] FUNCS = {
        {"0x1815add30", "GameEntitySystem_Create", "Aloca 0x2120 bytes, constroi (FUN_1815a8a90) e grava em g_pGameEntitySystem."},
        {"0x1815b8bd0", "GameEntitySystem_SetGlobalAndInit", "MOV [g_pGameEntitySystem],RCX; JMP GameEntitySystem_Init. Local da assinatura a2x dwEntityList."},
        {"0x1815b4b80", "GameEntitySystem_Init", "g_pEntityChunkTable = this+0x10; g_pGameEntitySystem_Copy = this."},
        {"0x1815bd640", "GameEntitySystem_Teardown", "Zera g_pEntityChunkTable, g_pGameEntitySystem_Copy e campos +0x2104/+0x2108/+0x2114."},
        {"0x1815af600", "GameEntitySystem_Destroy", "Chama Teardown, vtable+0x50 e zera g_pGameEntitySystem."},
        {"0x1809f2f40", "Unk_IncCounter2120", "INC [RCX+0x2120] se indice<0x4000. a2x chama de highestEntityIndex; e contador. Em aberto (unknown entity-system)."},
        {"0x180c10520", "ProjectWorldToNdc", "x=row0.p+m3, y=row1.p+m7, w=row3.p+m15; w<0.001 -> atras da camera. Igual a MathUtil.WorldToScreen."},
        {"0x180c0a9c0", "GetViewMatrixForSlot", "return &g_ViewMatrix + slot*0x40."},
        {"0x180966770", "GetLocalPlayerControllerForSlot", "return g_LocalPlayerController[slot]."},
        {"0x180ca31b0", "PlantedC4_LinkIntoList", "if (g_pPlantedC4Head == 0) g_pPlantedC4Head = this."},
        {"0x180ca3af0", "PlantedC4_UnlinkFromList", "g_pPlantedC4Head = this[0x250] (+0x1280 = next)."},
        {"0x18087a2d0", "SchemaFields_CCSPlayerController", "Registros 0x50: [+8]=nome, [+0x10]=offset. Ex.: m_hPlayerPawn=0x92C."},
        {"0x180cedf50", "NetFieldCallbacks_C_PlantedC4", "MOV [RSP+0x28],offset; MurmurHash2(nome); LEA RDX,nome. m_nBombSite=0x128C etc."},
    };

    @Override
    protected void run() throws Exception {
        try (PrintWriter out = new PrintWriter(getScriptArgs()[0], "UTF-8")) {
            for (String[] d : DATA) {
                Address a = toAddr(Long.decode(d[0]));
                createLabel(a, d[1], true, SourceType.USER_DEFINED);
                setPlateComment(a, d[2]);
                out.printf("data %s -> %s%n", a, getSymbolAt(a));
            }
            for (String[] f : FUNCS) {
                Address a = toAddr(Long.decode(f[0]));
                Function fn = getFunctionAt(a);
                if (fn == null) { out.printf("func %s -> SEM FUNCAO%n", a); continue; }
                fn.setName(f[1], SourceType.USER_DEFINED);
                fn.setComment(f[2] + " " + DOC);
                out.printf("func %s -> %s%n", a, fn.getName());
            }
        }
    }
}
