using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using SharpDX.Mathematics.Interop;

// -----------------------------------------------------------------------
// Shared types
// -----------------------------------------------------------------------

public struct Vector3
{
    public float X, Y, Z;
    public Vector3(float x, float y, float z) { X = x; Y = y; Z = z; }
}

public struct Matrix4x4
{
    private readonly float[,] _m;
    public Matrix4x4() { _m = new float[4, 4]; }
    public float this[int r, int c] { get => _m[r, c]; set => _m[r, c] = value; }
}

public struct QAngle
{
    public float Pitch, Yaw, Roll;
    public QAngle(float pitch, float yaw, float roll) { Pitch = pitch; Yaw = yaw; Roll = roll; }
    public override string ToString() => $"P:{Pitch:F2} Y:{Yaw:F2} R:{Roll:F2}";
}

public static class AngleMath
{
    private const float RadToDeg = 180f / MathF.PI;
    public static QAngle CalcAngle(Vector3 origin, Vector3 target)
    {
        float dX = target.X - origin.X;
        float dY = target.Y - origin.Y;
        float dZ = target.Z - origin.Z;
        float hyp   = MathF.Sqrt(dX * dX + dY * dY);
        float pitch = -MathF.Atan2(dZ, hyp) * RadToDeg;
        float yaw   =  MathF.Atan2(dY, dX) * RadToDeg;
        return new QAngle(pitch, yaw, 0f);
    }
}

public class DemoPoint
{
    public string  Label;
    public Vector3 WorldPos;
    public RawColor4 DotColor;
    public RawColor4 LineColor;

    public DemoPoint(string label, Vector3 pos, RawColor4 dotColor, RawColor4 lineColor)
    {
        Label    = label;
        WorldPos = pos;
        DotColor = dotColor;
        LineColor = lineColor;
    }
}

// -----------------------------------------------------------------------
// Main entry point
// -----------------------------------------------------------------------

internal static class Program
{
    [DllImport("user32.dll")] static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd, out System.Drawing.Rectangle r);
    [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd, ref System.Drawing.Point pt);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr hwnd, int nCmdShow);

    private static ControlPanel _panel;

    static void Log(string msg)
    {
        _panel?.AddLog(msg);
    }

    static void LogCrash(string origem, Exception ex)
    {
        try
        {
            string path = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log");
            string msg = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {origem}\n{ex}\n\n";
            System.IO.File.AppendAllText(path, msg);
        }
        catch { }
    }

    [STAThread]
    static void Main()
    {
        // Captura qualquer exceção não tratada e grava em crash.log antes de morrer.
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            LogCrash("UnhandledException", e.ExceptionObject as Exception ?? new Exception(e.ExceptionObject?.ToString()));
        Application.ThreadException += (_, e) => LogCrash("ThreadException", e.Exception);
        System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, e) => { LogCrash("UnobservedTask", e.Exception); e.SetObserved(); };

        Application.EnableVisualStyles();
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

        // Cria o painel imediatamente — não espera offsets
        _panel = new ControlPanel();

        // Redireciona logs do EntityReader pro painel
        EntityReader.LogCallback = (msg) => Log(msg);

        // Atualiza offsets em background — não bloqueia a UI
        System.Threading.Tasks.Task.Run(() =>
        {
            bool ok = OffsetUpdater.Update();
            _panel?.Invoke(() =>
            {
                foreach (var msg in OffsetUpdater.Logs)
                    Log(msg);
                Log(ok ? "Offsets atualizados" : "Offsets: usando defaults (sem internet?)");
                Log($"EntityList=0x{OffsetUpdater.dwEntityList:X} ViewMatrix=0x{OffsetUpdater.dwViewMatrix:X}");
            });
        });

        // Detecta tamanho da janela do CS2
        IntPtr csHwnd = FindWindow(null, "Counter-Strike 2");
        int sw = 1920, sh = 1080;
        if (csHwnd != IntPtr.Zero)
        {
            GetClientRect(csHwnd, out var rect);
            if (rect.Width > 0 && rect.Height > 0)
            {
                sw = rect.Width;
                sh = rect.Height;
            }
        }
        Log($"Resolucao: {sw}x{sh}");

        var overlay = new DirectXOverlay(sw, sh);

        // --- Render thread ---
        var renderThread = new Thread(() =>
        {
            while (!overlay.IsReady && !overlay.IsDisposed)
                Thread.Sleep(10);

            // Espera os offsets carregarem antes de ler entidades.
            // Sem isso, a primeira leitura usa os defaults antigos -> Players: 0 (race condition).
            while (!OffsetUpdater.Ready && !overlay.IsDisposed)
                Thread.Sleep(10);

            bool debuggedEntities = false;
            int lastPlayerCount = -1;
            int syncCounter = 0;
            var rng = new Random();

            while (!overlay.IsDisposed)
            {
              try
              {
                // Re-sincroniza tamanho/posição a cada ~2s
                if (syncCounter++ % 250 == 0)
                {
                    IntPtr hw = FindWindow(null, "Counter-Strike 2");
                    if (hw != IntPtr.Zero)
                    {
                        GetClientRect(hw, out var r);
                        if (r.Width > 0 && r.Height > 0)
                            overlay.SyncSize(r.Width, r.Height);

                        var pt = new System.Drawing.Point(0, 0);
                        ClientToScreen(hw, ref pt);
                        // Ignora posição de janela minimizada/oculta (~ -32000),
                        // senão o overlay some para fora da tela.
                        if (pt.X > -30000 && pt.Y > -30000)
                            overlay.SyncPosition(pt);
                    }
                }

                Matrix4x4 viewMatrix = MemoryReader.IsAttached
                    ? MemoryReader.ReadViewMatrix()
                    : FallbackMatrix();

                var players = MemoryReader.IsAttached && MemoryReader.Provider != null
                    ? EntityReader.ReadPlayers(MemoryReader.Provider, logOnce: !debuggedEntities)
                    : new List<EntityReader.PlayerInfo>();

                if (!debuggedEntities)
                {
                    Log($"Players: {players.Count} encontrado(s)");
                    debuggedEntities = true;
                    lastPlayerCount = players.Count;
                }
                else if (players.Count != lastPlayerCount)
                {
                    // Re-loga quando a contagem muda (ex.: entrou numa partida depois de abrir o overlay)
                    Log($"Players: {players.Count} encontrado(s)");
                    lastPlayerCount = players.Count;
                }

                overlay.BeginFrame();

                if (Settings.ShowOverlay)
                {
                    var localPos = EntityReader.LocalPlayerPos;

                    foreach (var p in players)
                    {
                        bool isEnemy = p.Team != EntityReader.LocalTeam;

                        if (isEnemy && !Settings.ShowEnemies) continue;
                        if (!isEnemy && !Settings.ShowAllies) continue;

                        var color = isEnemy ? Settings.EnemyColor : Settings.AllyColor;

                        float dx = p.Origin.X - localPos.X;
                        float dy = p.Origin.Y - localPos.Y;
                        float dz = p.Origin.Z - localPos.Z;
                        float dist = MathF.Sqrt(dx * dx + dy * dy + dz * dz) / 39.37f;

                        bool inRange = dist >= Settings.VisDistMinM && dist <= Settings.VisDistMaxM;

                        if (inRange)
                        {
                            if (Settings.ShowMarker)
                                OverlayRenderer.DrawPlayer(
                                    overlay, p.HeadPos, viewMatrix,
                                    color, Settings.DotRadius, Settings.Marker,
                                    p.Name, p.Health, dist);

                            if (Settings.ShowSkeleton && !IsLocalPlayer(p, localPos))
                                OverlayRenderer.DrawSkeleton(overlay, p.Bones, viewMatrix, Settings.SkeletonColor);
                        }
                    }

                }

                overlay.EndFrame();
              }
              catch (Exception ex)
              {
                  // Nunca deixa uma exceção transitória (SharpDX durante resize,
                  // leitura de memória falha) matar o processo. Loga e continua.
                  LogCrash("RenderLoop", ex);
                  Thread.Sleep(50);
              }

                // Jitter aleatório no intervalo (6-12ms) para não ter frequência fixa
                Thread.Sleep(6 + rng.Next(7));
            }
        })
        { IsBackground = true };

        overlay.Shown += (_, _) =>
        {
            if (csHwnd != IntPtr.Zero)
            {
                var pt = new System.Drawing.Point(0, 0);
                ClientToScreen(csHwnd, ref pt);
                if (pt.X > -30000 && pt.Y > -30000)
                {
                    overlay.Location = pt;
                    Log($"CS2 encontrado em ({pt.X},{pt.Y})");
                }
                else
                {
                    Log($"CS2 minimizado ({pt.X},{pt.Y}) - restaure a janela do jogo");
                }
            }
            else
            {
                Log("CS2 nao encontrado");
            }

            if (!MemoryReader.Attach())
                Log("Sem jogo — modo dummy");
            else
                Log("Conectado ao CS2");

            renderThread.Start();

            // Aguarda D2D inicializar, depois força um frame limpo antes de dar foco ao CS2
            System.Threading.Tasks.Task.Run(() =>
            {
                while (!overlay.IsReady && !overlay.IsDisposed)
                    Thread.Sleep(10);
                Thread.Sleep(80); // garante que o primeiro frame foi desenhado

                if (csHwnd != IntPtr.Zero)
                {
                    ShowWindow(csHwnd, 9); // SW_RESTORE
                    SetForegroundWindow(csHwnd);
                }
            });
        };

        overlay.FormClosed += (_, _) =>
        {
            MemoryReader.Detach();
            _panel?.Close();
        };

        _panel.FormClosed += (_, _) =>
        {
            overlay?.Close();
        };

        // Mostra ambas as janelas
        _panel.Show();
        Application.Run(overlay);
    }

    // Considera local player quando a origem é idêntica à posição lida pelo EntityReader
    static bool IsLocalPlayer(EntityReader.PlayerInfo p, Vector3 localPos)
    {
        return MathF.Abs(p.Origin.X - localPos.X) < 0.1f
            && MathF.Abs(p.Origin.Y - localPos.Y) < 0.1f
            && MathF.Abs(p.Origin.Z - localPos.Z) < 0.1f;
    }

    static Matrix4x4 FallbackMatrix()
    {
        var m = new Matrix4x4();
        m[0, 0] = 1f; m[1, 1] = 1f; m[2, 2] = 1f; m[3, 3] = 1f;
        return m;
    }
}
