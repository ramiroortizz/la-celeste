using System.Reflection;

namespace LaCeleste.Tests.Infraestructura;

internal static class ClonadorDeEntidades
{
    private static readonly MethodInfo ClonacionSuperficial =
        typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic)!;

    public static T Clonar<T>(T entidad) where T : class =>
        (T)ClonacionSuperficial.Invoke(entidad, null)!;
}
