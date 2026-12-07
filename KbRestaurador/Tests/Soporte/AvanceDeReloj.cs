using Microsoft.Extensions.Time.Testing;

namespace KbRestaurador.Tests.Soporte;

/// <summary>Avanza un <see cref="FakeTimeProvider"/> mientras una tarea que espera en él no termina.</summary>
public static class AvanceDeReloj
{
    /// <summary>
    /// Avanza el reloj de a <paramref name="paso"/> (1 s si no se indica), dejando correr el trabajo
    /// real entre pasos, hasta que <paramref name="tarea"/> termina. Falla si no termina en
    /// <paramref name="maximoDePasos"/> pasos.
    /// </summary>
    public static async Task<T> AvanzarHasta<T>(
        this FakeTimeProvider reloj, Task<T> tarea, TimeSpan? paso = null, int maximoDePasos = 2000)
    {
        var ct = TestContext.Current.CancellationToken;
        for (var i = 0; i < maximoDePasos && !tarea.IsCompleted; i++)
        {
            await Task.Delay(1, ct);
            if (!tarea.IsCompleted)
                reloj.Advance(paso ?? TimeSpan.FromSeconds(1));
        }

        Assert.True(tarea.IsCompleted, $"La tarea no terminó después de {maximoDePasos} pasos del reloj.");
        return await tarea;
    }

    /// <summary>Avanza el reloj hasta que se cumple <paramref name="condicion"/>.</summary>
    public static async Task AvanzarMientrasNo(this FakeTimeProvider reloj, Func<bool> condicion, int maximoDePasos = 2000)
    {
        var ct = TestContext.Current.CancellationToken;
        for (var i = 0; i < maximoDePasos && !condicion(); i++)
        {
            await Task.Delay(1, ct);
            if (!condicion())
                reloj.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.True(condicion(), $"La condición no se cumplió después de {maximoDePasos} pasos del reloj.");
    }
}
