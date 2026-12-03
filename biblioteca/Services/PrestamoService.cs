using System;
using System.Collections.Generic;
using System.Linq;
using biblioteca.Models;
using biblioteca.Repositories;

namespace biblioteca.Services
{
    /// <summary>
    /// Capa de servicios para la gestión de préstamos usando List&lt;Prestamo&gt;.
    /// Se apoya en LibroService y UsuarioService para validar las reglas de negocio:
    /// usuario existente y activo, libro existente y disponible, y límite de préstamos activos.
    /// Si recibe un repositorio, sincroniza cada cambio con SQLite (EV10).
    /// </summary>
    public class PrestamoService
    {
        public const int MaxPrestamosActivosPorUsuario = 3;
        public const int DiasPlazo = Prestamo.PlazoDias;

        private readonly List<Prestamo> _prestamos = new List<Prestamo>();
        private readonly LibroService _libroService;
        private readonly UsuarioService _usuarioService;
        private readonly IPrestamoRepository? _repositorio;
        private int _consecutivo = 1;

        public PrestamoService(LibroService libroService, UsuarioService usuarioService)
            : this(libroService, usuarioService, null)
        {
        }

        public PrestamoService(LibroService libroService, UsuarioService usuarioService, IPrestamoRepository? repositorio)
        {
            _libroService = libroService ?? throw new ArgumentNullException(nameof(libroService));
            _usuarioService = usuarioService ?? throw new ArgumentNullException(nameof(usuarioService));
            _repositorio = repositorio;
        }

        public IReadOnlyList<Prestamo> Prestamos => _prestamos;
        public int Total => _prestamos.Count;
        public int TotalActivos => _prestamos.Count(p => p.EstadoEfectivo() == EstadoPrestamo.Activo);
        public int TotalCerrados => _prestamos.Count(p => p.EstadoEfectivo() == EstadoPrestamo.Devuelto);
        public int TotalVencidos => _prestamos.Count(p => p.EstadoEfectivo() == EstadoPrestamo.Vencido);

        public string GenerarId()
        {
            return $"P{_consecutivo++:D3}";
        }

        /// <summary>
        /// Crea un préstamo aplicando todas las validaciones de negocio.
        /// </summary>
        public (bool exito, string mensaje, Prestamo? prestamo) Crear(string idLibro, string idUsuarioODocumento)
        {
            Libro? libro = _libroService.ObtenerPorId(idLibro);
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

            int activos = _prestamos.Count(p =>
                p.UsuarioPrestatario.Id == usuario.Id && p.EstadoEfectivo() == EstadoPrestamo.Activo);

            if (activos >= MaxPrestamosActivosPorUsuario)
            {
                return (false, $"El usuario alcanzó el máximo de {MaxPrestamosActivosPorUsuario} préstamos activos.", null);
            }

            Prestamo prestamo = new Prestamo
            {
                Id = GenerarId(),
                LibroPrestado = libro,
                UsuarioPrestatario = usuario,
                FechaPrestamo = DateTime.Now,
                FechaDevolucion = null,
                Estado = EstadoPrestamo.Activo
            };

            _prestamos.Add(prestamo);

            if (_repositorio is not null)
            {
                prestamo.Id = _repositorio.Crear(prestamo);
            }

            _libroService.MarcarPrestado(libro.Id);

            return (true, $"Préstamo {prestamo.Id} creado correctamente. Devolver antes del {prestamo.FechaVencimiento:dd/MM/yyyy}.", prestamo);
        }

        /// <summary>Agrega un préstamo ya construido (usado para la carga inicial de datos).</summary>
        public Prestamo Agregar(Prestamo prestamo)
        {
            _prestamos.Add(prestamo);

            if (_repositorio is not null)
            {
                prestamo.Id = _repositorio.Crear(prestamo);
            }
            else if (string.IsNullOrWhiteSpace(prestamo.Id))
            {
                prestamo.Id = GenerarId();
            }

            return prestamo;
        }

        public Prestamo? ObtenerPorId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            return _prestamos.FirstOrDefault(p =>
                string.Equals(p.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public List<Prestamo> ObtenerTodos()
        {
            return _prestamos.ToList();
        }

        public List<Prestamo> ObtenerActivos()
        {
            return _prestamos.Where(p => p.EstadoEfectivo() == EstadoPrestamo.Activo).ToList();
        }

        public List<Prestamo> ObtenerCerrados()
        {
            return _prestamos.Where(p => p.EstadoEfectivo() == EstadoPrestamo.Devuelto).ToList();
        }

        public List<Prestamo> ObtenerVencidos()
        {
            return _prestamos.Where(p => p.EstadoEfectivo() == EstadoPrestamo.Vencido).ToList();
        }

        /// <summary>Clasifica un préstamo según sus fechas y devolución (Activo/Vencido/Devuelto).</summary>
        public EstadoPrestamo Clasificar(Prestamo prestamo)
        {
            return prestamo.EstadoEfectivo();
        }

        /// <summary>
        /// Ordena los préstamos por la fecha de vencimiento derivada
        /// (fecha de préstamo + 14 días), de la más próxima a la más lejana (4.3).
        /// </summary>
        public List<Prestamo> ObtenerOrdenadosPorFechaVencimiento()
        {
            return _prestamos
                .OrderBy(p => p.FechaVencimiento)
                .ThenBy(p => p.Id, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Promedio de días de los préstamos devueltos (población: préstamos cerrados).
        /// Los préstamos activos o vencidos no tienen duración final y no se incluyen.
        /// </summary>
        public double PromedioDiasPrestamo()
        {
            return CalcularPromedioDias(_prestamos);
        }

        /// <summary>
        /// Cálculo puro y verificable del promedio de días.
        /// Población: solo préstamos con estado efectivo Devuelto.
        /// </summary>
        public static double CalcularPromedioDias(IEnumerable<Prestamo> prestamos)
        {
            List<Prestamo> devueltos = prestamos
                .Where(p => p.EstadoEfectivo() == EstadoPrestamo.Devuelto)
                .ToList();

            return devueltos.Count == 0 ? 0d : devueltos.Average(p => p.DiasTranscurridos());
        }

        public List<Prestamo> ObtenerPorUsuario(string idUsuarioODocumento)
        {
            Usuario? usuario = _usuarioService.ObtenerPorIdODocumento(idUsuarioODocumento);
            if (usuario is null)
            {
                return new List<Prestamo>();
            }

            return _prestamos.Where(p => p.UsuarioPrestatario.Id == usuario.Id).ToList();
        }

        public List<Prestamo> ObtenerPorLibro(string idLibro)
        {
            Libro? libro = _libroService.ObtenerPorId(idLibro);
            if (libro is null)
            {
                return new List<Prestamo>();
            }

            return _prestamos.Where(p => p.LibroPrestado.Id == libro.Id).ToList();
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

            prestamo.FechaDevolucion = DateTime.Now;
            prestamo.Estado = EstadoPrestamo.Devuelto;
            _repositorio?.Actualizar(prestamo);
            _libroService.MarcarDisponible(prestamo.LibroPrestado.Id);

            return (true, $"Devolución registrada para el préstamo {prestamo.Id}. El libro '{prestamo.LibroPrestado.Titulo}' quedó disponible.");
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

            _prestamos.Remove(prestamo);
            _repositorio?.Eliminar(prestamo.Id);
            return (true, $"Préstamo {prestamo.Id} eliminado correctamente.");
        }

        /// <summary>Indica si un préstamo está vencido sin modificar su estado almacenado.</summary>
        public bool EsVencido(Prestamo prestamo)
        {
            return prestamo.EstadoEfectivo() == EstadoPrestamo.Vencido;
        }

        /// <summary>
        /// Carga los préstamos de SQLite y reemplaza las referencias por los
        /// objetos canónicos de LibroService y UsuarioService.
        /// </summary>
        public void CargarDesdeRepositorio()
        {
            if (_repositorio is null)
            {
                return;
            }

            _prestamos.Clear();

            foreach (Prestamo prestamo in _repositorio.ObtenerTodos())
            {
                Libro? libro = _libroService.ObtenerPorId(prestamo.LibroPrestado.Id);
                if (libro is not null)
                {
                    prestamo.LibroPrestado = libro;
                }

                Usuario? usuario = _usuarioService.ObtenerPorId(prestamo.UsuarioPrestatario.Id);
                if (usuario is not null)
                {
                    prestamo.UsuarioPrestatario = usuario;
                }

                _prestamos.Add(prestamo);
            }

            _consecutivo = CalcularSiguienteConsecutivo(_prestamos.Select(p => p.Id));
        }

        /// <summary>Persiste todos los préstamos en memoria (útil para guardado explícito).</summary>
        public void GuardarEnRepositorio()
        {
            if (_repositorio is null)
            {
                return;
            }

            foreach (Prestamo prestamo in _prestamos)
            {
                _repositorio.Actualizar(prestamo);
            }
        }

        public void Limpiar()
        {
            _prestamos.Clear();
            _consecutivo = 1;
            _repositorio?.Limpiar();
        }

        private static int CalcularSiguienteConsecutivo(IEnumerable<string> ids)
        {
            int maximo = 0;

            foreach (string id in ids)
            {
                if (id.Length > 1 && int.TryParse(id.Substring(1), out int numero) && numero > maximo)
                {
                    maximo = numero;
                }
            }

            return maximo + 1;
        }
    }
}
