@echo off
setlocal
rem Modo desenvolvimento: painel React com HMR (Vite) + C# com Hot Reload (dotnet watch).
rem O app exige administrador (app.manifest), entao o script se eleva como o run.bat.
net session >nul 2>&1
if %errorlevel% neq 0 (
    powershell -NoProfile -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)
cd /d "%~dp0"
title FreezeCoconut - dotnet watch

if not exist "panel-ui\node_modules" (
    echo [dev] Instalando dependencias do painel...
    pushd panel-ui
    call npm install
    popd
)

echo [dev] Subindo o Vite em http://127.0.0.1:5173 ...
start "FreezeCoconut - Vite (painel)" /D "%~dp0panel-ui" cmd /k npm run dev -- --host 127.0.0.1 --port 5173 --strictPort

powershell -NoProfile -Command "$t=[DateTime]::Now.AddSeconds(40); while([DateTime]::Now -lt $t){ try { $c=New-Object Net.Sockets.TcpClient('127.0.0.1',5173); $c.Close(); exit 0 } catch { Start-Sleep -Milliseconds 300 } }; exit 1"
if errorlevel 1 echo [dev] AVISO: o Vite nao respondeu em 40s. Recarregue o painel (F5 dentro dele) quando subir.

set FC_DEV=1
set FC_DEV_URL=http://127.0.0.1:5173/
set DOTNET_WATCH_RESTART_ON_RUDE_EDIT=1

echo.
echo [dev] Painel: salve um .tsx/.css e a UI atualiza sozinha.
echo [dev] C#: salve um .cs; edicoes dentro de metodos entram ao vivo,
echo [dev]     mudancas estruturais reiniciam o app automaticamente.
echo [dev] Ctrl+R reinicia na mao, Ctrl+C encerra.
echo.
dotnet watch --project FreezeCoconut\FreezeCoconut.csproj run
