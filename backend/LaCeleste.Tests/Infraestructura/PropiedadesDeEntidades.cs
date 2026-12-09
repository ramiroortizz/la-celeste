using System.Reflection;

namespace LaCeleste.Tests.Infraestructura;

internal static class PropiedadesDeEntidades
{
    // El dominio no expone una operación para desactivar un cupón;
    // se fuerza el estado para simular una fila ya desactivada en la base.
    public static T Establecer<T>(T entidad, string propiedad, object valor)
    {
        typeof(T).GetProperty(propiedad, BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(entidad, valor);
        return entidad;
    }
}
