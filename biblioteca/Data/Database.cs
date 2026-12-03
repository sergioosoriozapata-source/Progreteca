using System;
using System.IO;
using Microsoft.Data.Sqlite;

namespace biblioteca.Data
{
    /// <summary>
    /// Administra la ruta, la conexión y el esquema de la base de datos SQLite (EV10).
    /// Por defecto guarda biblioteca.db en LocalApplicationData\Progreteca.
    /// </summary>
    public class Database
    {
        private const int VersionEsquema = 2;
        private readonly string _connectionString;

        public string Ruta { get; }

        public Database()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Progreteca",
                "biblioteca.db"))
        {
        }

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
                DataSource = Ruta,
                Mode = SqliteOpenMode.ReadWriteCreate,
                ForeignKeys = true
            }.ToString();
        }

        /// <summary>
        /// Devuelve una conexión abierta. Si la apertura o la configuración falla,
        /// libera la conexión antes de relanzar la excepción.
        /// </summary>
        public SqliteConnection GetConnection()
        {
            SqliteConnection? conexion = null;

            try
            {
                conexion = new SqliteConnection(_connectionString);
                conexion.Open();

                using SqliteCommand pragma = conexion.CreateCommand();
                pragma.CommandText = "PRAGMA foreign_keys = ON;";
                pragma.ExecuteNonQuery();

                return conexion;
            }
            catch
            {
                conexion?.Dispose();
                throw;
            }
        }

        /// <summary>Alias conservado para el código existente.</summary>
        public SqliteConnection Abrir()
        {
            return GetConnection();
        }

        /// <summary>
        /// Crea o migra el esquema. La versión 2 incorpora ISBN, UNIQUE, CHECK y STRICT.
        /// Si detecta una base anterior, la reconstruye para aplicar el esquema estricto.
        /// </summary>
        public void Inicializar()
        {
            using SqliteConnection conexion = GetConnection();
            int version = LeerVersion(conexion);

            if (version < VersionEsquema)
            {
                RecrearEsquema(conexion);
                EscribirVersion(conexion, VersionEsquema);
            }
            else
            {
                CrearEsquema(conexion);
            }
        }

        private static int LeerVersion(SqliteConnection conexion)
        {
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "PRAGMA user_version;";
            return Convert.ToInt32(comando.ExecuteScalar());
        }

        private static void EscribirVersion(SqliteConnection conexion, int version)
        {
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $"PRAGMA user_version = {version};";
            comando.ExecuteNonQuery();
        }

        private static void RecrearEsquema(SqliteConnection conexion)
        {
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                DROP TABLE IF EXISTS Prestamos;
                DROP TABLE IF EXISTS Libros;
                DROP TABLE IF EXISTS Usuarios;";
            comando.ExecuteNonQuery();

            CrearEsquema(conexion);
        }

        private static void CrearEsquema(SqliteConnection conexion)
        {
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                CREATE TABLE IF NOT EXISTS Libros (
                    Id          TEXT PRIMARY KEY,
                    Isbn        TEXT NOT NULL UNIQUE CHECK (length(trim(Isbn)) > 0),
                    Titulo      TEXT NOT NULL,
                    Autor       TEXT NOT NULL,
                    Categoria   TEXT NOT NULL,
                    Anio        INTEGER NOT NULL CHECK (Anio BETWEEN 1 AND 2100),
                    Disponible  INTEGER NOT NULL CHECK (Disponible IN (0, 1))
                ) STRICT;

                CREATE TABLE IF NOT EXISTS Usuarios (
                    Id          TEXT PRIMARY KEY,
                    Nombre      TEXT NOT NULL,
                    Apellido    TEXT NOT NULL,
                    Documento   TEXT NOT NULL UNIQUE CHECK (length(trim(Documento)) > 0),
                    Telefono    TEXT NOT NULL,
                    Activo      INTEGER NOT NULL CHECK (Activo IN (0, 1))
                ) STRICT;

                CREATE TABLE IF NOT EXISTS Prestamos (
                    Id               TEXT PRIMARY KEY,
                    LibroId          TEXT NOT NULL,
                    UsuarioId        TEXT NOT NULL,
                    FechaPrestamo    TEXT NOT NULL,
                    FechaDevolucion  TEXT NULL,
                    Estado           TEXT NOT NULL CHECK (Estado IN ('Activo', 'Devuelto', 'Vencido')),
                    FOREIGN KEY (LibroId)   REFERENCES Libros (Id) ON DELETE CASCADE,
                    FOREIGN KEY (UsuarioId) REFERENCES Usuarios (Id) ON DELETE CASCADE
                ) STRICT;";
            comando.ExecuteNonQuery();
        }
    }
}
