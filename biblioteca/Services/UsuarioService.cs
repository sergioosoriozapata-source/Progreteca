using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using biblioteca.Models;
using biblioteca.Repositories;

namespace biblioteca.Services
{
    /// <summary>
    /// Reglas de negocio de usuarios. Cada consulta se resuelve contra SQLite;
    /// no se conserva ninguna colección en memoria.
    /// </summary>
    public class UsuarioService
    {
        private readonly IUsuarioRepository _repositorio;

        public UsuarioService(IUsuarioRepository repositorio)
        {
            _repositorio = repositorio
                ?? throw new ArgumentNullException(nameof(repositorio));
        }

        // KPIs resueltos con COUNT(*) y ExecuteScalar en SQLite.
        public int Total => _repositorio.Contar();
        public int TotalActivos => _repositorio.ContarActivos();
        public int TotalInactivos => _repositorio.ContarInactivos();

        public (bool exito, string mensaje, Usuario? usuario) Registrar(
            string nombre,
            string apellido,
            string documento,
            string telefono)
        {
            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(apellido))
            {
                return (false, "Nombre y apellido son obligatorios.", null);
            }

            if (string.IsNullOrWhiteSpace(documento))
            {
                return (false, "El documento es obligatorio.", null);
            }

            if (_repositorio.ObtenerPorDocumento(documento) is not null)
            {
                return (false, $"Ya existe un usuario con el documento {documento.Trim()}.", null);
            }

            Usuario usuario = new Usuario
            {
                Nombre = nombre.Trim(),
                Apellido = apellido.Trim(),
                Documento = documento.Trim(),
                Telefono = telefono.Trim(),
                Activo = true
            };

            try
            {
                usuario.Id = _repositorio.Crear(usuario);
                return (true, $"Usuario registrado con ID {usuario.Id}.", usuario);
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return (false, ErrorSqlite.Describir(ex), null);
            }
        }

        public Usuario? ObtenerPorId(string id)
        {
            return string.IsNullOrWhiteSpace(id)
                ? null
                : _repositorio.ObtenerPorId(id.Trim());
        }

        public Usuario? ObtenerPorDocumento(string documento)
        {
            return string.IsNullOrWhiteSpace(documento)
                ? null
                : _repositorio.ObtenerPorDocumento(documento.Trim());
        }

        public Usuario? ObtenerPorIdODocumento(string valor)
        {
            return ObtenerPorId(valor) ?? ObtenerPorDocumento(valor);
        }

        public IReadOnlyList<Usuario> ObtenerTodos()
        {
            return _repositorio.ObtenerTodos();
        }

        /// <summary>Listado ordenado por nombre con ORDER BY en SQLite (4.2).</summary>
        public IReadOnlyList<Usuario> ObtenerOrdenadosPorNombre()
        {
            return _repositorio.ObtenerOrdenadosPorNombre();
        }

        public List<Usuario> OrdenarPorNombre(IEnumerable<Usuario> usuarios)
        {
            return usuarios
                .OrderBy(u => u.Nombre, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(u => u.Apellido, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
        }

        /// <summary>Busca por nombre, apellido, documento o Id con SQL parametrizado.</summary>
        public IReadOnlyList<Usuario> Buscar(string criterio)
        {
            return _repositorio.Buscar(criterio);
        }

        /// <summary>Filtra por estado activo/inactivo directamente en SQLite.</summary>
        public IReadOnlyList<Usuario> BuscarPorEstado(bool activo)
        {
            return _repositorio.BuscarPorEstado(activo);
        }

        public (bool exito, string mensaje) ActualizarNombre(
            string id,
            string nuevoNombre,
            string nuevoApellido)
        {
            Usuario? usuario = ObtenerPorId(id);
            if (usuario is null)
            {
                return (false, "No existe un usuario con ese ID.");
            }

            if (string.IsNullOrWhiteSpace(nuevoNombre))
            {
                return (false, "El nombre no puede estar vacío.");
            }

            usuario.Nombre = nuevoNombre.Trim();
            if (!string.IsNullOrWhiteSpace(nuevoApellido))
            {
                usuario.Apellido = nuevoApellido.Trim();
            }

            return GuardarCambios(usuario, $"Nombre actualizado a '{usuario.Nombre} {usuario.Apellido}'.");
        }

        public (bool exito, string mensaje) ActualizarContacto(string id, string nuevoTelefono)
        {
            Usuario? usuario = ObtenerPorId(id);
            if (usuario is null)
            {
                return (false, "No existe un usuario con ese ID.");
            }

            if (string.IsNullOrWhiteSpace(nuevoTelefono))
            {
                return (false, "El teléfono no puede estar vacío.");
            }

            usuario.Telefono = nuevoTelefono.Trim();
            return GuardarCambios(usuario, $"Contacto actualizado a '{usuario.Telefono}'.");
        }

        public (bool exito, string mensaje) CambiarEstado(string id)
        {
            Usuario? usuario = ObtenerPorId(id);
            if (usuario is null)
            {
                return (false, "No existe un usuario con ese ID.");
            }

            usuario.Activo = !usuario.Activo;
            string estado = usuario.Activo ? "ACTIVO" : "INACTIVO";
            return GuardarCambios(
                usuario,
                $"El usuario {usuario.Nombre} {usuario.Apellido} ahora está {estado}.");
        }

        public (bool exito, string mensaje) Eliminar(string id)
        {
            Usuario? usuario = ObtenerPorId(id);
            if (usuario is null)
            {
                return (false, "No existe un usuario con ese ID.");
            }

            try
            {
                return _repositorio.Eliminar(usuario.Id)
                    ? (true, $"Usuario '{usuario.Nombre} {usuario.Apellido}' eliminado correctamente.")
                    : (false, "No se pudo eliminar el usuario porque ya no existe.");
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return (false, ErrorSqlite.Describir(ex));
            }
        }

        public void Limpiar()
        {
            _repositorio.Limpiar();
        }

        private (bool exito, string mensaje) GuardarCambios(Usuario usuario, string mensajeExito)
        {
            try
            {
                return _repositorio.Actualizar(usuario)
                    ? (true, mensajeExito)
                    : (false, "No se encontró el registro para actualizar.");
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                return (false, ErrorSqlite.Describir(ex));
            }
        }
    }
}
