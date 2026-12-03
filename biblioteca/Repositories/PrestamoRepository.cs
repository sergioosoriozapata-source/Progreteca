using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Data.Sqlite;
using biblioteca.Data;
using biblioteca.Exceptions;
using biblioteca.Models;

namespace biblioteca.Repositories
{
    /// <summary>
    /// Implementación SQLite del repositorio de préstamos.
    /// Lee el préstamo junto con su libro y usuario mediante JOIN, sin depender
    /// de otras conexiones ni de colecciones en memoria.
    /// </summary>
    public class PrestamoRepository : IPrestamoRepository
    {
        private const string SelectBase = @"
            SELECT p.id, p.libro_id, p.usuario_id, p.fecha_prestamo, p.fecha_limite,
                   p.fecha_devolucion, p.estado,
                   l.isbn, l.titulo, l.autor, l.categoria, l.anio, l.disponible,
                   u.nombre, u.apellido, u.documento, u.telefono, u.activo
            FROM prestamos p
            INNER JOIN libros l   ON l.id = p.libro_id
            INNER JOIN usuarios u ON u.id = p.usuario_id";

        private const string FiltroActivo =
            "(p.estado = 'Activo' AND julianday(p.fecha_limite) >= julianday('now'))";

        private const string FiltroVencido =
            "(p.estado = 'Vencido' OR (p.estado = 'Activo' AND julianday(p.fecha_limite) < julianday('now')))";

        private const string FiltroCerrado =
            "(p.estado = 'Devuelto' OR p.fecha_devolucion IS NOT NULL)";

        private readonly Database _database;

        public PrestamoRepository(Database database)
        {
            _database = database;
        }

        /// <summary>Constructor conservado para integraciones anteriores.</summary>
        public PrestamoRepository(
            Database database,
            ILibroRepository libroRepository,
            IUsuarioRepository usuarioRepository)
            : this(database)
        {
            _ = libroRepository;
            _ = usuarioRepository;
        }

        public string Crear(Prestamo prestamo)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                INSERT INTO prestamos
                    (id, libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado)
                VALUES (
                    'P' || printf('%03d',
                        COALESCE((SELECT MAX(CAST(SUBSTR(id, 2) AS INTEGER)) FROM prestamos), 0) + 1),
                    $libroId,
                    $usuarioId,
                    $fechaPrestamo,
                    $fechaLimite,
                    $fechaDevolucion,
                    $estado
                )
                RETURNING id;";
            AgregarParametros(prestamo, comando);

            object? resultado = comando.ExecuteScalar();
            return resultado?.ToString()
                ?? throw new InvalidOperationException("SQLite no devolvió el Id del préstamo creado.");
        }

        public string CrearPrestamo(Prestamo prestamo)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteTransaction transaccion = conexion.BeginTransaction();

            try
            {
                using SqliteCommand insertar = conexion.CreateCommand();
                insertar.Transaction = transaccion;
                insertar.CommandText = @"
                    INSERT INTO prestamos
                        (id, libro_id, usuario_id, fecha_prestamo, fecha_limite, fecha_devolucion, estado)
                    VALUES (
                        'P' || printf('%03d',
                            COALESCE((SELECT MAX(CAST(SUBSTR(id, 2) AS INTEGER)) FROM prestamos), 0) + 1),
                        $libroId,
                        $usuarioId,
                        $fechaPrestamo,
                        $fechaLimite,
                        $fechaDevolucion,
                        $estado
                    )
                    RETURNING id;";
                AgregarParametros(prestamo, insertar);

                object? resultado = insertar.ExecuteScalar();
                string id = resultado?.ToString()
                    ?? throw new InvalidOperationException("SQLite no devolvió el Id del préstamo creado.");

                using SqliteCommand actualizarLibro = conexion.CreateCommand();
                actualizarLibro.Transaction = transaccion;
                actualizarLibro.CommandText = @"
                    UPDATE libros
                    SET disponible = 0
                    WHERE id = $libroId
                      AND disponible = 1;";
                actualizarLibro.Parameters.AddWithValue("$libroId", prestamo.LibroPrestado.Id);

                if (actualizarLibro.ExecuteNonQuery() != 1)
                {
                    throw new LibroNoDisponibleException(
                        prestamo.LibroPrestado.Id,
                        prestamo.LibroPrestado.Titulo);
                }

                transaccion.Commit();
                return id;
            }
            catch
            {
                transaccion.Rollback();
                throw;
            }
        }

        public bool RegistrarDevolucion(string idPrestamo, DateTime fechaDevolucion)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteTransaction transaccion = conexion.BeginTransaction();

            try
            {
                string libroId;
                string estado;

                using (SqliteCommand consultar = conexion.CreateCommand())
                {
                    consultar.Transaction = transaccion;
                    consultar.CommandText = @"
                        SELECT libro_id, estado
                        FROM prestamos
                        WHERE id = $id;";
                    consultar.Parameters.AddWithValue("$id", idPrestamo);

                    using SqliteDataReader lector = consultar.ExecuteReader();
                    if (!lector.Read())
                    {
                        throw new PrestamoNoEncontradoException(idPrestamo);
                    }

                    libroId = lector.GetString(0);
                    estado = lector.GetString(1);
                }

                if (estado.Equals("Devuelto", StringComparison.OrdinalIgnoreCase))
                {
                    throw new PrestamoYaDevueltoException(idPrestamo);
                }

                using SqliteCommand actualizarPrestamo = conexion.CreateCommand();
                actualizarPrestamo.Transaction = transaccion;
                actualizarPrestamo.CommandText = @"
                    UPDATE prestamos
                    SET estado = 'Devuelto',
                        fecha_devolucion = $fecha
                    WHERE id = $id
                      AND estado <> 'Devuelto';";
                actualizarPrestamo.Parameters.AddWithValue("$id", idPrestamo);
                actualizarPrestamo.Parameters.AddWithValue("$fecha",
                    fechaDevolucion.ToString("o", CultureInfo.InvariantCulture));

                if (actualizarPrestamo.ExecuteNonQuery() != 1)
                {
                    throw new PrestamoYaDevueltoException(idPrestamo);
                }

                using SqliteCommand actualizarLibro = conexion.CreateCommand();
                actualizarLibro.Transaction = transaccion;
                actualizarLibro.CommandText = @"
                    UPDATE libros
                    SET disponible = 1
                    WHERE id = $libroId;";
                actualizarLibro.Parameters.AddWithValue("$libroId", libroId);

                if (actualizarLibro.ExecuteNonQuery() != 1)
                {
                    throw new BibliotecaException(
                        $"No se encontró el libro {libroId} asociado al préstamo {idPrestamo}.");
                }

                transaccion.Commit();
                return true;
            }
            catch
            {
                transaccion.Rollback();
                throw;
            }
        }

        public IReadOnlyList<Prestamo> ObtenerTodos()
        {
            return Consultar($"{SelectBase} ORDER BY p.id;");
        }

        public Prestamo? ObtenerPorId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $"{SelectBase} WHERE p.id = $id;";
            comando.Parameters.AddWithValue("$id", id.Trim());

            using SqliteDataReader lector = comando.ExecuteReader();
            return lector.Read() ? MapearPrestamo(lector) : null;
        }

        public bool Actualizar(Prestamo prestamo)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                UPDATE prestamos
                SET libro_id = $libroId,
                    usuario_id = $usuarioId,
                    fecha_prestamo = $fechaPrestamo,
                    fecha_limite = $fechaLimite,
                    fecha_devolucion = $fechaDevolucion,
                    estado = $estado
                WHERE id = $id;";
            comando.Parameters.AddWithValue("$id", prestamo.Id);
            AgregarParametros(prestamo, comando);

            return comando.ExecuteNonQuery() > 0;
        }

        public bool Eliminar(string id)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM prestamos WHERE id = $id;";
            comando.Parameters.AddWithValue("$id", id);
            return comando.ExecuteNonQuery() > 0;
        }

        public IReadOnlyList<Prestamo> Buscar(string criterio, string? estado = null)
        {
            if (string.IsNullOrWhiteSpace(criterio) && string.IsNullOrWhiteSpace(estado))
            {
                return ObtenerTodos();
            }

            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $@"
                {SelectBase}
                WHERE (
                    p.id                 LIKE $criterio COLLATE NOCASE
                    OR p.estado          LIKE $criterio COLLATE NOCASE
                    OR l.isbn            LIKE $criterio COLLATE NOCASE
                    OR l.titulo          LIKE $criterio COLLATE NOCASE
                    OR l.autor           LIKE $criterio COLLATE NOCASE
                    OR u.nombre          LIKE $criterio COLLATE NOCASE
                    OR u.apellido        LIKE $criterio COLLATE NOCASE
                    OR u.documento       LIKE $criterio COLLATE NOCASE
                )";
            comando.Parameters.AddWithValue("$criterio", $"%{criterio.Trim()}%");

            if (!string.IsNullOrWhiteSpace(estado))
            {
                comando.CommandText += " AND p.estado = $estado";
                comando.Parameters.AddWithValue("$estado", estado.Trim());
            }

            comando.CommandText += " ORDER BY p.fecha_prestamo DESC;";
            return LeerLista(comando);
        }

        public IReadOnlyList<Prestamo> ObtenerActivos()
        {
            return Consultar($"{SelectBase} WHERE {FiltroActivo} ORDER BY p.fecha_limite;");
        }

        public IReadOnlyList<Prestamo> ObtenerVencidos()
        {
            return Consultar($"{SelectBase} WHERE {FiltroVencido} ORDER BY p.fecha_limite;");
        }

        public IReadOnlyList<Prestamo> ObtenerCerrados()
        {
            return Consultar($"{SelectBase} WHERE {FiltroCerrado} ORDER BY p.fecha_devolucion DESC;");
        }

        public IReadOnlyList<Prestamo> ObtenerPorUsuario(string idUsuario)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $@"
                {SelectBase}
                WHERE p.usuario_id = $usuarioId
                ORDER BY p.fecha_prestamo DESC;";
            comando.Parameters.AddWithValue("$usuarioId", idUsuario);
            return LeerLista(comando);
        }

        public IReadOnlyList<Prestamo> ObtenerPorLibro(string idLibro)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $@"
                {SelectBase}
                WHERE p.libro_id = $libroId
                ORDER BY p.fecha_prestamo DESC;";
            comando.Parameters.AddWithValue("$libroId", idLibro);
            return LeerLista(comando);
        }

        public IReadOnlyList<Prestamo> ObtenerOrdenadosPorFechaVencimiento()
        {
            return Consultar($"{SelectBase} ORDER BY p.fecha_limite, p.id;");
        }

        public int Contar()
        {
            return EjecutarConteo("SELECT COUNT(*) FROM prestamos;");
        }

        public int ContarActivos()
        {
            return EjecutarConteo($"SELECT COUNT(*) FROM prestamos p WHERE {FiltroActivo};");
        }

        public int ContarVencidos()
        {
            return EjecutarConteo($"SELECT COUNT(*) FROM prestamos p WHERE {FiltroVencido};");
        }

        public int ContarCerrados()
        {
            return EjecutarConteo($"SELECT COUNT(*) FROM prestamos p WHERE {FiltroCerrado};");
        }

        public int ContarActivosPorUsuario(string idUsuario)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = $@"
                SELECT COUNT(*)
                FROM prestamos p
                WHERE p.usuario_id = $usuarioId
                  AND {FiltroActivo};";
            comando.Parameters.AddWithValue("$usuarioId", idUsuario);
            return Convert.ToInt32(comando.ExecuteScalar());
        }

        public double PromedioDiasDevueltos()
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = @"
                SELECT COALESCE(
                    AVG(julianday(fecha_devolucion) - julianday(fecha_prestamo)),
                    0)
                FROM prestamos
                WHERE estado = 'Devuelto'
                  AND fecha_devolucion IS NOT NULL;";
            return Convert.ToDouble(comando.ExecuteScalar(), CultureInfo.InvariantCulture);
        }

        public void Limpiar()
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = "DELETE FROM prestamos;";
            comando.ExecuteNonQuery();
        }

        private IReadOnlyList<Prestamo> Consultar(string sql)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = sql;
            return LeerLista(comando);
        }

        private static IReadOnlyList<Prestamo> LeerLista(SqliteCommand comando)
        {
            List<Prestamo> prestamos = new List<Prestamo>();

            using SqliteDataReader lector = comando.ExecuteReader();
            while (lector.Read())
            {
                prestamos.Add(MapearPrestamo(lector));
            }

            return prestamos;
        }

        private int EjecutarConteo(string sql)
        {
            using SqliteConnection conexion = _database.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = sql;
            return Convert.ToInt32(comando.ExecuteScalar());
        }

        private static void AgregarParametros(Prestamo prestamo, SqliteCommand comando)
        {
            comando.Parameters.AddWithValue("$libroId", prestamo.LibroPrestado.Id);
            comando.Parameters.AddWithValue("$usuarioId", prestamo.UsuarioPrestatario.Id);
            comando.Parameters.AddWithValue("$fechaPrestamo",
                prestamo.FechaPrestamo.ToString("o", CultureInfo.InvariantCulture));
            comando.Parameters.AddWithValue("$fechaLimite",
                prestamo.FechaLimite.ToString("o", CultureInfo.InvariantCulture));
            comando.Parameters.AddWithValue("$fechaDevolucion",
                prestamo.FechaDevolucion.HasValue
                    ? prestamo.FechaDevolucion.Value.ToString("o", CultureInfo.InvariantCulture)
                    : DBNull.Value);
            comando.Parameters.AddWithValue("$estado", prestamo.Estado.ToString());
        }

        private static Prestamo MapearPrestamo(SqliteDataReader lector)
        {
            Libro libro = new Libro
            {
                Id = lector.GetString(1),
                Isbn = lector.GetString(7),
                Titulo = lector.GetString(8),
                Autor = lector.GetString(9),
                Categoria = lector.GetString(10),
                Anio = lector.GetInt32(11),
                Disponible = lector.GetInt32(12) == 1
            };

            Usuario usuario = new Usuario
            {
                Id = lector.GetString(2),
                Nombre = lector.GetString(13),
                Apellido = lector.GetString(14),
                Documento = lector.GetString(15),
                Telefono = lector.GetString(16),
                Activo = lector.GetInt32(17) == 1
            };

            return new Prestamo
            {
                Id = lector.GetString(0),
                LibroPrestado = libro,
                UsuarioPrestatario = usuario,
                FechaPrestamo = LeerFecha(lector.GetString(3)),
                FechaLimite = LeerFecha(lector.GetString(4)),
                FechaDevolucion = lector.IsDBNull(5) ? null : LeerFecha(lector.GetString(5)),
                Estado = Enum.TryParse(lector.GetString(6), true, out EstadoPrestamo estado)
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
