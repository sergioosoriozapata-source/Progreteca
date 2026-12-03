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
        private const int VersionEsquema = 3;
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
        /// Crea o migra el esquema. La versión 3 aplica nombres en minúscula,
        /// ISBN persistido, UNIQUE, CHECK, llaves foráneas y STRICT.
        /// </summary>
        public void Initialize()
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

        /// <summary>Alias en español usado por versiones anteriores del proyecto.</summary>
        public void Inicializar()
        {
            Initialize();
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
                DROP TABLE IF EXISTS prestamos;
                DROP TABLE IF EXISTS usuarios;
                DROP TABLE IF EXISTS libros;
                DROP TABLE IF EXISTS Prestamos;
                DROP TABLE IF EXISTS Usuarios;
                DROP TABLE IF EXISTS Libros;";
            comando.ExecuteNonQuery();

            CrearEsquema(conexion);
        }

        private static void CrearEsquema(SqliteConnection conexion)
        {
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                CREATE TABLE IF NOT EXISTS libros (
                    id          TEXT PRIMARY KEY NOT NULL,
                    isbn        TEXT NOT NULL UNIQUE CHECK (length(trim(isbn)) > 0),
                    titulo      TEXT NOT NULL CHECK (length(trim(titulo)) > 0),
                    autor       TEXT NOT NULL CHECK (length(trim(autor)) > 0),
                    categoria   TEXT NOT NULL CHECK (length(trim(categoria)) > 0),
                    anio        INTEGER NOT NULL CHECK (anio BETWEEN 1 AND 2100),
                    disponible  INTEGER NOT NULL DEFAULT 1 CHECK (disponible IN (0, 1))
                ) STRICT;

                CREATE TABLE IF NOT EXISTS usuarios (
                    id          TEXT PRIMARY KEY NOT NULL,
                    nombre      TEXT NOT NULL CHECK (length(trim(nombre)) > 0),
                    apellido    TEXT NOT NULL CHECK (length(trim(apellido)) > 0),
                    documento   TEXT NOT NULL UNIQUE CHECK (length(trim(documento)) > 0),
                    telefono    TEXT NOT NULL DEFAULT '',
                    activo      INTEGER NOT NULL DEFAULT 1 CHECK (activo IN (0, 1))
                ) STRICT;

                CREATE TABLE IF NOT EXISTS prestamos (
                    id                TEXT PRIMARY KEY NOT NULL,
                    libro_id          TEXT NOT NULL,
                    usuario_id        TEXT NOT NULL,
                    fecha_prestamo    TEXT NOT NULL,
                    fecha_limite      TEXT NOT NULL,
                    fecha_devolucion  TEXT NULL,
                    estado            TEXT NOT NULL CHECK (estado IN ('Activo', 'Devuelto', 'Vencido')),
                    FOREIGN KEY (libro_id)   REFERENCES libros (id)   ON DELETE RESTRICT,
                    FOREIGN KEY (usuario_id) REFERENCES usuarios (id) ON DELETE RESTRICT
                ) STRICT;

                CREATE INDEX IF NOT EXISTS idx_libros_titulo   ON libros (titulo);
                CREATE INDEX IF NOT EXISTS idx_libros_autor    ON libros (autor);
                CREATE INDEX IF NOT EXISTS idx_usuarios_nombre ON usuarios (nombre, apellido);
                CREATE INDEX IF NOT EXISTS idx_prestamos_estado ON prestamos (estado);";
            comando.ExecuteNonQuery();
        }
    }
}
