using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using biblioteca.Models;
using biblioteca.Repositories;

namespace biblioteca.Services
{
    /// <summary>
    /// Reglas de negocio de libros. El repositorio es la única fuente de verdad:
    /// el servicio no conserva listas en memoria y cada consulta vuelve a SQLite.
    /// </summary>
    public class LibroService
    {
        private readonly ILibroRepository _repositorio;

        public LibroService(ILibroRepository repositorio)
        {
            _repositorio = repositorio
                ?? throw new ArgumentNullException(nameof(repositorio));
        }

        // KPIs resueltos con COUNT(*) y ExecuteScalar en SQLite.
        public int Total => _repositorio.Contar();
        public int TotalDisponibles => _repositorio.ContarDisponibles();
        public int TotalPrestados => _repositorio.ContarPrestados();

        /// <summary>Registra un libro nuevo validando datos y duplicados.</summary>
        public (bool exito, string mensaje, Libro? libro) Registrar(
            string isbn,
            string titulo,
            string autor,
            string categoria,
            int anio)
        {
            if (string.IsNullOrWhiteSpace(isbn) ||
                string.IsNullOrWhiteSpace(titulo) ||
                string.IsNullOrWhiteSpace(autor) ||
                string.IsNullOrWhiteSpace(categoria))
            {
                return (false, "ISBN, título, autor y categoría son obligatorios.", null);
            }

            if (anio < 1 || anio > 2100)
            {
                return (false, "El año debe estar entre 1 y 2100.", null);
            }

            if (_repositorio.ObtenerPorIsbn(isbn) is not null)
            {
                return (false, $"Ya existe un libro con el ISBN {isbn.Trim()}.", null);
            }

            Libro libro = new Libro
            {
                Isbn = isbn.Trim(),
                Titulo = titulo.Trim(),
                Autor = autor.Trim(),
                Categoria = categoria.Trim(),
                Anio = anio,
                Disponible = true
            };

            try
            {
                libro.Id = _repositorio.Crear(libro);
                return (true, $"Libro registrado con ID {libro.Id}.", libro);
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return (false, ErrorSqlite.Describir(ex), null);
            }
        }

        public Libro? ObtenerPorId(string id)
        {
            return string.IsNullOrWhiteSpace(id)
                ? null
                : _repositorio.ObtenerPorId(id.Trim());
        }

        public Libro? ObtenerPorIsbn(string isbn)
        {
            return string.IsNullOrWhiteSpace(isbn)
                ? null
                : _repositorio.ObtenerPorIsbn(isbn.Trim());
        }

        /// <summary>Busca por Id o por ISBN, permitiendo un único campo de entrada.</summary>
        public Libro? ObtenerPorIdOIsbn(string valor)
        {
            return ObtenerPorId(valor) ?? ObtenerPorIsbn(valor);
        }

        public IReadOnlyList<Libro> ObtenerTodos()
        {
            return _repositorio.ObtenerTodos();
        }

        public IReadOnlyList<Libro> ObtenerDisponibles()
        {
            return _repositorio.ObtenerDisponibles();
        }

        public IReadOnlyList<Libro> ObtenerPrestados()
        {
            return _repositorio.ObtenerPrestados();
        }

        /// <summary>Listado ordenado por título con ORDER BY en SQLite (4.1).</summary>
        public IReadOnlyList<Libro> ObtenerOrdenadosPorTitulo()
        {
            return _repositorio.ObtenerOrdenadosPorTitulo();
        }

        /// <summary>Listado ordenado por año con ORDER BY en SQLite (4.1).</summary>
        public IReadOnlyList<Libro> ObtenerOrdenadosPorAnio()
        {
            return _repositorio.ObtenerOrdenadosPorAnio();
        }

        public List<Libro> OrdenarPorTitulo(IEnumerable<Libro> libros)
        {
            return libros
                .OrderBy(l => l.Titulo, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(l => l.Anio)
                .ToList();
        }

        public List<Libro> OrdenarPorAnio(IEnumerable<Libro> libros)
        {
            return libros
                .OrderBy(l => l.Anio)
                .ThenBy(l => l.Titulo, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>Busca por ISBN, título, autor, categoría o Id con SQL parametrizado.</summary>
        public IReadOnlyList<Libro> Buscar(string criterio)
        {
            return _repositorio.Buscar(criterio);
        }

        /// <summary>Filtra por estado de disponibilidad directamente en SQLite.</summary>
        public IReadOnlyList<Libro> BuscarPorEstado(bool disponible)
        {
            return _repositorio.BuscarPorEstado(disponible);
        }

        public (bool exito, string mensaje) ActualizarTitulo(string idOIsbn, string nuevoTitulo)
        {
            Libro? libro = ObtenerPorIdOIsbn(idOIsbn);
            if (libro is null)
            {
                return (false, "No existe un libro con ese ID/ISBN.");
            }

            if (string.IsNullOrWhiteSpace(nuevoTitulo))
            {
                return (false, "El título no puede estar vacío.");
            }

            libro.Titulo = nuevoTitulo.Trim();
            return GuardarCambios(libro, $"Título actualizado a '{libro.Titulo}'.");
        }

        public (bool exito, string mensaje) ActualizarAutor(string idOIsbn, string nuevoAutor)
        {
            Libro? libro = ObtenerPorIdOIsbn(idOIsbn);
            if (libro is null)
            {
                return (false, "No existe un libro con ese ID/ISBN.");
            }

            if (string.IsNullOrWhiteSpace(nuevoAutor))
            {
                return (false, "El autor no puede estar vacío.");
            }

            libro.Autor = nuevoAutor.Trim();
            return GuardarCambios(libro, $"Autor actualizado a '{libro.Autor}'.");
        }

        public (bool exito, string mensaje) ActualizarAnioCategoria(
            string idOIsbn,
            int nuevoAnio,
            string nuevaCategoria)
        {
            Libro? libro = ObtenerPorIdOIsbn(idOIsbn);
            if (libro is null)
            {
                return (false, "No existe un libro con ese ID/ISBN.");
            }

            if (nuevoAnio < 1 || nuevoAnio > 2100)
            {
                return (false, "El año debe estar entre 1 y 2100.");
            }

            if (string.IsNullOrWhiteSpace(nuevaCategoria))
            {
                return (false, "La categoría no puede estar vacía.");
            }

            libro.Anio = nuevoAnio;
            libro.Categoria = nuevaCategoria.Trim();
            return GuardarCambios(libro, $"Año/categoría actualizados: {libro.Anio} - {libro.Categoria}.");
        }

        public (bool exito, string mensaje) Eliminar(string idOIsbn)
        {
            Libro? libro = ObtenerPorIdOIsbn(idOIsbn);
            if (libro is null)
            {
                return (false, "No existe un libro con ese ID/ISBN.");
            }

            if (!libro.Disponible)
            {
                return (false, "No se puede eliminar: el libro está prestado actualmente.");
            }

            try
            {
                return _repositorio.Eliminar(libro.Id)
                    ? (true, $"Libro '{libro.Titulo}' eliminado correctamente.")
                    : (false, "No se pudo eliminar el libro porque ya no existe.");
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return (false, ErrorSqlite.Describir(ex));
            }
        }

        public bool MarcarPrestado(string id)
        {
            Libro? libro = ObtenerPorId(id);
            if (libro is null || !libro.Disponible)
            {
                return false;
            }

            libro.Disponible = false;
            return _repositorio.Actualizar(libro);
        }

        public bool MarcarDisponible(string id)
        {
            Libro? libro = ObtenerPorId(id);
            if (libro is null)
            {
                return false;
            }

            libro.Disponible = true;
            return _repositorio.Actualizar(libro);
        }

        public void Limpiar()
        {
            _repositorio.Limpiar();
        }

        private (bool exito, string mensaje) GuardarCambios(Libro libro, string mensajeExito)
        {
            try
            {
                return _repositorio.Actualizar(libro)
                    ? (true, mensajeExito)
                    : (false, "No se encontró el registro para actualizar.");
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return (false, ErrorSqlite.Describir(ex));
            }
        }
    }
}
