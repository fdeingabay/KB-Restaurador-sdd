using System.Diagnostics;
#if MEDICION
using System.Globalization;
using System.IO;
using System.Windows.Threading;
#endif

namespace KbRestaurador.UI.Comun;

/// <summary>
/// Registro de tiempos para la medición de aceptación (research R-11, quickstart M-7): solo existe
/// en la compilación de medición (<c>-p:DefineConstants=MEDICION</c>). En la de entrega, las
/// llamadas desaparecen (<see cref="ConditionalAttribute"/>) y el cuerpo no se compila.
/// </summary>
internal static class Medicion
{
    /// <summary>
    /// Mide desde ahora (el evento de la acción) hasta que el <c>Dispatcher</c> procesa la prioridad
    /// <c>Loaded</c>, es decir, cuando el resultado ya se dibujó, y agrega una línea a
    /// <c>datos/medicion.tsv</c>: fecha UTC, operación y milisegundos.
    /// </summary>
    [Conditional("MEDICION")]
    public static void Medir(string operacion)
    {
#if MEDICION
        var inicio = Stopwatch.GetTimestamp();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Loaded, () =>
        {
            var milisegundos = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
            var linea = string.Join('\t',
                DateTimeOffset.UtcNow.ToString("O", CultureInfo.InvariantCulture),
                operacion,
                milisegundos.ToString("0.0", CultureInfo.InvariantCulture));
            try
            {
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "datos", "medicion.tsv"), linea + Environment.NewLine);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // La medición no debe cortar el uso de la aplicación.
            }
        });
#endif
    }
}
