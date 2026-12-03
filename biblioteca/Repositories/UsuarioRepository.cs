using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;
using biblioteca.Data;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>
    /// Implementación SQLite del repositorio de usuarios.
    /// Todas las consultas son parametrizadas y los recursos se liberan con using.
    /// </summary>
    public class UsuarioRepository : IUsuarioRepository
    {
        private const string Columnas =
            "id, nombre, apellido, documento, telefono, activo";

        private readonly Database _database;

        public UsuarioRepository(Database database)
        {
            _database = database;
        }

        public string Crear(Usuario usuario)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                INSERT INTO usuarios (id, nombre, apellido, documento, telefono, activo)
                VALUES (
                    'U' || printf('%03d',
                        COALESCE((SELECT MAX(CAST(SUBSTR(id, 2) AS INTEGER)) FROM usuarios), 0) + 1),
                    $nombre,
                    $apellido,
                    $documento,
                    $telefono,
                    $activo
                )
                RETURNING id;";
            comando.Parameters.AddWithValue("$nombre", usuario.Nombre.Trim());
            comando.Parameters.AddWithValue("$apellido", usuario.Apellido.Trim());
            comando.Parameters.AddWithValue("$documento", usuario.Documento.Trim());
            comando.Parameters.AddWithValue("$telefono", usuario.Telefono.Trim());
            comando.Parameters.AddWithValue("$activo", usuario.Activo ? 1 : 0);

            object? resultado = comando.ExecuteScalar();
            return resultado?.ToString()
                ?? throw new InvalidOperationException("SQLite no devolvió el Id del usuario creado.");
        }

        public IReadOnlyList<Usuario> ObtenerTodos()
        {
            return Consultar($"SELECT {Columnas} FROM usuarios ORDER BY id;");
        }

        public Usuario? ObtenerPorId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $"SELECT {Columnas} FROM usuarios WHERE id = $id;";
            comando.Parameters.AddWithValue("$id", id.Trim());

            using SqliteDataReader lector = comando.ExecuteReader();
            return lector.Read() ? MapearUsuario(lector) : null;
        }

        public Usuario? ObtenerPorDocumento(string documento)
        {
            if (string.IsNullOrWhiteSpace(documento))
            {
                return null;
            }

            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $@"
                SELECT {Columnas}
                FROM usuarios
                WHERE documento = $documento COLLATE NOCASE;";
            comando.Parameters.AddWithValue("$documento", documento.Trim());

            using SqliteDataReader lector = comando.ExecuteReader();
            return lector.Read() ? MapearUsuario(lector) : null;
        }

        public bool Actualizar(Usuario usuario)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                UPDATE usuarios
                SET nombre = $nombre,
                    apellido = $apellido,
                    documento = $documento,
                    telefono = $telefono,
                    activo = $activo
                WHERE id = $id;";
            comando.Parameters.AddWithValue("$id", usuario.Id);
            comando.Parameters.AddWithValue("$nombre", usuario.Nombre.Trim());
            comando.Parameters.AddWithValue("$apellido", usuario.Apellido.Trim());
            comando.Parameters.AddWithValue("$documento", usuario.Documento.Trim());
            comando.Parameters.AddWithValue("$telefono", usuario.Telefono.Trim());
            comando.Parameters.AddWithValue("$activo", usuario.Activo ? 1 : 0);

            return comando.ExecuteNonQuery() > 0;
        }

        public bool Eliminar(string id)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM usuarios WHERE id = $id;";
            comando.Parameters.AddWithValue("$id", id);
            return comando.ExecuteNonQuery() > 0;
        }

        public IReadOnlyList<Usuario> Buscar(string criterio)
        {
            if (string.IsNullOrWhiteSpace(criterio))
            {
                return Array.Empty<Usuario>();
            }

            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $@"
                SELECT {Columnas}
                FROM usuarios
                WHERE id                    LIKE $criterio COLLATE NOCASE
                   OR nombre                LIKE $criterio COLLATE NOCASE
                   OR apellido              LIKE $criterio COLLATE NOCASE
                   OR documento             LIKE $criterio COLLATE NOCASE
                   OR (nombre || ' ' || apellido) LIKE $criterio COLLATE NOCASE
                ORDER BY nombre COLLATE NOCASE, apellido COLLATE NOCASE;";
            comando.Parameters.AddWithValue("$criterio", $"%{criterio.Trim()}%");

            return LeerLista(comando);
        }

        public IReadOnlyList<Usuario> BuscarPorEstado(bool activo)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $@"
                SELECT {Columnas}
                FROM usuarios
                WHERE activo = $activo
                ORDER BY nombre COLLATE NOCASE, apellido COLLATE NOCASE;";
            comando.Parameters.AddWithValue("$activo", activo ? 1 : 0);

            return LeerLista(comando);
        }

        public IReadOnlyList<Usuario> ObtenerOrdenadosPorNombre()
        {
            return Consultar($@"
                SELECT {Columnas}
                FROM usuarios
                ORDER BY nombre COLLATE NOCASE, apellido COLLATE NOCASE;");
        }

        public int Contar()
        {
            return EjecutarConteo("SELECT COUNT(*) FROM usuarios;");
        }

        public int ContarActivos()
        {
            return EjecutarConteo("SELECT COUNT(*) FROM usuarios WHERE activo = 1;");
        }

        public int ContarInactivos()
        {
            return EjecutarConteo("SELECT COUNT(*) FROM usuarios WHERE activo = 0;");
        }

        public void Limpiar()
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM usuarios;";
            comando.ExecuteNonQuery();
        }

        private IReadOnlyList<Usuario> Consultar(string sql)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = sql;
            return LeerLista(comando);
        }

        private static IReadOnlyList<Usuario> LeerLista(SqliteCommand comando)
        {
            List<Usuario> usuarios = new List<Usuario>();

            using SqliteDataReader lector = comando.ExecuteReader();
            while (lector.Read())
            {
                usuarios.Add(MapearUsuario(lector));
            }

            return usuarios;
        }

        private int EjecutarConteo(string sql)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = sql;
            return Convert.ToInt32(comando.ExecuteScalar());
        }

        private static Usuario MapearUsuario(SqliteDataReader lector)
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
