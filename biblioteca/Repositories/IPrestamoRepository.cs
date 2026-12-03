using System.Collections.Generic;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>
    /// Contrato de persistencia para préstamos (patrón Repository, EV10).
    /// Incluye consultas por estado y KPIs resueltos con COUNT/AVG en SQLite.
    /// </summary>
    public interface IPrestamoRepository
    {
        /// <summary>Inserta un préstamo y devuelve el Id generado por SQLite (RETURNING id).</summary>
        string Crear(Prestamo prestamo);

        /// <summary>
        /// Crea el préstamo y marca el libro como no disponible en una sola transacción.
        /// Si falla cualquiera de los dos comandos, se ejecuta Rollback y se relanza.
        /// </summary>
        string CrearPrestamo(Prestamo prestamo);

        /// <summary>
        /// Actualiza el préstamo a Devuelto con fecha_devolucion y marca el libro
        /// como disponible dentro de la misma transacción.
        /// </summary>
        bool RegistrarDevolucion(string idPrestamo, System.DateTime fechaDevolucion);

        IReadOnlyList<Prestamo> ObtenerTodos();
        Prestamo? ObtenerPorId(string id);

        /// <summary>Actualiza un registro existente. Devuelve false si el Id no existe.</summary>
        bool Actualizar(Prestamo prestamo);

        /// <summary>Elimina un registro existente. Devuelve false si el Id no existe.</summary>
        bool Eliminar(string id);

        IReadOnlyList<Prestamo> Buscar(string criterio, string? estado = null);
        IReadOnlyList<Prestamo> ObtenerActivos();
        IReadOnlyList<Prestamo> ObtenerVencidos();
        IReadOnlyList<Prestamo> ObtenerCerrados();
        IReadOnlyList<Prestamo> ObtenerPorUsuario(string idUsuario);
        IReadOnlyList<Prestamo> ObtenerPorLibro(string idLibro);
        IReadOnlyList<Prestamo> ObtenerOrdenadosPorFechaVencimiento();

        int Contar();
        int ContarActivos();
        int ContarVencidos();
        int ContarCerrados();
        int ContarActivosPorUsuario(string idUsuario);
        double PromedioDiasDevueltos();
        void Limpiar();
    }
}
