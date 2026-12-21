using Pulso.Nucleo;
using Pulso.Nucleo.Proveedores;

namespace Pulso.Pruebas;

/// <summary>Un id, un proveedor (issue #2: dos Antigravity en el widget y en Ajustes).</summary>
[Collection("rutas")]
public sealed class CatalogoPruebas : IDisposable
{
    readonly string _antesConfig = Rutas.Config, _antesDatos = Rutas.Datos;
    readonly string _carpeta = Path.Combine(Path.GetTempPath(), "pulso-cat-" + Guid.NewGuid().ToString("N"));

    public CatalogoPruebas()
    {
        Rutas.Config = Path.Combine(_carpeta, "config");
        Rutas.Datos = Path.Combine(_carpeta, "datos");
    }

    [Fact]
    public void UnArchivoConElIdDeUnIntegradoNoLoDuplica()
    {
        // Un script anterior (vigilar.ps1 del PR #1) dejaba antigravity.json; con el proveedor
        // integrado salian dos. Aqui con claude y codex, que no dependen de tener agy instalado.
        Directory.CreateDirectory(Rutas.ProveedoresPorArchivo);
        const string json = """{ "nombre": "X", "corta": { "usado": 10, "ventana": "día" } }""";
        File.WriteAllText(Path.Combine(Rutas.ProveedoresPorArchivo, "codex.json"), json);
        File.WriteAllText(Path.Combine(Rutas.ProveedoresPorArchivo, "Claude.json"), json);
        File.WriteAllText(Path.Combine(Rutas.ProveedoresPorArchivo, "gemini.json"), json);

        using var catalogo = new Catalogo(new Config(), new Historial(Path.Combine(_carpeta, "historial")));
        catalogo.Iniciar(arrancar: false);

        var todos = catalogo.Todos;
        Assert.Equal(todos.Count, todos.Select(p => p.Id).Distinct().Count());
        Assert.IsType<Codex>(Assert.Single(todos, p => p.Id == "codex"));
        Assert.IsType<Claude>(Assert.Single(todos, p => p.Id == "claude"));
        Assert.IsType<PorArchivo>(Assert.Single(todos, p => p.Id == "gemini"));
    }

    public void Dispose()
    {
        Rutas.Config = _antesConfig;
        Rutas.Datos = _antesDatos;
        try { Directory.Delete(_carpeta, true); } catch (IOException) { }
    }
}
