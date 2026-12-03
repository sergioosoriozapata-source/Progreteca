using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;
using biblioteca.Data;
using biblioteca.Exceptions;
using biblioteca.Models;
using biblioteca.Repositories;
using biblioteca.Services;

class Program
{
    // ==========================================
    // CAPA DE SERVICIOS + PERSISTENCIA (EV08 / EV10)
    // ==========================================
    static LibroService libroService = null!;
    static UsuarioService usuarioService = null!;
    static PrestamoService prestamoService = null!;
    static Database? database;
    static LibroRepository? libroRepository;
    static UsuarioRepository? usuarioRepository;
    static PrestamoRepository? prestamoRepository;

    static int Main(string[] args)
    {
        try
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            InicializarPersistencia();
            CargarDatosIniciales();

            // Modo no interactivo para demostraciones y verificaciones.
            if (args.Any(a => a.Equals("--demo", StringComparison.OrdinalIgnoreCase)))
            {
                RecorridoDemostracion(false);
                return 0;
            }

            ShowMainMenu();
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine();
            Console.WriteLine("ERROR CONTROLADO: la aplicación no se cerró de forma abrupta.");
            Console.WriteLine($"Detalle: {ex.Message}");
            return 1;
        }
    }

    /// <summary>Crea la base SQLite y conecta los repositorios con los servicios.</summary>
    static void InicializarPersistencia()
    {
        database = new Database();
        database.Initialize();

        LibroRepository libroRepo = new LibroRepository(database);
        UsuarioRepository usuarioRepo = new UsuarioRepository(database);
        PrestamoRepository prestamoRepo = new PrestamoRepository(database);

        libroRepository = libroRepo;
        usuarioRepository = usuarioRepo;
        prestamoRepository = prestamoRepo;

        libroService = new LibroService(libroRepo);
        usuarioService = new UsuarioService(usuarioRepo);
        prestamoService = new PrestamoService(libroService, usuarioService, prestamoRepo);
    }

    // ==========================================
    // DATOS INICIALES DE PRUEBA
    // ==========================================
    static void CargarDatosIniciales()
    {
        // Los servicios consultan SQLite; la siembra solo ocurre si todo está vacío.
        if (libroService.Total > 0 || usuarioService.Total > 0 || prestamoService.Total > 0)
        {
            return;
        }

        SembrarDatos();
    }

    static void SembrarDatos()
    {
        Libro libro1 = CrearLibroDemo("978-84-376-0494-7", "Cien años de soledad", "Gabriel García Márquez", "Realismo mágico", 1967);
        Libro libro2 = CrearLibroDemo("978-958-30-0000-1", "La vorágine", "José Eustasio Rivera", "Novela de la selva", 1924);
        Libro libro3 = CrearLibroDemo("978-958-30-0001-8", "María", "Jorge Isaacs", "Romanticismo", 1867);
        CrearLibroDemo("978-958-42-0000-2", "El olvido que seremos", "Héctor Abad Faciolince", "Memoria", 2006);
        CrearLibroDemo("978-958-42-0001-9", "Satanás", "Mario Mendoza", "Novela negra", 2002);

        Usuario usuario1 = CrearUsuarioDemo("Carlos", "Gómez", "1039485721", "3001234567");
        Usuario usuario2 = CrearUsuarioDemo("María", "López", "1012938475", "3109876543");
        CrearUsuarioDemo("Juan", "Ramírez", "1002345678", "3123456789");

        DateTime ahora = DateTime.Now;

        // 1 activo (dentro del plazo), 1 vencido (fecha límite superada) y 1 devuelto.
        prestamoService.Agregar(new Prestamo
        {
            LibroPrestado = libro1,
            UsuarioPrestatario = usuario1,
            FechaPrestamo = ahora.AddDays(-5),
            FechaLimite = ahora.AddDays(-5 + Prestamo.PlazoDias),
            Estado = EstadoPrestamo.Activo
        });

        prestamoService.Agregar(new Prestamo
        {
            LibroPrestado = libro2,
            UsuarioPrestatario = usuario2,
            FechaPrestamo = ahora.AddDays(-30),
            FechaLimite = ahora.AddDays(-30 + Prestamo.PlazoDias),
            Estado = EstadoPrestamo.Vencido
        });

        prestamoService.Agregar(new Prestamo
        {
            LibroPrestado = libro3,
            UsuarioPrestatario = usuario1,
            FechaPrestamo = ahora.AddDays(-40),
            FechaLimite = ahora.AddDays(-40 + Prestamo.PlazoDias),
            FechaDevolucion = ahora.AddDays(-10),
            Estado = EstadoPrestamo.Devuelto
        });
    }

    static Libro CrearLibroDemo(string isbn, string titulo, string autor, string categoria, int anio)
    {
        (bool exito, string mensaje, Libro? libro) = libroService.Registrar(isbn, titulo, autor, categoria, anio);

        if (!exito || libro is null)
        {
            throw new InvalidOperationException($"No se pudo sembrar el libro '{titulo}': {mensaje}");
        }

        return libro;
    }

    static Usuario CrearUsuarioDemo(string nombre, string apellido, string documento, string telefono)
    {
        (bool exito, string mensaje, Usuario? usuario) =
            usuarioService.Registrar(nombre, apellido, documento, telefono);

        if (!exito || usuario is null)
        {
            throw new InvalidOperationException($"No se pudo sembrar el usuario '{nombre}': {mensaje}");
        }

        return usuario;
    }

    // ==========================================
    // UTILIDADES DE CONSOLA
    // ==========================================
    static void LimpiarPantalla()
    {
        try
        {
            Console.Clear();
        }
        catch (IOException)
        {
            // Sin consola interactiva (salida redirigida): se continúa sin limpiar.
        }
        catch (InvalidOperationException)
        {
            // Sin consola interactiva: se continúa sin limpiar.
        }
    }

    static void EsperarTecla()
    {
        try
        {
            Console.ReadKey();
        }
        catch (IOException)
        {
            Console.ReadLine();
        }
        catch (InvalidOperationException)
        {
            Console.ReadLine();
        }
    }

    static void Titulo(string texto)
    {
        LimpiarPantalla();
        Console.WriteLine($"--- {texto} ---");
    }

    static string LeerTexto(string etiqueta, bool obligatorio = true)
    {
        while (true)
        {
            Console.Write(etiqueta);
            string valor = (Console.ReadLine() ?? string.Empty).Trim();

            if (!obligatorio || valor.Length > 0)
            {
                return valor;
            }

            Console.WriteLine("Este dato es obligatorio. Intente de nuevo.");
        }
    }

    static int LeerEntero(string etiqueta)
    {
        while (true)
        {
            Console.Write(etiqueta);
            if (int.TryParse(Console.ReadLine(), out int valor))
            {
                return valor;
            }

            Console.WriteLine("Valor inválido. Ingrese un número entero.");
        }
    }

    static void Pausa()
    {
        Console.WriteLine("\nPresione cualquier tecla para continuar...");
        EsperarTecla();
    }

    static void MostrarResultado(bool exito, string mensaje)
    {
        Console.WriteLine();
        Console.WriteLine(exito ? $"OK: {mensaje}" : $"ERROR: {mensaje}");
    }

    // ==========================================
    // MENÚ PRINCIPAL (ShowMainMenu)
    // ==========================================
    static void ShowMainMenu()
    {
        bool salir = false;
        while (!salir)
        {
            LimpiarPantalla();
            Console.WriteLine("=== SISTEMA BIBLIOTECA - MENÚ PRINCIPAL ===");
            Console.WriteLine($"Libros: {libroService.Total} | Usuarios: {usuarioService.Total} | Préstamos: {prestamoService.Total}");
            Console.WriteLine("1. Libros");
            Console.WriteLine("2. Usuarios");
            Console.WriteLine("3. Préstamos");
            Console.WriteLine("4. Búsquedas, reportes y demostraciones");
            Console.WriteLine("5. Persistencia SQLite (verificar / reiniciar)");
            Console.WriteLine("6. Pruebas de Modelos (EV07 POO)");
            Console.WriteLine("7. Salir");
            Console.Write("Seleccione una opción: ");

            string? input = Console.ReadLine();
            if (input is null)
            {
                // Entrada cerrada (salida redirigida): se finaliza el programa.
                break;
            }

            if (int.TryParse(input, out int opcion))
            {
                switch (opcion)
                {
                    case 1: ShowBooksMenu(); break;
                    case 2: ShowUsersMenu(); break;
                    case 3: ShowLoansMenu(); break;
                    case 4: ShowSearchReportsMenu(); break;
                    case 5: ShowPersistenceMenu(); break;
                    case 6: MostrarObjetosPruebaEV07(); break;
                    case 7: salir = ConfirmExitAndSave(); break;
                    default:
                        Console.WriteLine("\nOpción no válida. Presione cualquier tecla para continuar.");
                        EsperarTecla();
                        break;
                }
            }
            else
            {
                Console.WriteLine("\nEntrada inválida. Por favor, ingrese un número. Presione cualquier tecla para continuar.");
                EsperarTecla();
            }
        }
    }

    // ==========================================
    // 1. MENÚ LIBROS (ShowBooksMenu)
    // ==========================================
    static void ShowBooksMenu()
    {
        bool volver = false;
        while (!volver)
        {
            Titulo("GESTIÓN DE LIBROS");
            Console.WriteLine("1. Registrar libro");
            Console.WriteLine("2. Listar libros");
            Console.WriteLine("3. Ver detalle (por ID/ISBN)");
            Console.WriteLine("4. Actualizar libro");
            Console.WriteLine("5. Eliminar libro");
            Console.WriteLine("6. Volver al menú principal");
            Console.Write("Seleccione una opción: ");

            string? input = Console.ReadLine();
            if (int.TryParse(input, out int opcion))
            {
                switch (opcion)
                {
                    case 1: RegisterBook(); break;
                    case 2: ListBooksMenu(); break;
                    case 3: ViewBookDetail(); break;
                    case 4: UpdateBookMenu(); break;
                    case 5: DeleteBook(); break;
                    case 6: volver = true; break;
                    default:
                        Console.WriteLine("\nOpción no válida. Presione cualquier tecla.");
                        EsperarTecla();
                        break;
                }
            }
        }
    }

    static void RegisterBook()
    {
        Titulo("1.1 REGISTRAR LIBRO");
        string isbn = LeerTexto("ISBN: ");
        string titulo = LeerTexto("Título: ");
        string autor = LeerTexto("Autor: ");
        string categoria = LeerTexto("Categoría: ");
        int anio = LeerEntero("Año: ");

        (bool exito, string mensaje, Libro? libro) =
            libroService.Registrar(isbn, titulo, autor, categoria, anio);
        MostrarResultado(exito, mensaje);

        if (exito && libro is not null)
        {
            Console.WriteLine(libro.DetalleCompleto());
        }

        Pausa();
    }

    static void ListBooksMenu()
    {
        bool volver = false;
        while (!volver)
        {
            Titulo("1.2 LISTAR LIBROS");
            Console.WriteLine("1. Listar todos");
            Console.WriteLine("2. Listar disponibles");
            Console.WriteLine("3. Listar prestados");
            Console.WriteLine("4. Ordenar por título");
            Console.WriteLine("5. Ordenar por año");
            Console.WriteLine("6. Volver");
            Console.Write("Seleccione una opción: ");

            string? input = Console.ReadLine();
            if (int.TryParse(input, out int opcion))
            {
                switch (opcion)
                {
                    case 1: ListBooksAll(); break;
                    case 2: ListBooksAvailable(); break;
                    case 3: ListBooksBorrowed(); break;
                    case 4: ListBooksSortedByTitle(); break;
                    case 5: ListBooksSortedByYear(); break;
                    case 6: volver = true; break;
                    default:
                        Console.WriteLine("\nOpción no válida.");
                        EsperarTecla();
                        break;
                }
            }
        }
    }

    static void ListBooksAll()
    {
        Console.WriteLine();
        ImprimirLibros(libroService.ObtenerTodos(), "No hay libros registrados.", "Total");
        Pausa();
    }

    static void ListBooksAvailable()
    {
        Console.WriteLine();
        ImprimirLibros(libroService.ObtenerDisponibles(), "No hay libros disponibles.", "Disponibles");
        Pausa();
    }

    static void ListBooksBorrowed()
    {
        Console.WriteLine();
        ImprimirLibros(libroService.ObtenerPrestados(), "No hay libros prestados.", "Prestados");
        Pausa();
    }

    /// <summary>4.1 - Listado ordenado alfabéticamente por título.</summary>
    static void ListBooksSortedByTitle()
    {
        Console.WriteLine();
        Console.WriteLine("Orden aplicado: título (A-Z)\n");
        ImprimirLibros(libroService.ObtenerOrdenadosPorTitulo(), "No hay libros registrados.", "Total");
        Pausa();
    }

    /// <summary>4.1 - Listado ordenado ascendentemente por año de publicación.</summary>
    static void ListBooksSortedByYear()
    {
        Console.WriteLine();
        Console.WriteLine("Orden aplicado: año (menor a mayor)\n");
        ImprimirLibros(libroService.ObtenerOrdenadosPorAnio(), "No hay libros registrados.", "Total");
        Pausa();
    }

    static void ImprimirLibros(IReadOnlyList<Libro> libros, string mensajeVacio, string etiquetaTotal)
    {
        if (libros.Count == 0)
        {
            Console.WriteLine(mensajeVacio);
        }
        else
        {
            foreach (Libro libro in libros)
            {
                Console.WriteLine(libro.ResumenCorto());
            }
        }

        Console.WriteLine($"\n{etiquetaTotal}: {libros.Count}");
    }

    static void ViewBookDetail()
    {
        Titulo("1.3 VER DETALLE DE LIBRO");
        string id = LeerTexto("Ingrese el ID/ISBN del libro: ");

        Libro? libro = libroService.ObtenerPorIdOIsbn(id);
        Console.WriteLine();

        if (libro is null)
        {
            Console.WriteLine("No se encontró un libro con ese ID/ISBN.");
        }
        else
        {
            Console.WriteLine(libro.DetalleCompleto());
        }

        Pausa();
    }

    static void UpdateBookMenu()
    {
        bool volver = false;
        while (!volver)
        {
            Titulo("1.4 ACTUALIZAR LIBRO");
            Console.WriteLine("1. Editar título");
            Console.WriteLine("2. Editar autor");
            Console.WriteLine("3. Editar año / categoría");
            Console.WriteLine("4. Volver");
            Console.Write("Seleccione una opción: ");

            string? input = Console.ReadLine();
            if (int.TryParse(input, out int opcion))
            {
                switch (opcion)
                {
                    case 1: EditBookTitle(); break;
                    case 2: EditBookAuthor(); break;
                    case 3: EditBookYearCategory(); break;
                    case 4: volver = true; break;
                    default:
                        Console.WriteLine("\nOpción no válida.");
                        EsperarTecla();
                        break;
                }
            }
        }
    }

    static void EditBookTitle()
    {
        Titulo("1.4.1 EDITAR TÍTULO");
        string id = LeerTexto("ID/ISBN del libro: ");
        string nuevoTitulo = LeerTexto("Nuevo título: ");

        (bool exito, string mensaje) = libroService.ActualizarTitulo(id, nuevoTitulo);
        MostrarResultado(exito, mensaje);
        Pausa();
    }

    static void EditBookAuthor()
    {
        Titulo("1.4.2 EDITAR AUTOR");
        string id = LeerTexto("ID/ISBN del libro: ");
        string nuevoAutor = LeerTexto("Nuevo autor: ");

        (bool exito, string mensaje) = libroService.ActualizarAutor(id, nuevoAutor);
        MostrarResultado(exito, mensaje);
        Pausa();
    }

    static void EditBookYearCategory()
    {
        Titulo("1.4.3 EDITAR AÑO / CATEGORÍA");
        string id = LeerTexto("ID/ISBN del libro: ");
        int nuevoAnio = LeerEntero("Nuevo año: ");
        string nuevaCategoria = LeerTexto("Nueva categoría: ");

        (bool exito, string mensaje) = libroService.ActualizarAnioCategoria(id, nuevoAnio, nuevaCategoria);
        MostrarResultado(exito, mensaje);
        Pausa();
    }

    static void DeleteBook()
    {
        Titulo("1.5 ELIMINAR LIBRO");
        string id = LeerTexto("ID/ISBN del libro a eliminar: ");

        (bool exito, string mensaje) = libroService.Eliminar(id);
        MostrarResultado(exito, mensaje);
        Pausa();
    }

    // ==========================================
    // 2. MENÚ USUARIOS (ShowUsersMenu)
    // ==========================================
    static void ShowUsersMenu()
    {
        bool volver = false;
        while (!volver)
        {
            Titulo("GESTIÓN DE USUARIOS");
            Console.WriteLine("1. Registrar usuario");
            Console.WriteLine("2. Listar usuarios");
            Console.WriteLine("3. Listar usuarios ordenados por nombre");
            Console.WriteLine("4. Ver detalle (por ID/documento)");
            Console.WriteLine("5. Actualizar usuario");
            Console.WriteLine("6. Eliminar usuario");
            Console.WriteLine("7. Volver al menú principal");
            Console.Write("Seleccione una opción: ");

            string? input = Console.ReadLine();
            if (int.TryParse(input, out int opcion))
            {
                switch (opcion)
                {
                    case 1: RegisterUser(); break;
                    case 2: ListUsers(); break;
                    case 3: ListUsersSortedByName(); break;
                    case 4: ViewUserDetail(); break;
                    case 5: UpdateUserMenu(); break;
                    case 6: DeleteUser(); break;
                    case 7: volver = true; break;
                    default:
                        Console.WriteLine("\nOpción no válida.");
                        EsperarTecla();
                        break;
                }
            }
        }
    }

    static void RegisterUser()
    {
        Titulo("2.1 REGISTRAR USUARIO");
        string nombre = LeerTexto("Nombre: ");
        string apellido = LeerTexto("Apellido: ");
        string documento = LeerTexto("Documento: ");
        string telefono = LeerTexto("Teléfono: ", false);

        (bool exito, string mensaje, Usuario? usuario) = usuarioService.Registrar(nombre, apellido, documento, telefono);
        MostrarResultado(exito, mensaje);

        if (exito && usuario is not null)
        {
            Console.WriteLine(usuario.DetalleCompleto());
        }

        Pausa();
    }

    static void ListUsers()
    {
        Titulo("2.2 LISTAR USUARIOS");
        IReadOnlyList<Usuario> usuarios = usuarioService.ObtenerTodos();

        if (usuarios.Count == 0)
        {
            Console.WriteLine("No hay usuarios registrados.");
        }
        else
        {
            foreach (Usuario usuario in usuarios)
            {
                Console.WriteLine(usuario.ResumenCorto());
            }
        }

        Console.WriteLine($"\nTotal: {usuarios.Count} (Activos: {usuarioService.TotalActivos} | Inactivos: {usuarioService.TotalInactivos})");
        Pausa();
    }

    /// <summary>4.2 - Listado de usuarios ordenado por nombre y apellido.</summary>
    static void ListUsersSortedByName()
    {
        Titulo("2.3 LISTAR USUARIOS ORDENADOS POR NOMBRE");
        IReadOnlyList<Usuario> usuarios = usuarioService.ObtenerOrdenadosPorNombre();

        Console.WriteLine("Orden aplicado: nombre completo (A-Z)\n");

        if (usuarios.Count == 0)
        {
            Console.WriteLine("No hay usuarios registrados.");
        }
        else
        {
            foreach (Usuario usuario in usuarios)
            {
                Console.WriteLine(usuario.ResumenCorto());
            }
        }

        Console.WriteLine($"\nTotal: {usuarios.Count}");
        Pausa();
    }

    static void ViewUserDetail()
    {
        Titulo("2.3 VER DETALLE DE USUARIO");
        string valor = LeerTexto("ID o documento del usuario: ");

        Usuario? usuario = usuarioService.ObtenerPorIdODocumento(valor);
        Console.WriteLine();

        if (usuario is null)
        {
            Console.WriteLine("No se encontró un usuario con ese ID o documento.");
        }
        else
        {
            Console.WriteLine(usuario.DetalleCompleto());
            IReadOnlyList<Prestamo> prestamos = prestamoService.ObtenerPorUsuario(usuario.Id);
            Console.WriteLine($"Préstamos asociados: {prestamos.Count}");
        }

        Pausa();
    }

    static void UpdateUserMenu()
    {
        bool volver = false;
        while (!volver)
        {
            Titulo("2.4 ACTUALIZAR USUARIO");
            Console.WriteLine("1. Editar nombre");
            Console.WriteLine("2. Editar contacto");
            Console.WriteLine("3. Activar / desactivar usuario");
            Console.WriteLine("4. Volver");
            Console.Write("Seleccione una opción: ");

            string? input = Console.ReadLine();
            if (int.TryParse(input, out int opcion))
            {
                switch (opcion)
                {
                    case 1: EditUserName(); break;
                    case 2: EditUserContact(); break;
                    case 3: ToggleUserActiveStatus(); break;
                    case 4: volver = true; break;
                    default:
                        Console.WriteLine("\nOpción no válida.");
                        EsperarTecla();
                        break;
                }
            }
        }
    }

    static void EditUserName()
    {
        Titulo("2.4.1 EDITAR NOMBRE");
        string id = LeerTexto("ID del usuario: ");
        string nombre = LeerTexto("Nuevo nombre: ");
        string apellido = LeerTexto("Nuevo apellido (opcional): ", false);

        (bool exito, string mensaje) = usuarioService.ActualizarNombre(id, nombre, apellido);
        MostrarResultado(exito, mensaje);
        Pausa();
    }

    static void EditUserContact()
    {
        Titulo("2.4.2 EDITAR CONTACTO");
        string id = LeerTexto("ID del usuario: ");
        string telefono = LeerTexto("Nuevo teléfono: ");

        (bool exito, string mensaje) = usuarioService.ActualizarContacto(id, telefono);
        MostrarResultado(exito, mensaje);
        Pausa();
    }

    static void ToggleUserActiveStatus()
    {
        Titulo("2.4.3 ACTIVAR / DESACTIVAR USUARIO");
        string id = LeerTexto("ID del usuario: ");

        (bool exito, string mensaje) = usuarioService.CambiarEstado(id);
        MostrarResultado(exito, mensaje);
        Pausa();
    }

    static void DeleteUser()
    {
        Titulo("2.5 ELIMINAR USUARIO");
        string id = LeerTexto("ID del usuario a eliminar: ");

        Usuario? usuario = usuarioService.ObtenerPorId(id);
        if (usuario is null)
        {
            MostrarResultado(false, "No existe un usuario con ese ID.");
            Pausa();
            return;
        }

        int activos = prestamoService.ObtenerPorUsuario(usuario.Id)
            .Count(p => p.Estado == EstadoPrestamo.Activo);

        if (activos > 0)
        {
            MostrarResultado(false, $"No se puede eliminar: el usuario tiene {activos} préstamo(s) activo(s).");
            Pausa();
            return;
        }

        (bool exito, string mensaje) = usuarioService.Eliminar(id);
        MostrarResultado(exito, mensaje);
        Pausa();
    }

    // ==========================================
    // 3. MENÚ PRÉSTAMOS (ShowLoansMenu)
    // ==========================================
    static void ShowLoansMenu()
    {
        bool volver = false;
        while (!volver)
        {
            Titulo("GESTIÓN DE PRÉSTAMOS");
            Console.WriteLine("1. Crear préstamo");
            Console.WriteLine("2. Listar préstamos");
            Console.WriteLine("3. Ver detalle de préstamo");
            Console.WriteLine("4. Registrar devolución");
            Console.WriteLine("5. Eliminar préstamo");
            Console.WriteLine("6. Volver al menú principal");
            Console.Write("Seleccione una opción: ");

            string? input = Console.ReadLine();
            if (int.TryParse(input, out int opcion))
            {
                switch (opcion)
                {
                    case 1: CreateLoan(); break;
                    case 2: ListLoansMenu(); break;
                    case 3: ViewLoanDetail(); break;
                    case 4: RegisterReturn(); break;
                    case 5: DeleteLoan(); break;
                    case 6: volver = true; break;
                    default:
                        Console.WriteLine("\nOpción no válida.");
                        EsperarTecla();
                        break;
                }
            }
        }
    }

    static void CreateLoan()
    {
        Titulo("3.1 CREAR PRÉSTAMO");
        Console.WriteLine("Validaciones: usuario activo, libro disponible y máximo 3 préstamos activos.\n");

        string idLibro = LeerTexto("ID/ISBN del libro: ");
        string idUsuario = LeerTexto("ID o documento del usuario: ");

        (bool exito, string mensaje, Prestamo? prestamo) = prestamoService.Crear(idLibro, idUsuario);
        MostrarResultado(exito, mensaje);

        if (exito && prestamo is not null)
        {
            Console.WriteLine(prestamo.DetalleCompleto());
        }

        Pausa();
    }

    static void ListLoansMenu()
    {
        bool volver = false;
        while (!volver)
        {
            Titulo("3.2 LISTAR PRÉSTAMOS");
            Console.WriteLine("1. Todos (clasificación efectiva)");
            Console.WriteLine("2. Activos");
            Console.WriteLine("3. Vencidos");
            Console.WriteLine("4. Cerrados (devueltos)");
            Console.WriteLine("5. Ordenados por fecha de vencimiento");
            Console.WriteLine("6. Volver");
            Console.Write("Seleccione una opción: ");

            string? input = Console.ReadLine();
            if (int.TryParse(input, out int opcion))
            {
                switch (opcion)
                {
                    case 1: ListLoansAll(); break;
                    case 2: ListLoansActive(); break;
                    case 3: ListLoansOverdue(); break;
                    case 4: ListLoansClosed(); break;
                    case 5: ListLoansSortedByDueDate(); break;
                    case 6: volver = true; break;
                    default:
                        Console.WriteLine("\nOpción no válida.");
                        EsperarTecla();
                        break;
                }
            }
        }
    }

    static void ListLoansAll()
    {
        Console.WriteLine();
        Console.WriteLine($"Clasificación efectiva -> Activos: {prestamoService.TotalActivos} | Vencidos: {prestamoService.TotalVencidos} | Devueltos: {prestamoService.TotalCerrados}\n");
        MostrarListaPrestamos(prestamoService.ObtenerTodos());
        Pausa();
    }

    static void ListLoansActive()
    {
        Console.WriteLine();
        Console.WriteLine("Clasificación aplicada: ACTIVO (vigente y sin devolver)\n");
        MostrarListaPrestamos(prestamoService.ObtenerActivos());
        Pausa();
    }

    /// <summary>4.3 - Clasificación efectiva: préstamos activos que superaron el plazo.</summary>
    static void ListLoansOverdue()
    {
        Console.WriteLine();
        Console.WriteLine("Clasificación aplicada: VENCIDO (sin devolver y con más de 14 días)\n");
        MostrarListaPrestamos(prestamoService.ObtenerVencidos());
        Pausa();
    }

    static void ListLoansClosed()
    {
        Console.WriteLine();
        Console.WriteLine("Clasificación aplicada: DEVUELTO (con fecha de devolución)\n");
        MostrarListaPrestamos(prestamoService.ObtenerCerrados());
        Pausa();
    }

    /// <summary>4.3 - Ordena los préstamos por la fecha de vencimiento derivada.</summary>
    static void ListLoansSortedByDueDate()
    {
        Console.WriteLine();
        Console.WriteLine("Orden aplicado: fecha de vencimiento (préstamo + 14 días), de menor a mayor\n");
        MostrarListaPrestamos(prestamoService.ObtenerOrdenadosPorFechaVencimiento());
        Pausa();
    }

    static void MostrarListaPrestamos(IReadOnlyList<Prestamo> prestamos)
    {
        if (prestamos.Count == 0)
        {
            Console.WriteLine("No hay préstamos para mostrar.");
            return;
        }

        foreach (Prestamo prestamo in prestamos)
        {
            string estado = prestamo.EstadoEfectivo().ToString().ToUpper();
            Console.WriteLine($"[{estado}] {prestamo.ResumenCorto()} | Vence: {prestamo.FechaVencimiento:dd/MM/yyyy}");
        }

        Console.WriteLine($"\nTotal: {prestamos.Count}");
    }

    static void ViewLoanDetail()
    {
        Titulo("3.3 VER DETALLE DE PRÉSTAMO");
        string id = LeerTexto("ID del préstamo: ");

        Prestamo? prestamo = prestamoService.ObtenerPorId(id);
        Console.WriteLine();

        if (prestamo is null)
        {
            Console.WriteLine("No se encontró un préstamo con ese ID.");
        }
        else
        {
            Console.WriteLine(prestamo.DetalleCompleto());
            Console.WriteLine($"Plazo: {PrestamoService.DiasPlazo} días | Vence: {prestamo.FechaVencimiento:dd/MM/yyyy} | Clasificación: {prestamo.EstadoEfectivo()}");
        }

        Pausa();
    }

    static void RegisterReturn()
    {
        Titulo("3.4 REGISTRAR DEVOLUCIÓN");
        string id = LeerTexto("ID del préstamo a devolver: ");

        (bool exito, string mensaje) = prestamoService.RegistrarDevolucion(id);
        MostrarResultado(exito, mensaje);
        Pausa();
    }

    static void DeleteLoan()
    {
        Titulo("3.5 ELIMINAR PRÉSTAMO");
        string id = LeerTexto("ID del préstamo a eliminar: ");

        (bool exito, string mensaje) = prestamoService.Eliminar(id);
        MostrarResultado(exito, mensaje);
        Pausa();
    }

    // ==========================================
    // 4. BÚSQUEDAS Y REPORTES (ShowSearchReportsMenu)
    // ==========================================
    static void ShowSearchReportsMenu()
    {
        bool volver = false;
        while (!volver)
        {
            Titulo("BÚSQUEDAS, REPORTES Y DEMOSTRACIONES");
            Console.WriteLine("1. Buscar libro (título / autor / ID / categoría)");
            Console.WriteLine("2. Buscar usuario (nombre / ID / documento)");
            Console.WriteLine("3. Ver reportes");
            Console.WriteLine("4. Estructuras de datos: Array vs List<T>");
            Console.WriteLine("5. Recorrido de demostración (búsquedas, órdenes y estadísticas)");
            Console.WriteLine("6. Volver al menú principal");
            Console.Write("Seleccione una opción: ");

            string? input = Console.ReadLine();
            if (int.TryParse(input, out int opcion))
            {
                switch (opcion)
                {
                    case 1: SearchBook(); break;
                    case 2: SearchUser(); break;
                    case 3: ReportsMenu(); break;
                    case 4: DemoArrayVsList(); break;
                    case 5: RecorridoDemostracion(); break;
                    case 6: volver = true; break;
                    default:
                        Console.WriteLine("\nOpción no válida.");
                        EsperarTecla();
                        break;
                }
            }
        }
    }

    static void SearchBook()
    {
        Titulo("4.1 BUSCAR LIBRO");
        string criterio = LeerTexto("Título, autor, ID o categoría: ");

        IReadOnlyList<Libro> encontrados = libroService.Buscar(criterio);
        Console.WriteLine();

        if (encontrados.Count == 0)
        {
            Console.WriteLine("No se encontraron libros con ese criterio.");
        }
        else
        {
            foreach (Libro libro in encontrados)
            {
                Console.WriteLine(libro.ResumenCorto());
            }
        }

        Console.WriteLine($"\nCoincidencias: {encontrados.Count}");
        Pausa();
    }

    static void SearchUser()
    {
        Titulo("4.2 BUSCAR USUARIO");
        string criterio = LeerTexto("Nombre, ID o documento: ");

        IReadOnlyList<Usuario> encontrados = usuarioService.Buscar(criterio);
        Console.WriteLine();

        if (encontrados.Count == 0)
        {
            Console.WriteLine("No se encontraron usuarios con ese criterio.");
        }
        else
        {
            foreach (Usuario usuario in encontrados)
            {
                Console.WriteLine(usuario.ResumenCorto());
            }
        }

        Console.WriteLine($"\nCoincidencias: {encontrados.Count}");
        Pausa();
    }

    static void ReportsMenu()
    {
        bool volver = false;
        while (!volver)
        {
            Titulo("4.3 REPORTES");
            Console.WriteLine("1. Reporte por usuario");
            Console.WriteLine("2. Reporte por libro");
            Console.WriteLine("3. Reporte de préstamos vencidos");
            Console.WriteLine("4. Reporte resumen general");
            Console.WriteLine("5. Volver");
            Console.Write("Seleccione una opción: ");

            string? input = Console.ReadLine();
            if (int.TryParse(input, out int opcion))
            {
                switch (opcion)
                {
                    case 1: ReportByUser(); break;
                    case 2: ReportByBook(); break;
                    case 3: ReportOverdue(); break;
                    case 4: ReportSummary(); break;
                    case 5: volver = true; break;
                    default:
                        Console.WriteLine("\nOpción no válida.");
                        EsperarTecla();
                        break;
                }
            }
        }
    }

    static void ReportByUser()
    {
        Titulo("4.3.1 REPORTE POR USUARIO");
        string valor = LeerTexto("ID o documento del usuario: ");

        Usuario? usuario = usuarioService.ObtenerPorIdODocumento(valor);
        if (usuario is null)
        {
            Console.WriteLine("\nNo se encontró el usuario.");
            Pausa();
            return;
        }

        IReadOnlyList<Prestamo> prestamos = prestamoService.ObtenerPorUsuario(usuario.Id);
        Console.WriteLine($"\nUsuario: {usuario.ResumenCorto()}");
        Console.WriteLine($"Préstamos activos: {prestamos.Count(p => p.EstadoEfectivo() == EstadoPrestamo.Activo)}");
        Console.WriteLine($"Préstamos cerrados: {prestamos.Count(p => p.EstadoEfectivo() == EstadoPrestamo.Devuelto)}");
        Console.WriteLine($"Préstamos vencidos: {prestamos.Count(p => p.EstadoEfectivo() == EstadoPrestamo.Vencido)}");

        if (prestamos.Count > 0)
        {
            Console.WriteLine("\nHistorial:");
            foreach (Prestamo prestamo in prestamos)
            {
                Console.WriteLine($"  {prestamo.ResumenCorto()}");
            }
        }

        Pausa();
    }

    static void ReportByBook()
    {
        Titulo("4.3.2 REPORTE POR LIBRO");
        string id = LeerTexto("ID/ISBN del libro: ");

        Libro? libro = libroService.ObtenerPorId(id);
        if (libro is null)
        {
            Console.WriteLine("\nNo se encontró el libro.");
            Pausa();
            return;
        }

        IReadOnlyList<Prestamo> historial = prestamoService.ObtenerPorLibro(libro.Id);
        Console.WriteLine($"\nLibro: {libro.ResumenCorto()}");
        Console.WriteLine($"Estado: {(libro.Disponible ? "DISPONIBLE" : "PRESTADO")}");
        Console.WriteLine($"Historial de préstamos: {historial.Count}");

        foreach (Prestamo prestamo in historial)
        {
            Console.WriteLine($"  {prestamo.ResumenCorto()}");
        }

        Pausa();
    }

    static void ReportOverdue()
    {
        Titulo("4.3.3 REPORTE DE PRÉSTAMOS VENCIDOS");
        IReadOnlyList<Prestamo> vencidos = prestamoService.ObtenerVencidos();

        if (vencidos.Count == 0)
        {
            Console.WriteLine("No hay préstamos vencidos.");
        }
        else
        {
            foreach (Prestamo prestamo in vencidos)
            {
                Console.WriteLine($"{prestamo.ResumenCorto()} | Días: {prestamo.DiasTranscurridos()} | Límite: {PrestamoService.DiasPlazo}");
            }
        }

        Console.WriteLine($"\nTotal vencidos: {vencidos.Count}");
        Pausa();
    }

    static void ReportSummary()
    {
        Titulo("4.3.4 REPORTE RESUMEN GENERAL");
        ImprimirResumenGeneral();
        Pausa();
    }

    /// <summary>
    /// Verificación solicitada: con préstamos de 2 y 6 días el promedio debe ser 4.
    /// Población: préstamos devueltos (cerrados); los activos no tienen duración final.
    /// </summary>
    static void MostrarVerificacionPromedio()
    {
        Prestamo corto = new Prestamo
        {
            Id = "VER-2",
            FechaPrestamo = DateTime.Now.AddDays(-2),
            FechaDevolucion = DateTime.Now,
            Estado = EstadoPrestamo.Devuelto
        };

        Prestamo largo = new Prestamo
        {
            Id = "VER-6",
            FechaPrestamo = DateTime.Now.AddDays(-6),
            FechaDevolucion = DateTime.Now,
            Estado = EstadoPrestamo.Devuelto
        };

        double promedio = PrestamoService.CalcularPromedioDias(new[] { corto, largo });
        Console.WriteLine($"Verificación promedio    : 2 y 6 días -> {promedio:F2} días");
        Console.WriteLine("Población del promedio   : préstamos devueltos (cerrados)");
    }

    // ==========================================
    // DEMOSTRACIONES: ARRAY VS LIST Y RECORRIDO
    // ==========================================
    /// <summary>
    /// Demuestra la diferencia entre un arreglo de tamaño fijo (Length)
    /// y una List&lt;T&gt; de tamaño dinámico (Count). Usa los mismos 2 libros.
    /// </summary>
    static void DemoArrayVsList(bool pausar = true)
    {
        Titulo("ESTRUCTURAS DE DATOS: ARRAY FIJO vs LIST DINÁMICA");

        Libro libroA = new Libro("A001", "978-84-376-0494-7", "Cien años de soledad", "Gabriel García Márquez", "Realismo mágico", 1967);
        Libro libroB = new Libro("A002", "978-958-30-0000-1", "La vorágine", "José Eustasio Rivera", "Novela de la selva", 1924);

        // ARRAY: el tamaño se define al crearlo. Length no cambia con Add/Remove.
        Libro[] arreglo = new Libro[2];
        arreglo[0] = libroA;
        arreglo[1] = libroB;

        Console.WriteLine($"ARRAY FIJO -> Length = {arreglo.Length} (tamaño definido al crear)");
        foreach (Libro libro in arreglo)
        {
            Console.WriteLine($"  [{libro.Id}] {libro.Titulo} | Length del título = {libro.Titulo.Length}");
        }

        // LIST<T>: tamaño dinámico. Count cambia con Add/Remove.
        List<Libro> lista = new List<Libro>();
        Console.WriteLine($"\nLIST<Libro> -> Count inicial = {lista.Count}");

        lista.Add(libroA);
        lista.Add(libroB);
        Console.WriteLine($"Después de Add x2 -> Count = {lista.Count}");
        foreach (Libro libro in lista)
        {
            Console.WriteLine($"  [{libro.Id}] {libro.Titulo} | Length del título = {libro.Titulo.Length}");
        }

        lista.Remove(libroA);
        Console.WriteLine($"Después de Remove(libroA) -> Count = {lista.Count}");

        Console.WriteLine("\nExplicación:");
        Console.WriteLine("- Array: tamaño fijo (Length = 2); no crece ni se reduce.");
        Console.WriteLine("- List<T>: tamaño dinámico (Count); Add/Remove ajustan la colección.");
        Console.WriteLine("- Se usaron exactamente los mismos 2 libros en ambas estructuras.");

        if (pausar)
        {
            Pausa();
        }
    }

    /// <summary>
    /// Recorrido completo sobre los datos de prueba: datos sin orden, búsquedas,
    /// ordenamientos, estadísticas, promedio y comparación Array/List.
    /// </summary>
    static void RecorridoDemostracion(bool pausar = true)
    {
        Titulo("RECORRIDO DE DEMOSTRACIÓN - EV10");

        Console.WriteLine("=== 1. DATOS SIN ORDEN (orden de inserción) ===");
        Console.WriteLine("\nLibros:");
        ImprimirLibros(libroService.ObtenerTodos(), "No hay libros registrados.", "Total libros");
        Console.WriteLine("\nUsuarios:");
        ImprimirUsuarios(usuarioService.ObtenerTodos());
        Console.WriteLine("\nPréstamos:");
        MostrarListaPrestamos(prestamoService.ObtenerTodos());

        Console.WriteLine("\n=== 2. BÚSQUEDAS EN SQLITE ===");
        MostrarBusquedaLibros("978-84-376-0494-7");
        MostrarBusquedaLibros("Cien");
        MostrarBusquedaLibros("García");
        MostrarBusquedaLibros("L002");
        MostrarBusquedaLibrosPorEstado(true);
        MostrarBusquedaUsuarios("María");
        MostrarBusquedaUsuarios("López");
        MostrarBusquedaUsuarios("1012938475");
        MostrarBusquedaUsuariosPorEstado(true);
        MostrarBusquedaPrestamos("La vorágine", null);
        MostrarBusquedaPrestamos(string.Empty, "Vencido");

        Console.WriteLine("\n=== 3. ORDENAMIENTOS ===");
        Console.WriteLine("Libros por título (A-Z):");
        ImprimirLibros(libroService.ObtenerOrdenadosPorTitulo(), "No hay libros registrados.", "Total");
        Console.WriteLine("\nLibros por año (menor a mayor):");
        ImprimirLibros(libroService.ObtenerOrdenadosPorAnio(), "No hay libros registrados.", "Total");
        Console.WriteLine("\nUsuarios por nombre (A-Z):");
        ImprimirUsuarios(usuarioService.ObtenerOrdenadosPorNombre());
        Console.WriteLine("\nPréstamos por fecha de vencimiento:");
        MostrarListaPrestamos(prestamoService.ObtenerOrdenadosPorFechaVencimiento());

        Console.WriteLine("\n=== 4. ESTADÍSTICAS Y KPIs (COUNT/AVG EN SQL) ===");
        ImprimirResumenGeneral();

        Console.WriteLine("\n=== 5. TRANSACCIÓN PRÉSTAMO / DEVOLUCIÓN Y KPIs ANTES-DESPUÉS ===");
        DemostrarTransaccionKpis();

        Console.WriteLine("\n=== 6. VALIDACIONES Y RESTRICCIONES SQLITE ===");
        DemostrarRestricciones();

        Console.WriteLine("\n=== 7. ARRAY vs LIST ===");
        DemoArrayVsList(false);

        Console.WriteLine("\n=== FIN DEL RECORRIDO ===");
        Console.WriteLine($"Datos persistidos en SQLite: {database?.Ruta}");
        Console.WriteLine("Ejecute de nuevo el programa para comprobar que los datos siguen ahí.");

        if (pausar)
        {
            Pausa();
        }
    }

    static void MostrarBusquedaLibros(string criterio)
    {
        IReadOnlyList<Libro> encontrados = libroService.Buscar(criterio);
        Console.WriteLine($"Búsqueda de libros por '{criterio}': {encontrados.Count} coincidencia(s)");

        foreach (Libro libro in encontrados)
        {
            Console.WriteLine($"  {libro.ResumenCorto()}");
        }
    }

    static void MostrarBusquedaLibrosPorEstado(bool disponible)
    {
        IReadOnlyList<Libro> encontrados = libroService.BuscarPorEstado(disponible);
        Console.WriteLine($"Búsqueda de libros por estado '{(disponible ? "Disponible" : "Prestado")}': {encontrados.Count} coincidencia(s)");

        foreach (Libro libro in encontrados)
        {
            Console.WriteLine($"  {libro.ResumenCorto()}");
        }
    }

    static void MostrarBusquedaUsuarios(string criterio)
    {
        IReadOnlyList<Usuario> encontrados = usuarioService.Buscar(criterio);
        Console.WriteLine($"Búsqueda de usuarios por '{criterio}': {encontrados.Count} coincidencia(s)");

        foreach (Usuario usuario in encontrados)
        {
            Console.WriteLine($"  {usuario.ResumenCorto()}");
        }
    }

    static void MostrarBusquedaUsuariosPorEstado(bool activo)
    {
        IReadOnlyList<Usuario> encontrados = usuarioService.BuscarPorEstado(activo);
        Console.WriteLine($"Búsqueda de usuarios por estado '{(activo ? "Activo" : "Inactivo")}': {encontrados.Count} coincidencia(s)");

        foreach (Usuario usuario in encontrados)
        {
            Console.WriteLine($"  {usuario.ResumenCorto()}");
        }
    }

    static void MostrarBusquedaPrestamos(string criterio, string? estado)
    {
        IReadOnlyList<Prestamo> encontrados = prestamoService.Buscar(criterio, estado);
        string filtro = string.IsNullOrWhiteSpace(estado)
            ? $"'{criterio}'"
            : $"criterio '{criterio}' y estado '{estado}'";
        Console.WriteLine($"Búsqueda de préstamos por {filtro}: {encontrados.Count} coincidencia(s)");

        foreach (Prestamo prestamo in encontrados)
        {
            Console.WriteLine($"  {prestamo.ResumenCorto()}");
        }
    }

    static void MostrarKpisSql()
    {
        Console.WriteLine($"  [SQL COUNT] Libros: {libroService.Total} | Disponibles: {libroService.TotalDisponibles} | Prestados: {libroService.TotalPrestados}");
        Console.WriteLine($"  [SQL COUNT] Usuarios: {usuarioService.Total} | Activos: {usuarioService.TotalActivos} | Inactivos: {usuarioService.TotalInactivos}");
        Console.WriteLine($"  [SQL COUNT] Préstamos: {prestamoService.Total} | Activos: {prestamoService.TotalActivos} | Vencidos: {prestamoService.TotalVencidos} | Devueltos: {prestamoService.TotalCerrados}");
        Console.WriteLine($"  [SQL AVG]   Promedio días devueltos: {prestamoService.PromedioDiasPrestamo():F2}");
    }

    /// <summary>
    /// Crea un préstamo real y lo devuelve en la misma ejecución para comparar
    /// los KPIs antes y después. Al final elimina el préstamo temporal para que
    /// la demostración sea repetible.
    /// </summary>
    static void DemostrarTransaccionKpis()
    {
        Libro? libro = libroService.ObtenerDisponibles().FirstOrDefault();
        Usuario? usuario = usuarioService.ObtenerTodos()
            .FirstOrDefault(u => u.Activo && u.Documento == "1002345678")
            ?? usuarioService.ObtenerTodos().FirstOrDefault(u => u.Activo);

        if (libro is null || usuario is null)
        {
            Console.WriteLine("No hay un libro disponible o un usuario activo para la demostración.");
            return;
        }

        Console.WriteLine($"Libro: {libro.ResumenCorto()}");
        Console.WriteLine($"Usuario: {usuario.ResumenCorto()}");
        Console.WriteLine("\nKPI ANTES DEL PRÉSTAMO:");
        MostrarKpisSql();

        (bool exito, string mensaje, Prestamo? prestamo) =
            prestamoService.Crear(libro.Id, usuario.Documento);
        MostrarResultado(exito, mensaje);

        if (!exito || prestamo is null)
        {
            return;
        }

        Console.WriteLine("\nKPI DESPUÉS DE CREAR EL PRÉSTAMO (transacción confirmada):");
        MostrarKpisSql();
        Console.WriteLine($"  Estado del libro en SQLite: {libroService.ObtenerPorId(libro.Id)?.Disponible}");

        (bool devuelto, string mensajeDevolucion) =
            prestamoService.RegistrarDevolucion(prestamo.Id);
        MostrarResultado(devuelto, mensajeDevolucion);

        Console.WriteLine("\nKPI DESPUÉS DE DEVOLVER EL LIBRO (transacción confirmada):");
        MostrarKpisSql();
        Console.WriteLine($"  Estado del libro en SQLite: {libroService.ObtenerPorId(libro.Id)?.Disponible}");

        (bool eliminado, string mensajeEliminacion) =
            prestamoService.Eliminar(prestamo.Id);
        Console.WriteLine(eliminado
            ? $"Limpieza de la demostración: {mensajeEliminacion}"
            : $"No se pudo limpiar el préstamo temporal: {mensajeEliminacion}");
    }

    /// <summary>
    /// Muestra validaciones de negocio y restricciones reales de SQLite:
    /// año inválido, ISBN/documento duplicados, CHECK de booleanos y estados.
    /// </summary>
    static void DemostrarRestricciones()
    {
        (bool exitoAnio, string mensajeAnio, _) =
            libroService.Registrar("TEST-ANIO", "Año inválido", "Prueba", "Prueba", 0);
        Console.WriteLine($"Año fuera de rango -> {(exitoAnio ? "ERROR" : "RECHAZADO")}: {mensajeAnio}");

        Libro? existente = libroService.ObtenerTodos().FirstOrDefault();
        if (existente is not null)
        {
            (bool exitoIsbn, string mensajeIsbn, _) = libroService.Registrar(
                existente.Isbn,
                "ISBN duplicado",
                "Prueba",
                "Prueba",
                2024);
            Console.WriteLine($"ISBN duplicado -> {(exitoIsbn ? "ERROR" : "RECHAZADO")}: {mensajeIsbn}");

            try
            {
                libroRepository!.Crear(new Libro
                {
                    Isbn = existente.Isbn,
                    Titulo = "Intento directo",
                    Autor = "Prueba",
                    Categoria = "Prueba",
                    Anio = 2024,
                    Disponible = true
                });
                Console.WriteLine("ERROR: SQLite permitió un ISBN duplicado.");
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                Console.WriteLine($"SQLite (código 19) rechazó el ISBN duplicado: {ex.Message}");
            }
        }

        Usuario? usuario = usuarioService.ObtenerTodos().FirstOrDefault();
        if (usuario is not null)
        {
            (bool exitoDoc, string mensajeDoc, _) = usuarioService.Registrar(
                "Prueba",
                "Documento duplicado",
                usuario.Documento,
                "3000000000");
            Console.WriteLine($"Documento duplicado -> {(exitoDoc ? "ERROR" : "RECHAZADO")}: {mensajeDoc}");

            try
            {
                usuarioRepository!.Crear(new Usuario
                {
                    Nombre = "Intento",
                    Apellido = "Directo",
                    Documento = usuario.Documento,
                    Telefono = "3000000000",
                    Activo = true
                });
                Console.WriteLine("ERROR: SQLite permitió un documento duplicado.");
            }
            catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
            {
                Console.WriteLine($"SQLite (código 19) rechazó el documento duplicado: {ex.Message}");
            }
        }

        ProbarCheckSql(
            "Año 0 insertado directamente",
            @"INSERT INTO libros (id, isbn, titulo, autor, categoria, anio, disponible)
              VALUES ('X001', 'TEST-ANIO-SQL', 'Prueba', 'Prueba', 'Prueba', 0, 1);");

        ProbarCheckSql(
            "Booleano disponible = 2",
            @"INSERT INTO libros (id, isbn, titulo, autor, categoria, anio, disponible)
              VALUES ('X002', 'TEST-BOOL', 'Prueba', 'Prueba', 'Prueba', 2024, 2);");

        ProbarCheckSql(
            "Estado de préstamo 'Perdido'",
            @"INSERT INTO prestamos (id, libro_id, usuario_id, fecha_prestamo, fecha_limite, estado)
              VALUES ('X003',
                      (SELECT id FROM libros LIMIT 1),
                      (SELECT id FROM usuarios LIMIT 1),
                      '2026-01-01T00:00:00.0000000',
                      '2026-01-15T00:00:00.0000000',
                      'Perdido');");

        DemostrarRollback();
    }

    /// <summary>Ejecuta un INSERT que debe violar un CHECK y muestra el error real.</summary>
    static void ProbarCheckSql(string descripcion, string sql)
    {
        try
        {
            using SqliteConnection conexion = database!.GetConnection();
            using SqliteCommand comando = conexion.CreateCommand();
            comando.CommandText = sql;
            comando.ExecuteNonQuery();
            Console.WriteLine($"ERROR: SQLite permitió un valor inválido ({descripcion}).");
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            Console.WriteLine($"{descripcion} -> RECHAZADO por CHECK (código 19): {ex.Message}");
        }
    }

    /// <summary>
    /// Intenta prestar un libro ya prestado a través del repositorio para forzar
    /// el Rollback de la transacción y comprobar que no quedan datos parciales.
    /// </summary>
    static void DemostrarRollback()
    {
        Libro? prestado = libroService.ObtenerPrestados().FirstOrDefault();
        Usuario? usuario = usuarioService.ObtenerTodos().FirstOrDefault(u => u.Activo);

        if (prestado is null || usuario is null)
        {
            Console.WriteLine("Rollback: no hay un libro prestado para la prueba.");
            return;
        }

        int prestamosAntes = prestamoService.Total;
        int disponiblesAntes = libroService.TotalDisponibles;

        try
        {
            prestamoRepository!.CrearPrestamo(new Prestamo
            {
                LibroPrestado = prestado,
                UsuarioPrestatario = usuario,
                FechaPrestamo = DateTime.Now,
                FechaLimite = DateTime.Now.AddDays(Prestamo.PlazoDias),
                Estado = EstadoPrestamo.Activo
            });
            Console.WriteLine("ERROR: la transacción permitió prestar un libro no disponible.");
        }
        catch (LibroNoDisponibleException ex)
        {
            Console.WriteLine($"Rollback verificado -> {ex.Message}");
            Console.WriteLine($"  Préstamos antes/después: {prestamosAntes}/{prestamoService.Total}");
            Console.WriteLine($"  Disponibles antes/después: {disponiblesAntes}/{libroService.TotalDisponibles}");
        }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 19)
        {
            Console.WriteLine($"Rollback verificado por restricción SQLite: {ex.Message}");
        }
    }

    static void ImprimirUsuarios(IReadOnlyList<Usuario> usuarios)
    {
        if (usuarios.Count == 0)
        {
            Console.WriteLine("No hay usuarios registrados.");
        }
        else
        {
            foreach (Usuario usuario in usuarios)
            {
                Console.WriteLine(usuario.ResumenCorto());
            }
        }

        Console.WriteLine($"\nTotal: {usuarios.Count}");
    }

    static void ImprimirResumenGeneral()
    {
        Console.WriteLine($"Total libros registrados : {libroService.Total}");
        Console.WriteLine($"Libros disponibles       : {libroService.TotalDisponibles}");
        Console.WriteLine($"Libros prestados         : {libroService.TotalPrestados}");
        Console.WriteLine($"Total usuarios           : {usuarioService.Total}");
        Console.WriteLine($"Usuarios activos         : {usuarioService.TotalActivos}");
        Console.WriteLine($"Usuarios inactivos       : {usuarioService.TotalInactivos}");
        Console.WriteLine($"Total préstamos          : {prestamoService.Total}");
        Console.WriteLine($"Préstamos activos        : {prestamoService.TotalActivos}");
        Console.WriteLine($"Préstamos cerrados       : {prestamoService.TotalCerrados}");
        Console.WriteLine($"Préstamos vencidos       : {prestamoService.TotalVencidos}");
        Console.WriteLine($"Promedio días devueltos  : {prestamoService.PromedioDiasPrestamo():F2}");
        MostrarVerificacionPromedio();
    }

    // ==========================================
    // 5. GUARDAR / CARGAR DATOS (ShowPersistenceMenu)
    // ==========================================
    static void ShowPersistenceMenu()
    {
        bool volver = false;
        while (!volver)
        {
            Titulo("PERSISTENCIA SQLITE");
            Console.WriteLine($"Archivo: {database?.Ruta}");
            Console.WriteLine("1. Verificar persistencia (consulta SQLite)");
            Console.WriteLine("2. Reiniciar datos de demostración");
            Console.WriteLine("3. Volver al menú principal");
            Console.Write("Seleccione una opción: ");

            string? input = Console.ReadLine();
            if (int.TryParse(input, out int opcion))
            {
                switch (opcion)
                {
                    case 1: VerifyData(); break;
                    case 2: ResetData(); break;
                    case 3: volver = true; break;
                    default:
                        Console.WriteLine("\nOpción no válida.");
                        EsperarTecla();
                        break;
                }
            }
        }
    }

    /// <summary>
    /// Los servicios escriben directamente en SQLite. Esta opción vuelve a
    /// consultar la base para demostrar que no existe una copia en memoria.
    /// </summary>
    static void VerifyData()
    {
        Titulo("5.1 VERIFICAR PERSISTENCIA EN SQLITE");

        IReadOnlyList<Libro> libros = libroService.ObtenerTodos();
        IReadOnlyList<Usuario> usuarios = usuarioService.ObtenerTodos();
        IReadOnlyList<Prestamo> prestamos = prestamoService.ObtenerTodos();

        Console.WriteLine($"Base de datos: {database?.Ruta}");
        Console.WriteLine($"Consultados: {libros.Count} libros, {usuarios.Count} usuarios y {prestamos.Count} préstamos.");
        Console.WriteLine("Los datos se leen de las tablas libros, usuarios y prestamos.");
        Console.WriteLine("Cada operación del menú se guarda automáticamente; no hay una colección en memoria.");
        Pausa();
    }

    static void ResetData()
    {
        Titulo("5.2 REINICIAR DATOS DE DEMOSTRACIÓN");
        Console.Write("¿Borrar la base y volver a los datos de demostración? (S/N): ");
        string? confirm = Console.ReadLine();

        if (confirm?.Trim().ToUpper() == "S")
        {
            // Primero préstamos por las llaves foráneas, luego libros y usuarios.
            prestamoService.Limpiar();
            libroService.Limpiar();
            usuarioService.Limpiar();
            CargarDatosIniciales();

            Console.WriteLine("\nBase reiniciada con los datos de demostración.");
            Console.WriteLine($"Libros: {libroService.Total} | Usuarios: {usuarioService.Total} | Préstamos: {prestamoService.Total}");
        }
        else
        {
            Console.WriteLine("\nOperación cancelada.");
        }

        Pausa();
    }

    // ==========================================
    // EV07 - PRUEBAS DE OBJETOS Y MODELOS POO
    // ==========================================
    static void MostrarObjetosPruebaEV07()
    {
        Titulo("PRUEBAS DE MODELOS Y OBJETOS (EV07 POO)");

        Libro libro1 = new Libro("X001", "978-84-376-0494-7", "Cien años de soledad", "Gabriel García Márquez", "Realismo Mágico", 1967);
        Libro libro2 = new Libro("X002", "978-958-00-0001-2", "El coronel no tiene quien le escriba", "Gabriel García Márquez", "Novela", 1961);

        Usuario usuario1 = new Usuario("XU01", "Carlos", "Gómez", "1039485721", "3001234567");
        Usuario usuario2 = new Usuario("XU02", "María", "López", "1012938475", "3109876543");

        Prestamo prestamo1 = new Prestamo("XP01", libro1, usuario1, DateTime.Now.AddDays(-5));
        libro1.Disponible = false;

        Console.WriteLine("--- RESÚMENES ---");
        Console.WriteLine(libro1.ResumenCorto());
        Console.WriteLine(libro2.ResumenCorto());
        Console.WriteLine(usuario1.ResumenCorto());
        Console.WriteLine(usuario2.ResumenCorto());
        Console.WriteLine(prestamo1.ResumenCorto());

        Console.WriteLine("\n--- DETALLES COMPLETOS ---");
        Console.WriteLine(libro1.DetalleCompleto());
        Console.WriteLine("\n" + usuario1.DetalleCompleto());
        Console.WriteLine("\n" + prestamo1.DetalleCompleto());

        Console.WriteLine("\n--- VALIDACIONES ---");
        Console.WriteLine($"Libro 1 Disponible?: {libro1.Disponible}");
        Console.WriteLine($"Libro 2 Disponible?: {libro2.Disponible}");
        Console.WriteLine($"Usuario 1 Activo?: {usuario1.Activo}");
        Console.WriteLine($"Usuario 2 Activo?: {usuario2.Activo}");
        Console.WriteLine($"Estado del Préstamo: {prestamo1.Estado}");
        Console.WriteLine($"¿Préstamo Vencido?: {prestamo1.EstaVencido()}");
        Console.WriteLine($"Días Transcurridos en Préstamo: {prestamo1.DiasTranscurridos()}");

        Console.WriteLine("\nNota: estos objetos son de prueba y no afectan los datos de la capa Services.");
        Pausa();
    }

    // ==========================================
    // 6. FLUJO DE SALIDA (ConfirmExitAndSave)
    // ==========================================
    static bool ConfirmExitAndSave()
    {
        Titulo("SALIR");
        Console.WriteLine("Los cambios ya están persistidos en SQLite; no hay una colección en memoria.");
        Console.WriteLine($"Base de datos: {database?.Ruta}");
        Console.WriteLine($"Libros: {libroService.Total} | Usuarios: {usuarioService.Total} | Préstamos: {prestamoService.Total}");
        Console.WriteLine("\nSaliendo del sistema. ¡Hasta luego!");
        EsperarTecla();
        return true;
    }
}
