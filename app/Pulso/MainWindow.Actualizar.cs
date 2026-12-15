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
public partial class MainWindow
{
    readonly DispatcherTimer _buscarVersion = new() { Interval = TimeSpan.FromMinutes(1) };
    readonly MenuItem _actualizar = new() { Visibility = System.Windows.Visibility.Collapsed };
    readonly Separator _trasActualizar = new() { Visibility = System.Windows.Visibility.Collapsed };
    Novedad? _novedad;
    bool _globoDeActualizacion, _actualizando;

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
        _novedad = n;
        _actualizar.Header = $"Actualizar a la {n.Version}";
        _actualizar.Visibility = _trasActualizar.Visibility = System.Windows.Visibility.Visible;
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
