using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using biblioteca.Data;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>Implementación SQLite del repositorio de usuarios.</summary>
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly Database _database;

        public UsuarioRepository(Database database)
        {
            _database = database;
        }

        public List<Usuario> ObtenerTodos()
        {
            List<Usuario> usuarios = new List<Usuario>();

            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "SELECT Id, Nombre, Apellido, Documento, Telefono, Activo FROM Usuarios ORDER BY rowid;";

            using SqliteDataReader lector = comando.ExecuteReader();
            while (lector.Read())
            {
                usuarios.Add(Mapear(lector));
            }

            return usuarios;
        }

        public Usuario? ObtenerPorId(string id)
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "SELECT Id, Nombre, Apellido, Documento, Telefono, Activo FROM Usuarios WHERE Id = $id;";
            comando.Parameters.AddWithValue("$id", id);

            using SqliteDataReader lector = comando.ExecuteReader();
            return lector.Read() ? Mapear(lector) : null;
        }

        public void Guardar(Usuario usuario)
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                INSERT INTO Usuarios (Id, Nombre, Apellido, Documento, Telefono, Activo)
                VALUES ($id, $nombre, $apellido, $documento, $telefono, $activo)
                ON CONFLICT(Id) DO UPDATE SET
                    Nombre = excluded.Nombre,
                    Apellido = excluded.Apellido,
                    Documento = excluded.Documento,
                    Telefono = excluded.Telefono,
                    Activo = excluded.Activo;";
            comando.Parameters.AddWithValue("$id", usuario.Id);
            comando.Parameters.AddWithValue("$nombre", usuario.Nombre);
            comando.Parameters.AddWithValue("$apellido", usuario.Apellido);
            comando.Parameters.AddWithValue("$documento", usuario.Documento);
            comando.Parameters.AddWithValue("$telefono", usuario.Telefono);
            comando.Parameters.AddWithValue("$activo", usuario.Activo ? 1 : 0);
            comando.ExecuteNonQuery();
        }

        public void Eliminar(string id)
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM Usuarios WHERE Id = $id;";
            comando.Parameters.AddWithValue("$id", id);
            comando.ExecuteNonQuery();
        }

        public int Contar()
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "SELECT COUNT(*) FROM Usuarios;";
            return System.Convert.ToInt32(comando.ExecuteScalar());
        }

        public void Limpiar()
        {
            using SqliteConnection conexion = _database.Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM Usuarios;";
            comando.ExecuteNonQuery();
        }

        private static Usuario Mapear(SqliteDataReader lector)
        {
            return new Usuario
            {
                Id = lector.GetString(0),
                Nombre = lector.GetString(1),
                Apellido = lector.GetString(2),
                Documento = lector.GetString(3),
                Telefono = lector.GetString(4),
                Activo = lector.GetInt32(5) == 1
            };
        }
    }
}
