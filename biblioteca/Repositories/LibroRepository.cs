using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using biblioteca.Data;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>Implementación SQLite del repositorio de libros.</summary>
    public class LibroRepository : ILibroRepository
    {
        private readonly Database _database;

        public LibroRepository(Database database)
        {
            _database = database;
        }

        public List<Libro> ObtenerTodos()
        {
            List<Libro> libros = new List<Libro>();

            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "SELECT Id, Isbn, Titulo, Autor, Categoria, Anio, Disponible FROM Libros ORDER BY rowid;";

            using SqliteDataReader lector = comando.ExecuteReader();
            while (lector.Read())
            {
                libros.Add(Mapear(lector));
            }

            return libros;
        }

        public Libro? ObtenerPorId(string id)
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "SELECT Id, Isbn, Titulo, Autor, Categoria, Anio, Disponible FROM Libros WHERE Id = $id;";
            comando.Parameters.AddWithValue("$id", id);

            using SqliteDataReader lector = comando.ExecuteReader();
            return lector.Read() ? Mapear(lector) : null;
        }

        public void Guardar(Libro libro)
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                INSERT INTO Libros (Id, Isbn, Titulo, Autor, Categoria, Anio, Disponible)
                VALUES ($id, $isbn, $titulo, $autor, $categoria, $anio, $disponible)
                ON CONFLICT(Id) DO UPDATE SET
                    Isbn = excluded.Isbn,
                    Titulo = excluded.Titulo,
                    Autor = excluded.Autor,
                    Categoria = excluded.Categoria,
                    Anio = excluded.Anio,
                    Disponible = excluded.Disponible;";
            comando.Parameters.AddWithValue("$id", libro.Id);
            comando.Parameters.AddWithValue("$isbn", libro.Isbn);
            comando.Parameters.AddWithValue("$titulo", libro.Titulo);
            comando.Parameters.AddWithValue("$autor", libro.Autor);
            comando.Parameters.AddWithValue("$categoria", libro.Categoria);
            comando.Parameters.AddWithValue("$anio", libro.Anio);
            comando.Parameters.AddWithValue("$disponible", libro.Disponible ? 1 : 0);
            comando.ExecuteNonQuery();
        }

        public void Eliminar(string id)
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM Libros WHERE Id = $id;";
            comando.Parameters.AddWithValue("$id", id);
            comando.ExecuteNonQuery();
        }

        public int Contar()
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "SELECT COUNT(*) FROM Libros;";
            return System.Convert.ToInt32(comando.ExecuteScalar());
        }

        public void Limpiar()
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM Libros;";
            comando.ExecuteNonQuery();
        }

        private static Libro Mapear(SqliteDataReader lector)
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
