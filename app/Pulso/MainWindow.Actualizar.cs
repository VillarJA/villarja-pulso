using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows.Threading;
using Pulso.Nucleo;
using Forms = System.Windows.Forms;

namespace Pulso;

/// <summary>
/// Aviso de actualizacion (docs/diseno/actualizar.md): una vez al dia pregunta a GitHub por la ultima
/// Release. Si hay una mas nueva avisa una sola vez y pone «Actualizar a la X» arriba del menu; al
/// aceptar (menu o clic en el aviso) descarga el zip, comprueba su SHA-256 y lanza su instalador,
/// que cierra Pulso, copia la version nueva y la vuelve a abrir. La configuracion no se toca.
/// </summary>
public partial class MainWindow : Ventanas.IVersiones
{
    readonly DispatcherTimer _buscarVersion = new() { Interval = TimeSpan.FromMinutes(1) };
    readonly MenuItem _actualizar = new() { Visibility = System.Windows.Visibility.Collapsed };
    readonly Separator _trasActualizar = new() { Visibility = System.Windows.Visibility.Collapsed };
    Novedad? _novedad;
    bool _globoDeActualizacion, _actualizando;

    // «Acerca de» (Ventanas/AcercaDe.cs).
    Version Ventanas.IVersiones.Actual => VersionActual;
    string Ventanas.IVersiones.Compilacion =>
        typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion is { } iv && iv.IndexOf('+') is var i and >= 0
            ? iv[(i + 1)..Math.Min(iv.Length, i + 8)] : "";
    Novedad? Ventanas.IVersiones.Pendiente => _novedad;
    bool Ventanas.IVersiones.Instalando => _actualizando;
    Task Ventanas.IVersiones.Actualizar() => ActualizarApp();

    async Task<(Novedad? Novedad, bool Ok)> Ventanas.IVersiones.Comprobar()
    {
        var r = await Actualizacion.Comprobar(VersionActual);
        if (r.Ok) { _config.UltimaBusqueda = DateTimeOffset.Now; _config.Guardar(); }
        if (r.Novedad is { } n) Ofrecer(n);
        return r;
    }

    Ventanas.AcercaDe? _acerca;

    internal void AbrirAcerca()
    {
        if (_acerca is { IsLoaded: true }) { _acerca.Activate(); return; }
        _acerca = new Ventanas.AcercaDe(this, _config.Personaje);
        _acerca.Show();
    }

    /// <summary>Pone «Actualizar a la X» arriba del menu.</summary>
    void Ofrecer(Novedad n)
    {
        _novedad = n;
        if (_actualizando) return;
        _actualizar.Header = $"Actualizar a la {n.Version}";
        _actualizar.Visibility = _trasActualizar.Visibility = System.Windows.Visibility.Visible;
    }

    static Version VersionActual =>
        Actualizacion.Leer(typeof(MainWindow).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion)
        ?? new Version(0, 0, 0);

    void IniciarActualizaciones()
    {
        _actualizar.Click += async (_, _) => await ActualizarApp();
        _bandeja.BalloonTipClicked += async (_, _) => { if (_globoDeActualizacion) await ActualizarApp(); };
        _bandeja.BalloonTipClosed += (_, _) => _globoDeActualizacion = false;
        // La primera, al minuto de arrancar (no compite con el arranque); despues, cada 24 h.
        _buscarVersion.Tick += async (_, _) => { _buscarVersion.Interval = TimeSpan.FromHours(24); await BuscarVersion(); };
        // --actualizar: busca ya y, si hay una version nueva, la instala (tambien desde una terminal).
        if (Arg("--actualizar")) _buscarVersion.Interval = TimeSpan.FromSeconds(2);
        if (!Captura.Activa && (!Rutas.Aislada || Arg("--buscar-actualizacion") || Arg("--actualizar"))) _buscarVersion.Start();
    }

    async Task BuscarVersion()
    {
        var ya = Arg("--actualizar");
        if (!_config.BuscarActualizaciones && !Arg("--buscar-actualizacion") && !ya) return;
        if (!ya && _config.UltimaBusqueda is { } u && DateTimeOffset.Now - u < TimeSpan.FromHours(23)) return;
        var n = await Actualizacion.Buscar(VersionActual);
        _config.UltimaBusqueda = DateTimeOffset.Now;
        _config.Guardar();
        if (n is null) return;
        if (ya) { _novedad = n; await ActualizarApp(); return; }
        Ofrecer(n);
        // Ya avisada, o en el horario sin avisos (avisara en la siguiente busqueda).
        if (_config.VersionAvisada == n.Version.ToString() || _config.EnSilencio(DateTime.Now)) return;
        _config.VersionAvisada = n.Version.ToString();
        _config.Guardar();
        _globoDeActualizacion = true;
        _bandeja.ShowBalloonTip(10000, $"Pulso {n.Version} disponible", "Haz clic aquí para actualizar (o clic derecho en Pulso → Actualizar).", Forms.ToolTipIcon.None);
        Asomar(activar: false);
    }

    async Task ActualizarApp()
    {
        if (_novedad is not { } n || _actualizando) return;
        _actualizando = true;
        _actualizar.Header = $"Descargando la {n.Version}…";
        _actualizar.IsEnabled = false;
        try
        {
            var instalador = await Actualizacion.Preparar(n);
            if (n.EsSetup)
            {
                // El Setup.exe debe ser de la version que se anuncio (si no, se podria instalar una vieja).
                var version = Actualizacion.Leer(FileVersionInfo.GetVersionInfo(instalador).ProductVersion);
                if (version != n.Version) throw new InvalidDataException($"El instalador es de la versión {version}, no de la {n.Version}");
                Registro.Escribir("actualizar", $"{VersionActual} -> {n.Version}: instalador {instalador}");
                // Sin ventanas ni preguntas; cierra este Pulso (Restart Manager) y lo vuelve a abrir al
                // terminar. Sin tareas: el arranque con Windows y la linea de estado quedan como estaban.
                var si = new ProcessStartInfo(instalador) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(instalador)! };
                foreach (var a in Actualizacion.ArgumentosSetup) si.ArgumentList.Add(a);
                Process.Start(si);
                Cerrar();
                return;
            }
            // El zip debe traer la version que se anuncio (si no, se podria instalar una vieja).
            var carpeta = Path.GetDirectoryName(Path.GetDirectoryName(instalador))!;
            var trae = Actualizacion.Leer(FileVersionInfo.GetVersionInfo(Path.Combine(carpeta, "Pulso.exe")).ProductVersion);
            if (trae != n.Version) throw new InvalidDataException($"El zip trae la version {trae}, no la {n.Version}");
            Registro.Escribir("actualizar", $"{VersionActual} -> {n.Version}: instalando desde {instalador}");
            // El instalador del zip cierra este Pulso, copia la version nueva y la abre por el Explorador.
            // Ruta absoluta (no se busca «powershell.exe» en la carpeta actual) y la carpeta privada
            // de la actualizacion como carpeta de trabajo. Sin tocar la linea de estado de Claude Code.
            var ps = Path.Combine(Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
            var psi = new ProcessStartInfo(ps) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = carpeta };
            foreach (var a in new[] { "-NoProfile", "-ExecutionPolicy", "Bypass", "-WindowStyle", "Hidden", "-File", instalador, "-SinLineaDeEstado" })
                psi.ArgumentList.Add(a);
            Process.Start(psi);
        }
        catch (Exception e)
        {
            Registro.Escribir("actualizar", e);
            _bandeja.ShowBalloonTip(8000, "No se pudo actualizar Pulso", e.Message, Forms.ToolTipIcon.None);
            _actualizar.Header = $"Actualizar a la {n.Version}";
            _actualizar.IsEnabled = true;
            _actualizando = false;
        }
    }
}
