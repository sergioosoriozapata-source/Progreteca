namespace biblioteca.Exceptions
{
    /// <summary>Se lanza cuando se intenta devolver un préstamo ya cerrado.</summary>
    public class PrestamoYaDevueltoException : BibliotecaException
    {
        public PrestamoYaDevueltoException(string id)
            : base($"El préstamo {id} ya fue devuelto.")
        {
        }
    }
}
