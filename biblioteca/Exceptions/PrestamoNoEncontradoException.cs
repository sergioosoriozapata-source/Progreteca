namespace biblioteca.Exceptions
{
    /// <summary>Se lanza cuando no existe el préstamo solicitado.</summary>
    public class PrestamoNoEncontradoException : BibliotecaException
    {
        public PrestamoNoEncontradoException(string id)
            : base($"No existe un préstamo con el Id {id}.")
        {
        }
    }
}
