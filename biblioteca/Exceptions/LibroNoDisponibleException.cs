namespace biblioteca.Exceptions
{
    /// <summary>
    /// Se lanza cuando un libro ya no está disponible al confirmar un préstamo.
    /// La transacción del repositorio se revierte antes de propagarla.
    /// </summary>
    public class LibroNoDisponibleException : BibliotecaException
    {
        public string LibroId { get; }

        public LibroNoDisponibleException(string libroId, string titulo)
            : base($"El libro '{titulo}' (Id {libroId}) ya no está disponible.")
        {
            LibroId = libroId;
        }
    }
}
