using System;
using Microsoft.Data.Sqlite;

namespace biblioteca.Services
{
    /// <summary>
    /// Traduce las restricciones SQLite (SQLITE_CONSTRAINT, código 19) a mensajes
    /// comprensibles sin ocultar el mensaje técnico original.
    /// </summary>
    internal static class ErrorSqlite
    {
        public static string Describir(SqliteException ex)
        {
            string original = ex.Message;

            if (original.Contains("libros.isbn", StringComparison.OrdinalIgnoreCase))
            {
                return $"Ya existe un libro con ese ISBN. Detalle SQLite: {original}";
            }

            if (original.Contains("usuarios.documento", StringComparison.OrdinalIgnoreCase))
            {
                return $"Ya existe un usuario con ese documento. Detalle SQLite: {original}";
            }

            if (original.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase))
            {
                return $"La operación afecta registros relacionados (clave foránea). Detalle SQLite: {original}";
            }

            return $"Operación rechazada por una restricción de SQLite (código {ex.SqliteErrorCode}). Detalle: {original}";
        }
    }
}
