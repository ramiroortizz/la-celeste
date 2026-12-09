using LaCeleste.Application.Abstractions.Persistence;

namespace LaCeleste.Tests.Infraestructura;

internal sealed class UnitOfWorkFalso : IUnitOfWork
{
    private readonly PersistenciaEnMemoria _persistencia;

    public UnitOfWorkFalso(PersistenciaEnMemoria persistencia) => _persistencia = persistencia;

    public Queue<Action> EfectosAlGuardar { get; } = new();

    public int IntentosDeGuardado { get; private set; }

    public int Guardados { get; private set; }

    public Task<int> GuardarCambiosAsync(CancellationToken cancellationToken = default)
    {
        IntentosDeGuardado++;

        if (EfectosAlGuardar.Count > 0)
        {
            var efecto = EfectosAlGuardar.Dequeue();
            efecto();
        }

        var confirmados = _persistencia.Confirmar();
        Guardados++;
        return Task.FromResult(confirmados);
    }

    public void DescartarCambios() => _persistencia.Descartar();
}
