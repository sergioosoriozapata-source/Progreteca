using System.Collections.Generic;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>Contrato de persistencia para usuarios (patrón Repository, EV10).</summary>
    public interface IUsuarioRepository
    {
        List<Usuario> ObtenerTodos();
        Usuario? ObtenerPorId(string id);
        void Guardar(Usuario usuario);
        void Eliminar(string id);
        int Contar();
        void Limpiar();
    }
}
