using System;

namespace biblioteca.Models
{
    public class Prestamo
    {
        /// <summary>Plazo estándar de un préstamo en días.</summary>
        public const int PlazoDias = 14;

        public string Id { get; set; } = string.Empty;
        public Libro LibroPrestado { get; set; } = new Libro();
        public Usuario UsuarioPrestatario { get; set; } = new Usuario();
        public DateTime FechaPrestamo { get; set; } = DateTime.Now;
        public DateTime? FechaDevolucion { get; set; } = null;
        public EstadoPrestamo Estado { get; set; } = EstadoPrestamo.Activo;

        /// <summary>Fecha límite calculada: fecha de préstamo + plazo estándar.</summary>
        public DateTime FechaVencimiento => FechaPrestamo.AddDays(PlazoDias);

        // Constructor vacío
        public Prestamo()
        {
            FechaPrestamo = DateTime.Now;
            FechaDevolucion = null;
            Estado = EstadoPrestamo.Activo;
        }

        // Constructor completo
        public Prestamo(string id, Libro libro, Usuario usuario, DateTime fechaPrestamo)
        {
            Id = id;
            LibroPrestado = libro;
            UsuarioPrestatario = usuario;
            FechaPrestamo = fechaPrestamo;
            FechaDevolucion = null;
            Estado = EstadoPrestamo.Activo;
        }

        /// <summary>
        /// Clasificación efectiva: Devuelto si tiene fecha de devolución;
        /// Vencido si sigue activo y superó el plazo; en otro caso Activo.
        /// No modifica el estado almacenado.
        /// </summary>
        public EstadoPrestamo EstadoEfectivo()
        {
            if (Estado == EstadoPrestamo.Devuelto || FechaDevolucion.HasValue)
            {
                return EstadoPrestamo.Devuelto;
            }

            if (Estado == EstadoPrestamo.Vencido)
            {
                return EstadoPrestamo.Vencido;
            }

            return DiasTranscurridos() > PlazoDias
                ? EstadoPrestamo.Vencido
                : EstadoPrestamo.Activo;
        }

        public bool EstaVencido()
        {
            return EstadoEfectivo() == EstadoPrestamo.Vencido;
        }

        public int DiasTranscurridos()
        {
            DateTime fechaFinal = FechaDevolucion ?? DateTime.Now;
            return (fechaFinal - FechaPrestamo).Days;
        }

        public string ResumenCorto()
        {
            return $"Préstamo [{Id}] - Libro: {LibroPrestado.Titulo} | Usuario: {UsuarioPrestatario.Nombre} | Estado: {EstadoEfectivo()}";
        }

        public string DetalleCompleto()
        {
            string devueltoStr = FechaDevolucion.HasValue ? FechaDevolucion.Value.ToString("dd/MM/yyyy") : "Pendiente de devolución";
            return $"Préstamo ID: {Id}\nLibro: {LibroPrestado.ToString()}\nUsuario: {UsuarioPrestatario.ToString()}\nFecha Préstamo: {FechaPrestamo:dd/MM/yyyy}\nFecha Vencimiento: {FechaVencimiento:dd/MM/yyyy}\nFecha Devolución: {devueltoStr}\nEstado efectivo: {EstadoEfectivo()}\nDías transcurridos: {DiasTranscurridos()}\n¿Vencido?: {EstaVencido()}";
        }

        public override string ToString()
        {
            return $"Préstamo {Id} ({Estado}) - {LibroPrestado.Titulo} a {UsuarioPrestatario.Nombre}";
        }
    }
}
