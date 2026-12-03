using System.Collections.Generic;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>
    /// Contrato de persistencia para usuarios (patrón Repository, EV10).
    /// Separa explícitamente la creación de la actualización.
    /// </summary>
    public interface IUsuarioRepository
    {
        /// <summary>Inserta un usuario y devuelve el Id generado por SQLite (RETURNING id).</summary>
        string Crear(Usuario usuario);

        IReadOnlyList<Usuario> ObtenerTodos();
        Usuario? ObtenerPorId(string id);
        Usuario? ObtenerPorDocumento(string documento);

        /// <summary>Actualiza un registro existente. Devuelve false si el Id no existe.</summary>
        bool Actualizar(Usuario usuario);

        /// <summary>Elimina un registro existente. Devuelve false si el Id no existe.</summary>
        bool Eliminar(string id);

        IReadOnlyList<Usuario> Buscar(string criterio);
        IReadOnlyList<Usuario> BuscarPorEstado(bool activo);
        IReadOnlyList<Usuario> ObtenerOrdenadosPorNombre();

        int Contar();
        int ContarActivos();
        int ContarInactivos();
        void Limpiar();
    }
}
