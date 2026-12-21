namespace Pulso.Nucleo.Proveedores;

/// <summary>
/// Los proveedores encendidos, en su orden, y el historial: cada cambio se guarda y se reenvia al
/// widget. Los proveedores por archivo nuevos se detectan solos.
/// </summary>
public sealed class Catalogo : IDisposable
{
    readonly Config _config;
    readonly Historial _historial;
    readonly List<IProveedor> _todos = [];
    FileSystemWatcher? _vigiaArchivos;

    public event Action<Lectura>? Cambio;
    /// <summary>La lista cambio (proveedor nuevo, apagado, reordenado).</summary>
    public event Action? Lista;

    public Catalogo(Config config, Historial historial)
    {
        _config = config;
        _historial = historial;
    }

    /// <summary>Todos los conocidos (encendidos o no), en el orden configurado.</summary>
    public IReadOnlyList<IProveedor> Todos
    {
        get { lock (_todos) return Ordenar(_todos).ToList(); }
    }

    public IReadOnlyList<IProveedor> Encendidos => Todos.Where(p => _config.Encendido(p.Id)).ToList();

    IEnumerable<IProveedor> Ordenar(IEnumerable<IProveedor> ps) =>
        ps.OrderBy(p => _config.Orden.IndexOf(p.Id) is var i && i < 0 ? int.MaxValue : i).ThenBy(p => p.Nombre);

    bool _arrancar = true;

    /// <param name="arrancar">false: crea los proveedores sin leer nada (capturas de diseño).</param>
    public void Iniciar(bool arrancar = true)
    {
        _arrancar = arrancar;
        // Antes de anadir nada: lo que vigilar.ps1 apago por su cuenta vuelve a estar encendido.
        if (arrancar)
            foreach (var id in RestosVigilar.EncenderLoApagadoPorVigilar(_config))
                Registro.Escribir("catalogo", $"{id}: encendido de nuevo (lo habia apagado vigilar.ps1)");
        var claude = new Claude(() => _config.Sonda);
        claude.Sondeo += (usd, ok) => _historial.RegistrarSonda(usd, ok);
        Agregar(claude);
        Agregar(new Codex(TimeSpan.FromMinutes(Math.Max(1, _config.MinutosCodex))));
        // Antigravity y Muse Code solo si estan en este equipo (no salen «sin datos» a quien no los usa).
        if (Ejecutables.Buscar("agy") is not null) Agregar(PorComando.Antigravity());
        if (Ejecutables.Buscar("muse") is not null) Agregar(PorComando.Muse());
        foreach (var a in PorArchivo.Archivos()) Agregar(new PorArchivo(a));
        if (!arrancar) return;

        Directory.CreateDirectory(Rutas.ProveedoresPorArchivo);
        _vigiaArchivos = new FileSystemWatcher(Rutas.ProveedoresPorArchivo, "*.json") { EnableRaisingEvents = true };
        _vigiaArchivos.Created += (_, e) =>
        {
            var id = Path.GetFileNameWithoutExtension(e.FullPath).ToLowerInvariant();
            lock (_todos) if (_todos.Any(p => p.Id == id)) return;
            Agregar(new PorArchivo(e.FullPath));
            Lista?.Invoke();
        };
    }

    /// <summary>
    /// Un id, un proveedor: si ya hay uno con ese id (los integrados se anaden antes), el nuevo se
    /// descarta. Un antigravity.json que dejo un script anterior duplicaba la tarjeta y la fila de
    /// Ajustes del Antigravity integrado (issue #2).
    /// </summary>
    void Agregar(IProveedor p)
    {
        lock (_todos)
        {
            if (_todos.Any(x => x.Id == p.Id)) { p.Dispose(); return; }
            _todos.Add(p);
        }
        var estadoAntes = EstadoLectura.SinDatos;
        p.Cambio += l =>
        {
            if (l.Uso is { } u && l.Estado == EstadoLectura.Ok) _historial.RegistrarUso(l.Proveedor, u);
            if (l.Estado == EstadoLectura.Error && estadoAntes != EstadoLectura.Error) _historial.RegistrarIncidencia(l.Proveedor, l.Mensaje ?? "error");
            estadoAntes = l.Estado;
            Cambio?.Invoke(l);
        };
        // Apagado = no lee (no gasta: ni procesos ni sondas).
        if (_arrancar && _config.Encendido(p.Id)) p.Iniciar();
    }

    /// <summary>Enciende o apaga un proveedor. Encenderlo lo inicia; apagarlo lo deja quieto.</summary>
    public void Encender(string id, bool si)
    {
        // En una captura no se enciende nada ni se guarda (revision de Codex, 14-dic-2026, A2).
        if (!_arrancar) return;
        var p = Todos.FirstOrDefault(x => x.Id == id);
        if (p is null) return;
        if (si) { _config.Apagados.Remove(id); p.Iniciar(); }
        else if (!_config.Apagados.Contains(id)) { _config.Apagados.Add(id); p.Dispose(); }
        _config.Guardar();
        Lista?.Invoke();
    }

    /// <summary>Lee todos ya (incluida la sonda de Claude, que cuesta). Nada en una captura.</summary>
    public Task ActualizarTodos() => !_arrancar ? Task.CompletedTask : Task.WhenAll(Encendidos.Select(p => p.Actualizar()));

    public void Dispose()
    {
        _vigiaArchivos?.Dispose();
        lock (_todos) foreach (var p in _todos) p.Dispose();
    }
}
