#!/bin/sh
# Wrapper: REA 6.9.0 com Node portátil 24.22.3 + Ghidra 12.1.4
export GHIDRA_INSTALL_DIR='C:\tools\ghidra_12.1.4_PUBLIC'
export JAVA_HOME='C:\Program Files\Eclipse Adoptium\jdk-21.0.11.10-hotspot'
export REA_ANALYSIS_PROVIDER=ghidra
exec /c/tools/node-v24.22.3-win-x64/node.exe /c/tools/rea/node_modules/rea-agents/scripts/rea.mjs "$@"
