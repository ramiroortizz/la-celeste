using LaCeleste.Domain.Entities;
using LaCeleste.Tests.Infraestructura;

namespace LaCeleste.Tests.Dominio;

public sealed class CuponTests
{
    private static readonly DateTime Inicio = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Fin = new(2026, 12, 31, 23, 59, 59, DateTimeKind.Utc);

    [Fact]
    public void EstaVigente_es_false_antes_del_inicio()
    {
        var cupon = Cupon.Crear("Descuento", "10% off", "DESC10", Inicio, Fin);

        Assert.False(cupon.EstaVigente(Inicio.AddSeconds(-1)));
    }

    [Fact]
    public void EstaVigente_es_true_dentro_del_rango()
    {
        var cupon = Cupon.Crear("Descuento", "10% off", "DESC10", Inicio, Fin);

        Assert.True(cupon.EstaVigente(Inicio));
        Assert.True(cupon.EstaVigente(Fin));
    }

    [Fact]
    public void EstaVigente_es_false_despues_del_vencimiento()
    {
        var cupon = Cupon.Crear("Descuento", "10% off", "DESC10", Inicio, Fin);

        Assert.False(cupon.EstaVigente(Fin.AddSeconds(1)));
    }

    [Fact]
    public void EstaVigente_es_false_si_el_cupon_esta_inactivo()
    {
        var cupon = Cupon.Crear("Descuento", "10% off", "DESC10", Inicio, Fin);
        PropiedadesDeEntidades.Establecer(cupon, nameof(Cupon.Activo), false);

        Assert.False(cupon.EstaVigente(Inicio.AddDays(1)));
    }
}
