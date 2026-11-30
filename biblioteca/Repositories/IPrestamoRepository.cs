using System.Collections.Generic;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>Contrato de persistencia para préstamos (patrón Repository, EV10).</summary>
    public interface IPrestamoRepository
    {
        List<Prestamo> ObtenerTodos();
        Prestamo? ObtenerPorId(string id);
        void Guardar(Prestamo prestamo);
        void Eliminar(string id);
        int Contar();
        void Limpiar();
    }
}
