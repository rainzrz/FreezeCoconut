#!/bin/sh
# Roda um GhidraScript em modo somente leitura no projeto do client.dll.
# Uso: ghidra-run.sh <Script.java> <args...>
export JAVA_HOME='C:\Program Files\Eclipse Adoptium\jdk-21.0.11.10-hotspot'
export MAXMEM=4G
S="$1"; shift
cmd //c "C:\tools\ghidra_12.1.4_PUBLIC\support\analyzeHeadless.bat C:\tools\cs2-analysis\ghidra cs2_client -process client.dll -noanalysis -readOnly -scriptPath C:\tools\cs2-analysis\scripts -postScript $S $*" > /c/tools/cs2-analysis/ghidra/last_script.log 2>&1
rc=$?
grep -E "SCRIPT ERROR|Exception" /c/tools/cs2-analysis/ghidra/last_script.log | head -3
exit $rc
