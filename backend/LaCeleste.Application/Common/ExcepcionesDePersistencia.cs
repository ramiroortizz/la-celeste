namespace LaCeleste.Application.Common;

public sealed class ConflictoConcurrenciaException : Exception
{
    public ConflictoConcurrenciaException()
        : base("Otro proceso modificó el registro mientras se guardaba.")
    {
    }
}

public sealed class RegistroDuplicadoException : Exception
{
    public RegistroDuplicadoException()
        : base("El registro viola un índice único.")
    {
    }
}