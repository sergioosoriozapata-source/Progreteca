using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace biblioteca.Data
{
    /// <summary>
    /// Administra la ruta, la conexión y el esquema de la base de datos SQLite (EV10).
    /// Crea el archivo y las tablas la primera vez que se ejecuta el sistema.
    /// </summary>
    public class Database
    {
        private readonly string _connectionString;

        public string Ruta { get; }

        public Database(string ruta)
        {
            Ruta = Path.GetFullPath(ruta);

            string? directorio = Path.GetDirectoryName(Ruta);
            if (!string.IsNullOrWhiteSpace(directorio))
            {
                Directory.CreateDirectory(directorio);
            }

            _connectionString = new SqliteConnectionStringBuilder
            {
                DataSource = Ruta
            }.ToString();
        }

        /// <summary>Abre una conexión nueva y activa las llaves foráneas.</summary>
        public SqliteConnection Abrir()
        {
            SqliteConnection conexion = new SqliteConnection(_connectionString);
            conexion.Open();

            using SqliteCommand pragma = conexion.CreateCommand();
            pragma.CommandText = "PRAGMA foreign_keys = ON;";
            pragma.ExecuteNonQuery();

            return conexion;
        }

        /// <summary>Crea las tablas Libros, Usuarios y Prestamos si no existen.</summary>
        public void Inicializar()
        {
            using SqliteConnection conexion = Abrir();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                CREATE TABLE IF NOT EXISTS Libros (
                    Id          TEXT PRIMARY KEY,
                    Titulo      TEXT NOT NULL,
                    Autor       TEXT NOT NULL,
                    Categoria   TEXT NOT NULL,
                    Anio        INTEGER NOT NULL,
                    Disponible  INTEGER NOT NULL
                );

                CREATE TABLE IF NOT EXISTS Usuarios (
                    Id          TEXT PRIMARY KEY,
                    Nombre      TEXT NOT NULL,
                    Apellido    TEXT NOT NULL,
                    Documento   TEXT NOT NULL,
                    Telefono    TEXT NOT NULL,
                    Activo      INTEGER NOT NULL
                );

                CREATE TABLE IF NOT EXISTS Prestamos (
                    Id               TEXT PRIMARY KEY,
                    LibroId          TEXT NOT NULL,
                    UsuarioId        TEXT NOT NULL,
                    FechaPrestamo    TEXT NOT NULL,
                    FechaDevolucion  TEXT NULL,
                    Estado           TEXT NOT NULL,
                    FOREIGN KEY (LibroId)   REFERENCES Libros (Id) ON DELETE CASCADE,
                    FOREIGN KEY (UsuarioId) REFERENCES Usuarios (Id) ON DELETE CASCADE
                );";
            comando.ExecuteNonQuery();
        }
    }
}
