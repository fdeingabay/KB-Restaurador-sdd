using KbRestaurador.Dominio;
using KbRestaurador.Infrastructure;

namespace KbRestaurador.Features.Validacion;

/// <summary>Procesos del catálogo y vocabulario sin Unknown para el formulario de obra (AC-51).</summary>
public sealed class LeerFormularioDeObra
{
    private readonly BaseDeDatos _base;

    public LeerFormularioDeObra(BaseDeDatos baseDeDatos)
    {
        ArgumentNullException.ThrowIfNull(baseDeDatos);
        _base = baseDeDatos;
    }

    public OpcionesDeObra Ejecutar() => throw new NotImplementedException();
}
