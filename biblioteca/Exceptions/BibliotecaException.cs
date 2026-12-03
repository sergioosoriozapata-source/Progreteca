using System;

namespace biblioteca.Exceptions
{
    /// <summary>
    /// Excepción base para errores de reglas de negocio de la biblioteca.
    /// </summary>
    public class BibliotecaException : Exception
    {
        public BibliotecaException(string mensaje)
            : base(mensaje)
        {
        }

        public BibliotecaException(string mensaje, Exception interna)
            : base(mensaje, interna)
        {
        }
    }
}
