using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Data.Sqlite;
using biblioteca.Data;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>
    /// Implementación SQLite del repositorio de préstamos.
    /// Reconstruye las referencias a libro y usuario con los otros repositorios.
    /// </summary>
    public class PrestamoRepository : IPrestamoRepository
    {
        private readonly Database _database;
        private readonly ILibroRepository _libroRepository;
        private readonly IUsuarioRepository _usuarioRepository;

        public PrestamoRepository(Database database, ILibroRepository libroRepository, IUsuarioRepository usuarioRepository)
        {
            _database = database;
            _libroRepository = libroRepository;
            _usuarioRepository = usuarioRepository;
        }

        public List<Prestamo> ObtenerTodos()
        {
            List<Prestamo> prestamos = new List<Prestamo>();

            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                SELECT Id, LibroId, UsuarioId, FechaPrestamo, FechaDevolucion, Estado
                FROM Prestamos
                ORDER BY rowid;";

            using SqliteDataReader lector = comando.ExecuteReader();
            while (lector.Read())
            {
                prestamos.Add(Mapear(lector));
            }

            return prestamos;
        }

        public Prestamo? ObtenerPorId(string id)
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                SELECT Id, LibroId, UsuarioId, FechaPrestamo, FechaDevolucion, Estado
                FROM Prestamos
                WHERE Id = $id;";
            comando.Parameters.AddWithValue("$id", id);

            using SqliteDataReader lector = comando.ExecuteReader();
            return lector.Read() ? Mapear(lector) : null;
        }

        public void Guardar(Prestamo prestamo)
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                INSERT INTO Prestamos (Id, LibroId, UsuarioId, FechaPrestamo, FechaDevolucion, Estado)
                VALUES ($id, $libroId, $usuarioId, $fechaPrestamo, $fechaDevolucion, $estado)
                ON CONFLICT(Id) DO UPDATE SET
                    LibroId = excluded.LibroId,
                    UsuarioId = excluded.UsuarioId,
                    FechaPrestamo = excluded.FechaPrestamo,
                    FechaDevolucion = excluded.FechaDevolucion,
                    Estado = excluded.Estado;";
            comando.Parameters.AddWithValue("$id", prestamo.Id);
            comando.Parameters.AddWithValue("$libroId", prestamo.LibroPrestado.Id);
            comando.Parameters.AddWithValue("$usuarioId", prestamo.UsuarioPrestatario.Id);
            comando.Parameters.AddWithValue("$fechaPrestamo", prestamo.FechaPrestamo.ToString("o", CultureInfo.InvariantCulture));
            comando.Parameters.AddWithValue("$fechaDevolucion",
                prestamo.FechaDevolucion.HasValue
                    ? prestamo.FechaDevolucion.Value.ToString("o", CultureInfo.InvariantCulture)
                    : (object)DBNull.Value);
            comando.Parameters.AddWithValue("$estado", prestamo.Estado.ToString());
            comando.ExecuteNonQuery();
        }

        public void Eliminar(string id)
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM Prestamos WHERE Id = $id;";
            comando.Parameters.AddWithValue("$id", id);
            comando.ExecuteNonQuery();
        }

        public int Contar()
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "SELECT COUNT(*) FROM Prestamos;";
            return Convert.ToInt32(comando.ExecuteScalar());
        }

        public void Limpiar()
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM Prestamos;";
            comando.ExecuteNonQuery();
        }

        private Prestamo Mapear(SqliteDataReader lector)
        {
            string libroId = lector.GetString(1);
            string usuarioId = lector.GetString(2);

            Libro libro = _libroRepository.ObtenerPorId(libroId) ?? new Libro
            {
                Id = libroId,
                Titulo = "(libro no encontrado)"
            };

            Usuario usuario = _usuarioRepository.ObtenerPorId(usuarioId) ?? new Usuario
            {
                Id = usuarioId,
                Nombre = "(usuario no encontrado)"
            };

            return new Prestamo
            {
                Id = lector.GetString(0),
                LibroPrestado = libro,
                UsuarioPrestatario = usuario,
                FechaPrestamo = LeerFecha(lector.GetString(3)),
                FechaDevolucion = lector.IsDBNull(4) ? null : LeerFecha(lector.GetString(4)),
                Estado = Enum.TryParse(lector.GetString(5), true, out EstadoPrestamo estado)
                    ? estado
                    : EstadoPrestamo.Activo
            };
        }

        private static DateTime LeerFecha(string texto)
        {
            return DateTime.Parse(texto, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);
        }
    }
}
