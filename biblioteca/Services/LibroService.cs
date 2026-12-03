using System;
using System.Collections.Generic;
using System.Linq;
using biblioteca.Models;
using biblioteca.Repositories;

namespace biblioteca.Services
{
    /// <summary>
    /// Capa de servicios para la gestión de libros usando List&lt;Libro&gt;.
    /// Centraliza las operaciones de registro, consulta, actualización,
    /// búsqueda y eliminación de libros. Si recibe un repositorio,
    /// sincroniza cada cambio con SQLite (EV10).
    /// </summary>
    public class LibroService
    {
        private readonly List<Libro> _libros = new List<Libro>();
        private readonly ILibroRepository? _repositorio;
        private int _consecutivo = 1;

        public LibroService()
        {
        }

        public LibroService(ILibroRepository repositorio)
        {
            _repositorio = repositorio;
        }

        public IReadOnlyList<Libro> Libros => _libros;
        public int Total => _libros.Count;
        public int TotalDisponibles => _libros.Count(l => l.Disponible);
        public int TotalPrestados => _libros.Count(l => !l.Disponible);

        public string GenerarId()
        {
            return $"L{_consecutivo++:D3}";
        }

        /// <summary>Registra un libro nuevo y devuelve el objeto creado.</summary>
        public Libro Registrar(string isbn, string titulo, string autor, string categoria, int anio)
        {
            Libro libro = new Libro
            {
                Id = _repositorio is null ? GenerarId() : string.Empty,
                Isbn = isbn.Trim(),
                Titulo = titulo.Trim(),
                Autor = autor.Trim(),
                Categoria = categoria.Trim(),
                Anio = anio,
                Disponible = true
            };

            if (_repositorio is not null)
            {
                libro.Id = _repositorio.Crear(libro);
            }

            _libros.Add(libro);
            return libro;
        }

        /// <summary>Agrega un libro ya construido (usado para la carga inicial de datos).</summary>
        public Libro Agregar(Libro libro)
        {
            if (_repositorio is not null)
            {
                libro.Id = _repositorio.Crear(libro);
            }
            else if (string.IsNullOrWhiteSpace(libro.Id))
            {
                libro.Id = GenerarId();
            }

            _libros.Add(libro);
            return libro;
        }

        public Libro? ObtenerPorId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            return _libros.FirstOrDefault(l =>
                string.Equals(l.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public Libro? ObtenerPorIsbn(string isbn)
        {
            if (string.IsNullOrWhiteSpace(isbn))
            {
                return null;
            }

            return _libros.FirstOrDefault(l =>
                string.Equals(l.Isbn, isbn.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public Libro? ObtenerPorIdOIsbn(string valor)
        {
            return ObtenerPorId(valor) ?? ObtenerPorIsbn(valor);
        }

        public List<Libro> ObtenerTodos()
        {
            return _libros.ToList();
        }

        public List<Libro> ObtenerDisponibles()
        {
            return _libros.Where(l => l.Disponible).ToList();
        }

        public List<Libro> ObtenerPrestados()
        {
            return _libros.Where(l => !l.Disponible).ToList();
        }

        /// <summary>Devuelve los libros ordenados alfabéticamente por título (4.1).</summary>
        public List<Libro> ObtenerOrdenadosPorTitulo()
        {
            return _libros
                .OrderBy(l => l.Titulo, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>Devuelve los libros ordenados ascendentemente por año (4.1).</summary>
        public List<Libro> ObtenerOrdenadosPorAnio()
        {
            return _libros
                .OrderBy(l => l.Anio)
                .ThenBy(l => l.Titulo, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>Ordena una lista de libros por título, reutilizable para listados filtrados.</summary>
        public List<Libro> OrdenarPorTitulo(IEnumerable<Libro> libros)
        {
            return libros
                .OrderBy(l => l.Titulo, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>Ordena una lista de libros por año, reutilizable para listados filtrados.</summary>
        public List<Libro> OrdenarPorAnio(IEnumerable<Libro> libros)
        {
            return libros
                .OrderBy(l => l.Anio)
                .ThenBy(l => l.Titulo, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>Busca por ID/ISBN, título, autor o categoría.</summary>
        public List<Libro> Buscar(string criterio)
        {
            if (string.IsNullOrWhiteSpace(criterio))
            {
                return new List<Libro>();
            }

            string c = criterio.Trim();
            return _libros.Where(l =>
                l.Id.Contains(c, StringComparison.OrdinalIgnoreCase) ||
                l.Isbn.Contains(c, StringComparison.OrdinalIgnoreCase) ||
                l.Titulo.Contains(c, StringComparison.OrdinalIgnoreCase) ||
                l.Autor.Contains(c, StringComparison.OrdinalIgnoreCase) ||
                l.Categoria.Contains(c, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        public (bool exito, string mensaje) ActualizarTitulo(string id, string nuevoTitulo)
        {
            Libro? libro = ObtenerPorId(id);
            if (libro is null)
            {
                return (false, "No existe un libro con ese ID/ISBN.");
            }

            if (string.IsNullOrWhiteSpace(nuevoTitulo))
            {
                return (false, "El título no puede estar vacío.");
            }

            libro.Titulo = nuevoTitulo.Trim();
            _repositorio?.Actualizar(libro);
            return (true, $"Título actualizado a '{libro.Titulo}'.");
        }

        public (bool exito, string mensaje) ActualizarAutor(string id, string nuevoAutor)
        {
            Libro? libro = ObtenerPorId(id);
            if (libro is null)
            {
                return (false, "No existe un libro con ese ID/ISBN.");
            }

            if (string.IsNullOrWhiteSpace(nuevoAutor))
            {
                return (false, "El autor no puede estar vacío.");
            }

            libro.Autor = nuevoAutor.Trim();
            _repositorio?.Actualizar(libro);
            return (true, $"Autor actualizado a '{libro.Autor}'.");
        }

        public (bool exito, string mensaje) ActualizarAnioCategoria(string id, int nuevoAnio, string nuevaCategoria)
        {
            Libro? libro = ObtenerPorId(id);
            if (libro is null)
            {
                return (false, "No existe un libro con ese ID/ISBN.");
            }

            if (nuevoAnio <= 0)
            {
                return (false, "El año debe ser mayor que cero.");
            }

            libro.Anio = nuevoAnio;
            if (!string.IsNullOrWhiteSpace(nuevaCategoria))
            {
                libro.Categoria = nuevaCategoria.Trim();
            }

            _repositorio?.Actualizar(libro);
            return (true, $"Año/categoría actualizados: {libro.Anio} - {libro.Categoria}.");
        }

        public (bool exito, string mensaje) Eliminar(string id)
        {
            Libro? libro = ObtenerPorId(id);
            if (libro is null)
            {
                return (false, "No existe un libro con ese ID/ISBN.");
            }

            if (!libro.Disponible)
            {
                return (false, "No se puede eliminar: el libro está prestado actualmente.");
            }

            _libros.Remove(libro);
            _repositorio?.Eliminar(libro.Id);
            return (true, $"Libro '{libro.Titulo}' eliminado correctamente.");
        }

        public bool MarcarPrestado(string id)
        {
            Libro? libro = ObtenerPorId(id);
            if (libro is null || !libro.Disponible)
            {
                return false;
            }

            libro.Disponible = false;
            _repositorio?.Actualizar(libro);
            return true;
        }

        public bool MarcarDisponible(string id)
        {
            Libro? libro = ObtenerPorId(id);
            if (libro is null)
            {
                return false;
            }

            libro.Disponible = true;
            _repositorio?.Actualizar(libro);
            return true;
        }

        /// <summary>Carga los libros almacenados en SQLite dentro de la colección en memoria.</summary>
        public void CargarDesdeRepositorio()
        {
            if (_repositorio is null)
            {
                return;
            }

            _libros.Clear();
            _libros.AddRange(_repositorio.ObtenerTodos());
            _consecutivo = CalcularSiguienteConsecutivo(_libros.Select(l => l.Id));
        }

        /// <summary>Persiste todos los libros en memoria (útil para guardado explícito).</summary>
        public void GuardarEnRepositorio()
        {
            if (_repositorio is null)
            {
                return;
            }

            foreach (Libro libro in _libros)
            {
                _repositorio.Actualizar(libro);
            }
        }

        public void Limpiar()
        {
            _libros.Clear();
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
