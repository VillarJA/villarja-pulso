using Pulso.Nucleo;

namespace Pulso.Pruebas;

/// <summary>
/// Encontrar claude, codex y agy aunque no esten en el PATH (idea del PR #1 de Alex Oller). Se monta
/// en una carpeta temporal la estructura real que dejan las apps de escritorio en este sistema.
/// </summary>
public sealed class EjecutablesPruebas : IDisposable
{
    readonly string _casa = Path.Combine(Path.GetTempPath(), "pulso-exe-" + Guid.NewGuid().ToString("N"));
    static readonly bool W = OperatingSystem.IsWindows();

    Entorno Entorno(string? path = null) => new(_casa, Path.Combine(_casa, "AppData", "Local"), Path.Combine(_casa, "AppData", "Roaming"), path ?? "", W, OperatingSystem.IsMacOS());

    string Crear(string relativa, DateTime? cuando = null)
    {
        var f = Path.Combine(_casa, relativa.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(f)!);
        File.WriteAllText(f, "x");
        if (cuando is { } c) File.SetLastWriteTimeUtc(f, c);
        return f;
    }

    [Fact]
    public void ClaudeDeLaAppDeEscritorioLaVersionMasReciente()
    {
        string vieja, nueva;
        if (W)
        {
            // Como en un equipo real: %LOCALAPPDATA%\Claude-Data\<paquete>\claude-code\<version>\<hash>\claude.exe
            vieja = Crear("AppData/Local/Claude-Data/claude_abc/claude-code/2.1.300/aaa/claude.exe", new DateTime(2026, 11, 1));
            nueva = Crear("AppData/Local/Claude-Data/claude_abc/claude-code/2.1.345/bbb/claude.exe", new DateTime(2026, 12, 14));
        }
        else
        {
            vieja = Crear(".vscode/extensions/anthropic.claude-code-2.1.300/resources/native-binary/claude", new DateTime(2026, 11, 1));
            nueva = Crear(".vscode/extensions/anthropic.claude-code-2.1.345/resources/native-binary/claude", new DateTime(2026, 12, 14));
        }
        Assert.Equal(nueva, Ejecutables.Resolver("claude", Entorno()));
    }

    [Fact]
    public void CodexDeLaAppDeEscritorio()
    {
        var esperado = W ? Crear("AppData/Local/OpenAI/Codex/bin/f71a721e/codex.exe") : Crear(".local/bin/codex");
        Assert.Equal(esperado, Ejecutables.Resolver("codex", Entorno()));
    }

    [Fact]
    public void CodexDeLaAppMsixLaVersionMasAlta()
    {
        // La app de Codex de ahora es MSIX: codex.exe va dentro del paquete (C:\Program Files\WindowsApps,
        // que no se deja listar; la ruta sale del registro). Una copia vieja en %LOCALAPPDATA% de la
        // instalacion anterior no debe ganarle (Alex Oller, 21-dic-2026).
        if (!W) return;
        Crear("AppData/Local/OpenAI/Codex/bin/f71a721e/codex.exe");
        var vieja = Path.Combine(_casa, "WindowsApps", "OpenAI.Codex_26.999.1.0_x64__2p2nqsd0c76g0");
        var nueva = Path.Combine(_casa, "WindowsApps", "OpenAI.Codex_26.1215.5372.0_x64__2p2nqsd0c76g0");
        Crear(@"WindowsApps/OpenAI.Codex_26.999.1.0_x64__2p2nqsd0c76g0/app/resources/codex.exe");
        var esperado = Crear(@"WindowsApps/OpenAI.Codex_26.1215.5372.0_x64__2p2nqsd0c76g0/app/resources/codex.exe");
        var e = Entorno() with { Paquetes = [vieja, nueva, Path.Combine(_casa, "WindowsApps", "OpenAI.Codex_27.1.0.0_x64__sin_archivo")] };
        Assert.Equal(esperado, Ejecutables.Resolver("codex", e));
    }

    [Fact]
    public void ElDelPathGana()
    {
        Crear(W ? "AppData/Local/Claude-Data/claude_abc/claude-code/2.1.345/bbb/claude.exe" : ".local/bin/claude");
        var enPath = Crear(W ? "herramientas/claude.cmd" : "herramientas/claude");
        Assert.Equal(enPath, Ejecutables.Resolver("claude", Entorno(Path.Combine(_casa, "herramientas"))));
    }

    [Fact]
    public void AntigravityEnSuCarpeta()
    {
        var esperado = Crear(W ? ".gemini/bin/agy.exe" : ".gemini/bin/agy");
        Assert.Equal(esperado, Ejecutables.Resolver("agy", Entorno()));
    }

    [Fact]
    public void MuseDelInstaladorDeMeta()
    {
        var esperado = Crear(W ? "AppData/Local/Programs/muse/muse.cmd" : ".local/bin/muse");
        Assert.Equal(esperado, Ejecutables.Resolver("muse", Entorno()));
    }

    [Fact]
    public void SiNoEstaNull()
    {
        Directory.CreateDirectory(_casa);
        Assert.Null(Ejecutables.Resolver("codex", Entorno(Path.Combine(_casa, "nada"))));
    }

    public void Dispose() { try { Directory.Delete(_casa, true); } catch (IOException) { } }
}
