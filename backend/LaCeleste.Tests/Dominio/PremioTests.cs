using LaCeleste.Domain.Entities;

namespace LaCeleste.Tests.Dominio;

public sealed class PremioTests
{
    [Fact]
    public void DescontarStock_sin_unidades_lanza_y_conserva_el_stock()
    {
        var premio = Premio.Crear("Medialuna", "Una medialuna", 10, 0);

        var excepcion = Assert.Throws<InvalidOperationException>(() => premio.DescontarStock());

        Assert.Equal("Stock insuficiente.", excepcion.Message);
        Assert.Equal(0, premio.Stock);
    }

    [Fact]
    public void DescontarStock_con_unidades_disponibles_reduce_el_stock()
    {
        var premio = Premio.Crear("Medialuna", "Una medialuna", 10, 2);

        premio.DescontarStock();

        Assert.Equal(1, premio.Stock);
    }
}
