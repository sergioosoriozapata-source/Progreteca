using System.Collections.Generic;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>Contrato de persistencia para libros (patrón Repository, EV10).</summary>
    public interface ILibroRepository
    {
        List<Libro> ObtenerTodos();
        Libro? ObtenerPorId(string id);
        void Guardar(Libro libro);
        void Eliminar(string id);
        int Contar();
        void Limpiar();
    }
}
