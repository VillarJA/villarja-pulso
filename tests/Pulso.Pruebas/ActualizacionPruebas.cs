using System.Formats.Tar;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Pulso.Nucleo;

namespace Pulso.Pruebas;

/// <summary>Aviso de actualizacion: version, JSON de la Release, hash y zip (docs/diseno/actualizar.md).</summary>
[Collection("rutas")]
public sealed class ActualizacionPruebas : IDisposable
{
    readonly string _antes = Rutas.Datos;
    readonly string _carpeta = Path.Combine(Path.GetTempPath(), "pulso-act-" + Guid.NewGuid().ToString("N"));
    static readonly Version V090 = new(0, 9, 0);

    public ActualizacionPruebas() => Rutas.Datos = _carpeta;

    static string Release(string tag, bool pre = false, string? origen = null, bool setup = false)
    {
        var o = origen ?? $"https://github.com/{Actualizacion.Repo}/releases/download/{tag}";
        var v = tag.TrimStart('v');
        var assets = string.Join(",", new[] { "win-x64.zip", "linux-x64.tar.gz", "osx-arm64.tar.gz", "osx-x64.tar.gz" }.Concat(setup ? ["win-x64-setup.exe"] : [])
            .SelectMany(suf => new[] { $"Pulso-v{v}-{suf}", $"Pulso-v{v}-{suf}.sha256" })
            .Select(n => $$"""{"name":"{{n}}","browser_download_url":"{{o}}/{{n}}"}"""));
        return $$"""
            {"tag_name":"{{tag}}","html_url":"https://github.com/{{Actualizacion.Repo}}/releases/tag/{{tag}}","draft":false,"prerelease":{{(pre ? "true" : "false")}},
             "assets":[{{assets}}]}
            """;
    }

    [Fact]
    public void EnWindowsPrefiereElInstalador()
    {
        var n = Actualizacion.Interpretar(Release("v0.14.0", setup: true), V090)!;
        Assert.True(n.EsSetup);
        Assert.EndsWith("Pulso-v0.14.0-win-x64-setup.exe", n.Zip);
        Assert.EndsWith("Pulso-v0.14.0-win-x64-setup.exe.sha256", n.Sha);
        // Sin instalador en la Release (las de antes de la 0.14), el zip.
        var z = Actualizacion.Interpretar(Release("v0.13.0"), V090)!;
        Assert.False(z.EsSetup);
        Assert.EndsWith("Pulso-v0.13.0-win-x64.zip", z.Zip);
        // Linux y macOS no cambian aunque haya instalador de Windows.
        Assert.EndsWith("linux-x64.tar.gz", Actualizacion.Interpretar(Release("v0.14.0", setup: true), V090, Paquete.Linux)!.Zip);
    }

    [Fact]
    public void ElInstaladorSeGuardaSoloConSuHash()
    {
        var bytes = "MZ instalador de prueba"u8.ToArray();
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        Assert.Throws<InvalidDataException>(() => Actualizacion.Guardar(bytes, new string('0', 64), new Version(0, 14, 0)));
        var ruta = Actualizacion.Guardar(bytes, hash, new Version(0, 14, 0));
        Assert.Equal(bytes, File.ReadAllBytes(ruta));
        Assert.StartsWith(_carpeta, ruta);
        Assert.EndsWith("Pulso-v0.14.0-setup.exe", ruta);
    }

    [Fact]
    public void ActualizarEnSilencioNoTocaLasTareas() =>
        Assert.Contains("/TASKS=", Actualizacion.ArgumentosSetup);

    [Theory]
    [InlineData("v0.9.1", "0.9.1")]
    [InlineData("0.10.0", "0.10.0")]
    [InlineData("0.9.0+3ece37e4b45eb9e9d50621cf71acf65600f183ea", "0.9.0")]
    [InlineData("v1.2", "1.2.0")]
    [InlineData("0.14.0                                            ", "0.14.0")]
    [InlineData("0.14.0\0\0\0", "0.14.0")]
    public void LeeVersiones(string texto, string esperada) => Assert.Equal(Version.Parse(esperada), Actualizacion.Leer(texto));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("latest")]
    public void RechazaLoQueNoEsVersion(string? texto) => Assert.Null(Actualizacion.Leer(texto));

    [Fact]
    public void HayNovedadSiEsMasNueva()
    {
        var n = Actualizacion.Interpretar(Release("v0.10.0"), V090);
        Assert.NotNull(n);
        Assert.Equal(new Version(0, 10, 0), n.Version);
        Assert.EndsWith("Pulso-v0.10.0-win-x64.zip", n.Zip);
        Assert.EndsWith(".zip.sha256", n.Sha);
    }

    [Fact]
    public void CadaSistemaTomaSuPaquete()
    {
        Assert.EndsWith("Pulso-v0.10.0-linux-x64.tar.gz", Actualizacion.Interpretar(Release("v0.10.0"), V090, Paquete.Linux)!.Zip);
        Assert.EndsWith("Pulso-v0.10.0-osx-arm64.tar.gz", Actualizacion.Interpretar(Release("v0.10.0"), V090, Paquete.Mac(Architecture.Arm64))!.Zip);
        Assert.EndsWith("Pulso-v0.10.0-osx-x64.tar.gz.sha256", Actualizacion.Interpretar(Release("v0.10.0"), V090, Paquete.Mac(Architecture.X64))!.Sha);
        Assert.EndsWith("Pulso-v0.10.0-win-x64.zip", Actualizacion.Interpretar(Release("v0.10.0"), V090)!.Zip);
    }

    [Theory]
    [InlineData("v0.9.0")]
    [InlineData("v0.8.2")]
    public void NadaSiNoEsMasNueva(string tag) => Assert.Null(Actualizacion.Interpretar(Release(tag), V090));

    [Fact]
    public void IgnoraLasPrevias() => Assert.Null(Actualizacion.Interpretar(Release("v0.10.0", pre: true), V090));

    [Fact]
    public void SoloDescargasDeEsteRepo() =>
        Assert.Null(Actualizacion.Interpretar(Release("v0.10.0", origen: "https://ejemplo.com/descargas"), V090));

    [Theory]
    [InlineData("9D8077D227AC48D6D7B49BD9456DD2625B99FE4E314987DB0000000000000000  Pulso-v0.9.0-win-x64.zip\n")]
    [InlineData("9d8077d227ac48d6d7b49bd9456dd2625b99fe4e314987db0000000000000000")]
    public void LeeElHash(string texto) =>
        Assert.Equal("9d8077d227ac48d6d7b49bd9456dd2625b99fe4e314987db0000000000000000", Actualizacion.HashDe(texto));

    [Theory]
    [InlineData("https://github.com/VillarJA/villarja-pulso/releases/download/v1.0.0/x.zip", true)]
    [InlineData("https://release-assets.githubusercontent.com/github-production-release-asset/1/2", true)]
    [InlineData("https://objects.githubusercontent.com/github-production-release-asset-2e65be/1", true)]
    [InlineData("http://objects.githubusercontent.com/x", false)]
    [InlineData("https://githubusercontent.com.ejemplo.com/x", false)]
    [InlineData("https://ejemplo.com/x", false)]
    public void SoloRedireccionesAGitHub(string url, bool valida) => Assert.Equal(valida, Actualizacion.DestinoValido(new Uri(url)));

    [Fact]
    public void SinHashNoHayHash() => Assert.Null(Actualizacion.HashDe("no es un hash"));

    static byte[] Zip(params string[] archivos)
    {
        using var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
            foreach (var a in archivos) using (var w = new StreamWriter(z.CreateEntry(a).Open())) w.Write("x");
        return ms.ToArray();
    }

    [Fact]
    public void DescomprimeSiElHashCoincide()
    {
        var zip = Zip("Pulso.exe", "scripts/instalar.ps1");
        var instalador = Actualizacion.Descomprimir(zip, Convert.ToHexStringLower(SHA256.HashData(zip)), new Version(0, 10, 0));
        Assert.True(File.Exists(instalador));
        Assert.StartsWith(Rutas.Datos, instalador);
    }

    [Fact]
    public void NoDescomprimeSiElHashNoCoincide()
    {
        var zip = Zip("Pulso.exe", "scripts/instalar.ps1");
        Assert.Throws<InvalidDataException>(() => Actualizacion.Descomprimir(zip, new string('0', 64), new Version(0, 10, 0)));
    }

    [Fact]
    public void ExigeElInstalador()
    {
        var zip = Zip("otra-cosa.txt");
        Assert.Throws<InvalidDataException>(() => Actualizacion.Descomprimir(zip, Convert.ToHexStringLower(SHA256.HashData(zip)), new Version(0, 10, 0)));
    }

    [Fact]
    public void RechazaZipQueSaleDeSuCarpeta()
    {
        var zip = Zip("../fuera.txt", "Pulso.exe", "scripts/instalar.ps1");
        Assert.ThrowsAny<IOException>(() => Actualizacion.Descomprimir(zip, Convert.ToHexStringLower(SHA256.HashData(zip)), new Version(0, 10, 0)));
    }

    static byte[] TarGz(params string[] archivos)
    {
        using var ms = new MemoryStream();
        using (var gz = new GZipStream(ms, CompressionLevel.Fastest, leaveOpen: true))
        using (var tar = new TarWriter(gz))
            foreach (var a in archivos)
                tar.WriteEntry(new PaxTarEntry(TarEntryType.RegularFile, a) { DataStream = new MemoryStream("x"u8.ToArray()) });
        return ms.ToArray();
    }

    [Fact]
    public void DescomprimeElTarDeLinux()
    {
        var paquete = TarGz("Pulso/Pulso.Avalonia.dll", "Pulso/scripts/instalar.sh");
        var instalador = Actualizacion.Descomprimir(paquete, Convert.ToHexStringLower(SHA256.HashData(paquete)), new Version(0, 12, 0), Paquete.Linux);
        Assert.True(File.Exists(instalador));
        Assert.EndsWith(Path.Combine("scripts", "instalar.sh"), instalador);
        Assert.True(File.Exists(Path.Combine(Actualizacion.Raiz(instalador, Paquete.Linux), Actualizacion.Local(Paquete.Linux.Ensamblado))));
    }

    [Fact]
    public void DescomprimeElTarDeMac()
    {
        var mac = Paquete.Mac(Architecture.Arm64);
        var paquete = TarGz("Pulso/Villar JA Pulso.app/Contents/MacOS/Pulso.Avalonia.dll", "Pulso/scripts/instalar-mac.sh");
        var instalador = Actualizacion.Descomprimir(paquete, Convert.ToHexStringLower(SHA256.HashData(paquete)), new Version(0, 12, 0), mac);
        Assert.True(File.Exists(Path.Combine(Actualizacion.Raiz(instalador, mac), Actualizacion.Local(mac.Ensamblado))));
    }

    [Fact]
    public void TarConHashErroneoNo()
    {
        var paquete = TarGz("Pulso/Pulso.Avalonia.dll", "Pulso/scripts/instalar.sh");
        Assert.Throws<InvalidDataException>(() => Actualizacion.Descomprimir(paquete, new string('0', 64), new Version(0, 12, 0), Paquete.Linux));
    }

    [Fact]
    public void TarQueSaleDeSuCarpetaNo()
    {
        var paquete = TarGz("../fuera.sh", "Pulso/Pulso.Avalonia.dll", "Pulso/scripts/instalar.sh");
        Assert.ThrowsAny<IOException>(() => Actualizacion.Descomprimir(paquete, Convert.ToHexStringLower(SHA256.HashData(paquete)), new Version(0, 12, 0), Paquete.Linux));
    }

    [Fact]
    public void TarSinInstaladorNo()
    {
        var paquete = TarGz("Pulso/otra-cosa.txt");
        Assert.Throws<InvalidDataException>(() => Actualizacion.Descomprimir(paquete, Convert.ToHexStringLower(SHA256.HashData(paquete)), new Version(0, 12, 0), Paquete.Linux));
    }

    public void Dispose()
    {
        Rutas.Datos = _antes;
        try { Directory.Delete(_carpeta, recursive: true); } catch (IOException) { }
    }
}
