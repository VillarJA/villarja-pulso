using System.Diagnostics;
using System.Reflection;
using Avalonia.Controls;
using Avalonia.Threading;
using Pulso.Nucleo;

namespace Pulso.Av;

/// <summary>
/// Aviso de actualizacion en Linux y macOS (docs/diseno/actualizar.md), como el de la WPF: una vez al
/// dia pregunta a GitHub por la ultima Release; si hay una mas nueva avisa una vez y pone
/// «Actualizar a la X» arriba del menu. Al aceptar descarga el paquete de este sistema
/// (linux-x64.tar.gz u osx-*.tar.gz), comprueba su SHA-256 y su version y lanza su instalador
/// (instalar.sh / instalar-mac.sh), que cierra Pulso, lo instala de forma recuperable y lo reabre.
/// En Windows no: alli se distribuye la WPF.
/// </summary>
public sealed partial class MainWindow : IVersiones
{
    readonly DispatcherTimer _buscarVersion = new() { Interval = TimeSpan.FromMinutes(1) };
    readonly MenuItem _actualizar = new() { IsVisible = false };
    readonly Separator _trasActualizar = new() { IsVisible = false };
    Novedad? _novedad;
    bool _actualizando;

    // «Acerca de» (AcercaDe.cs).
    Version IVersiones.Actual => VersionActual;
    string IVersiones.Compilacion =>
        typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion is { } iv && iv.IndexOf('+') is var i and >= 0
            ? iv[(i + 1)..Math.Min(iv.Length, i + 8)] : "";
    Novedad? IVersiones.Pendiente => _novedad;
    bool IVersiones.Instalando => _actualizando;
    bool IVersiones.PuedeActualizar => Paquete.Avalonia is not null;
    Task IVersiones.Actualizar() => ActualizarApp();

    async Task<(Novedad? Novedad, bool Ok)> IVersiones.Comprobar()
    {
        if (Paquete.Avalonia is not { } paquete) return (null, true);
        var r = await Actualizacion.Comprobar(VersionActual, paquete);
        if (r.Ok) { _config.UltimaBusqueda = DateTimeOffset.Now; _config.Guardar(); }
        if (r.Novedad is { } n) Ofrecer(n);
        return r;
    }

    AcercaDe? _acerca;

    internal void AbrirAcerca()
    {
        if (_acerca is { IsVisible: true }) { _acerca.Activate(); return; }
        _acerca = new AcercaDe(this, _sistema, _config.Personaje);
        _acerca.Show();
    }

    void Ofrecer(Novedad n)
    {
        _novedad = n;
        if (_actualizando) return;
        _actualizar.Header = $"Actualizar a la {n.Version}";
        _actualizar.IsVisible = _trasActualizar.IsVisible = true;
    }

    static Version VersionActual =>
        Actualizacion.Leer(typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion)
        ?? new Version(0, 0, 0);

    void IniciarActualizaciones()
    {
        if (Paquete.Avalonia is null || Captura.Activa) return;
        _actualizar.Click += async (_, _) => await ActualizarApp();
        // La primera, al minuto de arrancar; despues, cada 24 h. --actualizar: busca ya e instala.
        if (Arg("--actualizar")) _buscarVersion.Interval = TimeSpan.FromSeconds(2);
        _buscarVersion.Tick += async (_, _) => { _buscarVersion.Interval = TimeSpan.FromHours(24); await BuscarVersion(); };
        if (!Rutas.Aislada || Arg("--buscar-actualizacion") || Arg("--actualizar")) _buscarVersion.Start();
    }

    async Task BuscarVersion()
    {
        var ya = Arg("--actualizar");
        if (!_config.BuscarActualizaciones && !Arg("--buscar-actualizacion") && !ya) return;
        if (!ya && _config.UltimaBusqueda is { } u && DateTimeOffset.Now - u < TimeSpan.FromHours(23)) return;
        var n = await Actualizacion.Buscar(VersionActual, Paquete.Avalonia);
        _config.UltimaBusqueda = DateTimeOffset.Now;
        _config.Guardar();
        if (n is null) return;
        Ofrecer(n);
        if (ya) { await ActualizarApp(); return; }
        // Ya avisada, o en el horario sin avisos (avisara en la siguiente busqueda).
        if (_config.VersionAvisada == n.Version.ToString() || _config.EnSilencio(DateTime.Now)) return;
        _config.VersionAvisada = n.Version.ToString();
        _config.Guardar();
        _sistema.Avisar($"Pulso {n.Version} disponible", "Clic derecho en Pulso → «Actualizar a la " + n.Version + "».");
        Asomar(activar: false);
    }

    async Task ActualizarApp()
    {
        if (_novedad is not { } n || _actualizando || Paquete.Avalonia is not { } paquete) return;
        _actualizando = true;
        _actualizar.Header = $"Descargando la {n.Version}…";
        _actualizar.IsEnabled = false;
        try
        {
            var instalador = await Actualizacion.Preparar(n, paquete);
            var raiz = Actualizacion.Raiz(instalador, paquete);
            // El paquete debe traer la version que se anuncio (si no, se podria instalar una vieja).
            var trae = Actualizacion.Leer(FileVersionInfo.GetVersionInfo(Path.Combine(raiz, Actualizacion.Local(paquete.Ensamblado))).ProductVersion);
            if (trae != n.Version) throw new InvalidDataException($"El paquete trae la version {trae}, no la {n.Version}");
            Registro.Escribir("actualizar", $"{VersionActual} -> {n.Version}: instalando desde {instalador}");
            // bash por su ruta absoluta y el script como argumento suelto (nada se interpreta); la
            // carpeta privada de la actualizacion como carpeta de trabajo. Sin tocar la linea de estado.
            var psi = new ProcessStartInfo("/bin/bash") { UseShellExecute = false, WorkingDirectory = raiz };
            psi.ArgumentList.Add(instalador);
            psi.ArgumentList.Add("--sin-linea-de-estado");
            // Este proceso: el instalador lo cierra aunque no este en la carpeta de instalacion. Solo
            // si el instalador lo entiende (los de 0.11.x y anteriores no tienen --pid).
            if (File.ReadAllText(instalador).Contains("--pid)", StringComparison.Ordinal))
            {
                psi.ArgumentList.Add("--pid");
                psi.ArgumentList.Add(Environment.ProcessId.ToString());
            }
            Process.Start(psi);
            // Se cierra solo: el instalador pone la nueva y la abre (con instaladores viejos, sin
            // --pid, este proceso no se cerraria si no esta en la carpeta de instalacion).
            Dispatcher.UIThread.Post(Cerrar);
        }
        catch (Exception e)
        {
            Registro.Escribir("actualizar", e);
            _sistema.Avisar("No se pudo actualizar Pulso", e.Message);
            _actualizar.Header = $"Actualizar a la {n.Version}";
            _actualizar.IsEnabled = true;
            _actualizando = false;
        }
    }
}
