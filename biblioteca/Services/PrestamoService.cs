using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using biblioteca.Exceptions;
using biblioteca.Models;
using biblioteca.Repositories;

namespace biblioteca.Services
{
    /// <summary>
    /// Reglas de negocio de préstamos. Las consultas, los filtros por estado
    /// y los KPIs se obtienen del repositorio SQLite; no hay List&lt;Prestamo&gt;.
    /// </summary>
    public class PrestamoService
    {
        public const int MaxPrestamosActivosPorUsuario = 3;
        public const int DiasPlazo = Prestamo.PlazoDias;

        private readonly IPrestamoRepository _repositorio;
        private readonly LibroService _libroService;
        private readonly UsuarioService _usuarioService;

        public PrestamoService(
            LibroService libroService,
            UsuarioService usuarioService,
            IPrestamoRepository repositorio)
        {
            _libroService = libroService ?? throw new ArgumentNullException(nameof(libroService));
            _usuarioService = usuarioService ?? throw new ArgumentNullException(nameof(usuarioService));
            _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        }

        // KPIs resueltos con COUNT(*) y ExecuteScalar en SQLite.
        public int Total => _repositorio.Contar();
        public int TotalActivos => _repositorio.ContarActivos();
        public int TotalCerrados => _repositorio.ContarCerrados();
        public int TotalVencidos => _repositorio.ContarVencidos();

        /// <summary>
        /// Crea un préstamo aplicando las validaciones de negocio. El repositorio
        /// inserta el préstamo y marca el libro como no disponible en una transacción.
        /// </summary>
        public (bool exito, string mensaje, Prestamo? prestamo) Crear(
            string idLibro,
            string idUsuarioODocumento)
        {
            Libro? libro = _libroService.ObtenerPorIdOIsbn(idLibro);
            if (libro is null)
            {
                return (false, "El libro no existe. Verifique el ID/ISBN.", null);
            }

            Usuario? usuario = _usuarioService.ObtenerPorIdODocumento(idUsuarioODocumento);
            if (usuario is null)
            {
                return (false, "El usuario no existe. Verifique el ID o el documento.", null);
            }

            if (!usuario.Activo)
            {
                return (false, $"El usuario {usuario.Nombre} {usuario.Apellido} está inactivo y no puede recibir préstamos.", null);
            }

            if (!libro.Disponible)
            {
                return (false, $"El libro '{libro.Titulo}' no está disponible en este momento.", null);
            }

            int activos = _repositorio.ContarActivosPorUsuario(usuario.Id);
            if (activos >= MaxPrestamosActivosPorUsuario)
            {
                return (false, $"El usuario alcanzó el máximo de {MaxPrestamosActivosPorUsuario} préstamos activos.", null);
            }

            DateTime ahora = DateTime.Now;
            Prestamo prestamo = new Prestamo
            {
                LibroPrestado = libro,
                UsuarioPrestatario = usuario,
                FechaPrestamo = ahora,
                FechaLimite = ahora.AddDays(DiasPlazo),
                FechaDevolucion = null,
                Estado = EstadoPrestamo.Activo
            };

            try
            {
                prestamo.Id = _repositorio.CrearPrestamo(prestamo);
            }
            catch (LibroNoDisponibleException ex)
            {
                return (false, ex.Message, null);
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return (false, ErrorSqlite.Describir(ex), null);
            }

            Prestamo? guardado = _repositorio.ObtenerPorId(prestamo.Id) ?? prestamo;
            return (true,
                $"Préstamo {guardado.Id} creado correctamente. Devolver antes del {guardado.FechaVencimiento:dd/MM/yyyy}.",
                guardado);
        }

        /// <summary>
        /// Inserta un préstamo ya construido para la carga inicial de demostración.
        /// Usa la misma transacción de creación y, si el estado es Devuelto,
        /// aplica también la transacción de devolución con la fecha histórica.
        /// </summary>
        public Prestamo Agregar(Prestamo prestamo)
        {
            if (prestamo.FechaLimite == default)
            {
                prestamo.FechaLimite = prestamo.FechaPrestamo.AddDays(DiasPlazo);
            }

            if (prestamo.Estado == EstadoPrestamo.Devuelto)
            {
                // Se inserta abierto y se cierra con la transacción de devolución
                // para que el libro quede disponible y la fecha sea la histórica.
                DateTime fechaDevolucion = prestamo.FechaDevolucion ?? DateTime.Now;
                prestamo.Estado = EstadoPrestamo.Activo;
                prestamo.FechaDevolucion = null;

                prestamo.Id = _repositorio.CrearPrestamo(prestamo);
                _repositorio.RegistrarDevolucion(prestamo.Id, fechaDevolucion);

                prestamo.Estado = EstadoPrestamo.Devuelto;
                prestamo.FechaDevolucion = fechaDevolucion;
            }
            else
            {
                prestamo.Id = _repositorio.CrearPrestamo(prestamo);
            }

            return _repositorio.ObtenerPorId(prestamo.Id) ?? prestamo;
        }

        public Prestamo? ObtenerPorId(string id)
        {
            return string.IsNullOrWhiteSpace(id)
                ? null
                : _repositorio.ObtenerPorId(id.Trim());
        }

        public IReadOnlyList<Prestamo> ObtenerTodos()
        {
            return _repositorio.ObtenerTodos();
        }

        public IReadOnlyList<Prestamo> ObtenerActivos()
        {
            return _repositorio.ObtenerActivos();
        }

        public IReadOnlyList<Prestamo> ObtenerCerrados()
        {
            return _repositorio.ObtenerCerrados();
        }

        public IReadOnlyList<Prestamo> ObtenerVencidos()
        {
            return _repositorio.ObtenerVencidos();
        }

        public IReadOnlyList<Prestamo> Buscar(string criterio, string? estado = null)
        {
            return _repositorio.Buscar(criterio, estado);
        }

        /// <summary>Clasifica un préstamo según sus fechas y devolución (Activo/Vencido/Devuelto).</summary>
        public EstadoPrestamo Clasificar(Prestamo prestamo)
        {
            return prestamo.EstadoEfectivo();
        }

        /// <summary>
        /// Ordena por la fecha límite persistida (fecha de préstamo + 14 días)
        /// usando ORDER BY en SQLite (4.3).
        /// </summary>
        public IReadOnlyList<Prestamo> ObtenerOrdenadosPorFechaVencimiento()
        {
            return _repositorio.ObtenerOrdenadosPorFechaVencimiento();
        }

        /// <summary>
        /// Promedio de días de los préstamos devueltos, calculado con AVG en SQLite.
        /// </summary>
        public double PromedioDiasPrestamo()
        {
            return _repositorio.PromedioDiasDevueltos();
        }

        /// <summary>
        /// Cálculo puro y verificable del promedio de días.
        /// Población: solo préstamos con estado efectivo Devuelto.
        /// </summary>
        public static double CalcularPromedioDias(IEnumerable<Prestamo> prestamos)
        {
            int cantidad = 0;
            double totalDias = 0d;

            foreach (Prestamo prestamo in prestamos)
            {
                if (prestamo.EstadoEfectivo() == EstadoPrestamo.Devuelto)
                {
                    totalDias += prestamo.DiasTranscurridos();
                    cantidad++;
                }
            }

            return cantidad == 0 ? 0d : totalDias / cantidad;
        }

        public IReadOnlyList<Prestamo> ObtenerPorUsuario(string idUsuarioODocumento)
        {
            Usuario? usuario = _usuarioService.ObtenerPorIdODocumento(idUsuarioODocumento);
            return usuario is null
                ? Array.Empty<Prestamo>()
                : _repositorio.ObtenerPorUsuario(usuario.Id);
        }

        public IReadOnlyList<Prestamo> ObtenerPorLibro(string idLibro)
        {
            Libro? libro = _libroService.ObtenerPorIdOIsbn(idLibro);
            return libro is null
                ? Array.Empty<Prestamo>()
                : _repositorio.ObtenerPorLibro(libro.Id);
        }

        /// <summary>Marca el préstamo como devuelto y libera el libro.</summary>
        public (bool exito, string mensaje) RegistrarDevolucion(string id)
        {
            Prestamo? prestamo = ObtenerPorId(id);
            if (prestamo is null)
            {
                return (false, "No existe un préstamo con ese ID.");
            }

            if (prestamo.EstadoEfectivo() == EstadoPrestamo.Devuelto)
            {
                return (false, "Ese préstamo ya fue devuelto.");
            }

            try
            {
                _repositorio.RegistrarDevolucion(prestamo.Id, DateTime.Now);
            }
            catch (PrestamoNoEncontradoException ex)
            {
                return (false, ex.Message);
            }
            catch (PrestamoYaDevueltoException ex)
            {
                return (false, ex.Message);
            }
            catch (BibliotecaException ex)
            {
                return (false, ex.Message);
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return (false, ErrorSqlite.Describir(ex));
            }

            Prestamo? actualizado = _repositorio.ObtenerPorId(prestamo.Id) ?? prestamo;
            return (true, $"Devolución registrada para el préstamo {actualizado.Id}. El libro '{actualizado.LibroPrestado.Titulo}' quedó disponible.");
        }

        /// <summary>Solo permite eliminar préstamos cerrados (devueltos).</summary>
        public (bool exito, string mensaje) Eliminar(string id)
        {
            Prestamo? prestamo = ObtenerPorId(id);
            if (prestamo is null)
            {
                return (false, "No existe un préstamo con ese ID.");
            }

            if (prestamo.EstadoEfectivo() != EstadoPrestamo.Devuelto)
            {
                return (false, "No se puede eliminar un préstamo activo o vencido. Primero registre la devolución.");
            }

            try
            {
                return _repositorio.Eliminar(prestamo.Id)
                    ? (true, $"Préstamo {prestamo.Id} eliminado correctamente.")
                    : (false, "No se pudo eliminar el préstamo porque ya no existe.");
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return (false, ErrorSqlite.Describir(ex));
            }
        }

        /// <summary>Indica si un préstamo está vencido sin modificar su estado almacenado.</summary>
        public bool EsVencido(Prestamo prestamo)
        {
            return prestamo.EstadoEfectivo() == EstadoPrestamo.Vencido;
        }

        public void Limpiar()
        {
            _repositorio.Limpiar();
        }
    }
}
