using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using biblioteca.Data;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>
    /// Implementación SQLite del repositorio de libros.
    /// Todas las consultas son parametrizadas y los recursos se liberan con using.
    /// </summary>
    public class LibroRepository : ILibroRepository
    {
        private const string Columnas =
            "id, isbn, titulo, autor, categoria, anio, disponible";

        private readonly Database _database;

        public LibroRepository(Database database)
        {
            _database = database;
        }

        public string Crear(Libro libro)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                INSERT INTO libros (id, isbn, titulo, autor, categoria, anio, disponible)
                VALUES (
                    'L' || printf('%03d',
                        COALESCE((SELECT MAX(CAST(SUBSTR(id, 2) AS INTEGER)) FROM libros), 0) + 1),
                    $isbn,
                    $titulo,
                    $autor,
                    $categoria,
                    $anio,
                    $disponible
                )
                RETURNING id;";
            comando.Parameters.AddWithValue("$isbn", libro.Isbn.Trim());
            comando.Parameters.AddWithValue("$titulo", libro.Titulo.Trim());
            comando.Parameters.AddWithValue("$autor", libro.Autor.Trim());
            comando.Parameters.AddWithValue("$categoria", libro.Categoria.Trim());
            comando.Parameters.AddWithValue("$anio", libro.Anio);
            comando.Parameters.AddWithValue("$disponible", libro.Disponible ? 1 : 0);

            object? resultado = comando.ExecuteScalar();
            return resultado?.ToString()
                ?? throw new InvalidOperationException("SQLite no devolvió el Id del libro creado.");
        }

        public IReadOnlyList<Libro> ObtenerTodos()
        {
            return Consultar($"SELECT {Columnas} FROM libros ORDER BY id;");
        }

        public Libro? ObtenerPorId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $"SELECT {Columnas} FROM libros WHERE id = $id;";
            comando.Parameters.AddWithValue("$id", id.Trim());

            using SqliteDataReader lector = comando.ExecuteReader();
            return lector.Read() ? MapearLibro(lector) : null;
        }

        public Libro? ObtenerPorIsbn(string isbn)
        {
            if (string.IsNullOrWhiteSpace(isbn))
            {
                return null;
            }

            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $@"
                SELECT {Columnas}
                FROM libros
                WHERE isbn = $isbn COLLATE NOCASE;";
            comando.Parameters.AddWithValue("$isbn", isbn.Trim());

            using SqliteDataReader lector = comando.ExecuteReader();
            return lector.Read() ? MapearLibro(lector) : null;
        }

        public bool Actualizar(Libro libro)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                UPDATE libros
                SET isbn = $isbn,
                    titulo = $titulo,
                    autor = $autor,
                    categoria = $categoria,
                    anio = $anio,
                    disponible = $disponible
                WHERE id = $id;";
            comando.Parameters.AddWithValue("$id", libro.Id);
            comando.Parameters.AddWithValue("$isbn", libro.Isbn.Trim());
            comando.Parameters.AddWithValue("$titulo", libro.Titulo.Trim());
            comando.Parameters.AddWithValue("$autor", libro.Autor.Trim());
            comando.Parameters.AddWithValue("$categoria", libro.Categoria.Trim());
            comando.Parameters.AddWithValue("$anio", libro.Anio);
            comando.Parameters.AddWithValue("$disponible", libro.Disponible ? 1 : 0);

            return comando.ExecuteNonQuery() > 0;
        }

        public bool Eliminar(string id)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM libros WHERE id = $id;";
            comando.Parameters.AddWithValue("$id", id);
            return comando.ExecuteNonQuery() > 0;
        }

        public IReadOnlyList<Libro> Buscar(string criterio)
        {
            if (string.IsNullOrWhiteSpace(criterio))
            {
                return Array.Empty<Libro>();
            }

            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $@"
                SELECT {Columnas}
                FROM libros
                WHERE id        LIKE $criterio COLLATE NOCASE
                   OR isbn      LIKE $criterio COLLATE NOCASE
                   OR titulo    LIKE $criterio COLLATE NOCASE
                   OR autor     LIKE $criterio COLLATE NOCASE
                   OR categoria LIKE $criterio COLLATE NOCASE
                ORDER BY titulo COLLATE NOCASE;";
            comando.Parameters.AddWithValue("$criterio", $"%{criterio.Trim()}%");

            return LeerLista(comando);
        }

        public IReadOnlyList<Libro> BuscarPorEstado(bool disponible)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $@"
                SELECT {Columnas}
                FROM libros
                WHERE disponible = $disponible
                ORDER BY titulo COLLATE NOCASE;";
            comando.Parameters.AddWithValue("$disponible", disponible ? 1 : 0);

            return LeerLista(comando);
        }

        public IReadOnlyList<Libro> ObtenerDisponibles()
        {
            return BuscarPorEstado(true);
        }

        public IReadOnlyList<Libro> ObtenerPrestados()
        {
            return BuscarPorEstado(false);
        }

        public IReadOnlyList<Libro> ObtenerOrdenadosPorTitulo()
        {
            return Consultar($@"
                SELECT {Columnas}
                FROM libros
                ORDER BY titulo COLLATE NOCASE, anio;");
        }

        public IReadOnlyList<Libro> ObtenerOrdenadosPorAnio()
        {
            return Consultar($@"
                SELECT {Columnas}
                FROM libros
                ORDER BY anio, titulo COLLATE NOCASE;");
        }

        public int Contar()
        {
            return EjecutarConteo("SELECT COUNT(*) FROM libros;");
        }

        public int ContarDisponibles()
        {
            return EjecutarConteo("SELECT COUNT(*) FROM libros WHERE disponible = 1;");
        }

        public int ContarPrestados()
        {
            return EjecutarConteo("SELECT COUNT(*) FROM libros WHERE disponible = 0;");
        }

        public void Limpiar()
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM libros;";
            comando.ExecuteNonQuery();
        }

        private IReadOnlyList<Libro> Consultar(string sql)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = sql;
            return LeerLista(comando);
        }

        private static IReadOnlyList<Libro> LeerLista(SqliteCommand comando)
        {
            List<Libro> libros = new List<Libro>();

            using SqliteDataReader lector = comando.ExecuteReader();
            while (lector.Read())
            {
                libros.Add(MapearLibro(lector));
            }

            return libros;
        }

        private int EjecutarConteo(string sql)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = sql;
            return Convert.ToInt32(comando.ExecuteScalar());
        }

        private static Libro MapearLibro(SqliteDataReader lector)
        {
            return new Libro
            {
                Id = lector.GetString(0),
                Isbn = lector.GetString(1),
                Titulo = lector.GetString(2),
                Autor = lector.GetString(3),
                Categoria = lector.GetString(4),
                Anio = lector.GetInt32(5),
                Disponible = lector.GetInt32(6) == 1
            };
        }
    }
}
