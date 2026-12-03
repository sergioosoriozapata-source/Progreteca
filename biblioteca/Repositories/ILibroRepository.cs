using System.Collections.Generic;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>
    /// Contrato de persistencia para libros (patrón Repository, EV10).
    /// Separa explícitamente la creación de la actualización.
    /// </summary>
    public interface ILibroRepository
    {
        /// <summary>Inserta un libro y devuelve el Id generado por SQLite (RETURNING id).</summary>
        string Crear(Libro libro);

        IReadOnlyList<Libro> ObtenerTodos();
        Libro? ObtenerPorId(string id);
        Libro? ObtenerPorIsbn(string isbn);

        /// <summary>Actualiza un registro existente. Devuelve false si el Id no existe.</summary>
        bool Actualizar(Libro libro);

        /// <summary>Elimina un registro existente. Devuelve false si el Id no existe.</summary>
        bool Eliminar(string id);

        IReadOnlyList<Libro> Buscar(string criterio);
        IReadOnlyList<Libro> BuscarPorEstado(bool disponible);
        IReadOnlyList<Libro> ObtenerDisponibles();
        IReadOnlyList<Libro> ObtenerPrestados();
        IReadOnlyList<Libro> ObtenerOrdenadosPorTitulo();
        IReadOnlyList<Libro> ObtenerOrdenadosPorAnio();

        int Contar();
        int ContarDisponibles();
        int ContarPrestados();
        void Limpiar();
    }
}
