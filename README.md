# Progreteca - Sistema de Gestión Bibliotecaria (SENA ADSO)

Proyecto de consola en C# (.NET) desarrollado para las evidencias del programa **Tecnólogo en Análisis y Desarrollo de Software (ADSO)** del SENA:

- **220501097-04-AA1 – EV06 – Aplicación de la sintaxis básica de C# - Funciones (Parte 1).**
- **220501097-04-AA1 – EV07 – Definición de clases y objetos base del sistema de biblioteca (POO).**
- **220501097-04-AA1 – EV08 – Gestión de colecciones con `List<T>` y capa `Services`.**
- **220501097-04-AA1 – EV10 – Persistencia en SQLite y patrón Repository.**
- **Proyecto Final V2.**

---

## Descripción del Proyecto

Aplicación de consola con menú interactivo, navegación real entre menús y submenús, validación de entradas, una **capa de servicios** que administra las colecciones y una **capa de persistencia SQLite** basada en el **patrón Repository**.

- **EV06:** menú y funciones estáticas (submenús, confirmaciones, mensajes).
- **EV07:** modelos del dominio en `Models/` y prueba de objetos.
- **EV08:** colecciones `List<T>` encapsuladas en `Services/`, con reglas de negocio, búsquedas y reportes reales.
- **EV10:** base de datos `biblioteca.db`, tablas `Libros`, `Usuarios` y `Prestamos`, repositorios y sincronización automática de los servicios.

---

## Estructura

```
biblioteca/
├── Program.cs                        # Menús, orquestación y demostraciones
├── biblioteca.csproj
├── Data/
│   └── Database.cs                   # Conexión, ruta y esquema SQLite
├── Repositories/
│   ├── ILibroRepository.cs           # Contratos del patrón Repository
│   ├── IUsuarioRepository.cs
│   ├── IPrestamoRepository.cs
│   ├── LibroRepository.cs            # Implementaciones SQLite
│   ├── UsuarioRepository.cs
│   └── PrestamoRepository.cs
├── Models/
│   ├── EstadoPrestamo.cs             # enum: Activo, Devuelto, Vencido
│   ├── Libro.cs
│   ├── Usuario.cs
│   └── Prestamo.cs
└── Services/
    ├── LibroService.cs               # List<Libro> + CRUD + ordenamientos
    ├── UsuarioService.cs             # List<Usuario> + CRUD + ordenamiento
    └── PrestamoService.cs            # Reglas, clasificación efectiva y estadísticas
```

---

## Persistencia SQLite y patrón Repository (EV10)

Al iniciar, el programa crea (si no existe) el archivo **`biblioteca.db`** en el directorio de ejecución y las tablas:

| Tabla | Campos principales |
| --- | --- |
| `Libros` | `Id`, `Titulo`, `Autor`, `Categoria`, `Anio`, `Disponible` |
| `Usuarios` | `Id`, `Nombre`, `Apellido`, `Documento`, `Telefono`, `Activo` |
| `Prestamos` | `Id`, `LibroId`, `UsuarioId`, `FechaPrestamo`, `FechaDevolucion`, `Estado` |

- `Database` centraliza la ruta, la conexión y la creación del esquema.
- Cada repositorio implementa su interfaz (`ILibroRepository`, `IUsuarioRepository`, `IPrestamoRepository`) y encapsula el SQL.
- `PrestamoRepository` reconstruye las referencias a libro y usuario y usa llaves foráneas con `ON DELETE CASCADE`.
- Los servicios reciben el repositorio por constructor. Cada operación CRUD se sincroniza con SQLite; si no reciben repositorio, siguen funcionando solo en memoria.
- Al arrancar se cargan los datos existentes. Los datos de demostración **solo se siembran si la base está vacía**, evitando duplicados entre ejecuciones.
- El menú **5. Guardar / Cargar datos** permite guardar explícitamente, recargar desde SQLite o reiniciar la base con los datos de demostración.

> `biblioteca.db`, `bin/` y `obj/` no se versionan. El archivo se genera automáticamente.

---

## Correcciones aplicadas al Proyecto Final V1

### 1. Clasificación efectiva de préstamos (3 categorías)
El estado ya no depende solo del campo almacenado. `Prestamo.EstadoEfectivo()` calcula:

- **Devuelto:** tiene `FechaDevolucion` o estado `Devuelto`.
- **Vencido:** sigue sin devolverse y superó el plazo de **14 días**.
- **Activo:** sigue vigente dentro del plazo.

`EsVencido` y los contadores `TotalActivos`, `TotalVencidos` y `TotalCerrados` usan esta clasificación **sin modificar** el estado almacenado. Con los datos de prueba se obtiene exactamente **1 activo, 1 vencido y 1 devuelto** (total 3). El menú **3.2 Listar préstamos** muestra las tres categorías y marca cada préstamo con `[ACTIVO]`, `[VENCIDO]` o `[DEVUELTO]`.

### 2. Promedio de días de préstamo
`PrestamoService.PromedioDiasPrestamo()` calcula el promedio de días de los **préstamos devueltos (cerrados)**, porque los préstamos activos o vencidos aún no tienen duración final. `CalcularPromedioDias` es un método estático puro y verificable.

Verificación impresa en consola:

```
Verificación promedio    : 2 y 6 días -> 4,00 días
Población del promedio   : préstamos devueltos (cerrados)
```

El dato real del sistema también aparece en **4.3.4 Reporte resumen general** y en el recorrido de demostración.

### 3. Ordenamiento de libros
`LibroService.ObtenerOrdenadosPorTitulo()` ordena alfabéticamente por título y `ObtenerOrdenadosPorAnio()` ordena ascendentemente por año. Ambos están disponibles en **1.2 Listar libros** (opciones 4 y 5) y en la ruta de demostración.

### 4. Ordenamiento de usuarios
`UsuarioService.OrdenarPorNombre()` y `ObtenerOrdenadosPorNombre()` ordenan por nombre y apellido. Se accede desde **2.3 Listar usuarios ordenados por nombre**.

### 5. Ordenamiento de préstamos por fecha de vencimiento
`PrestamoService.ObtenerOrdenadosPorFechaVencimiento()` ordena por la fecha derivada `FechaPrestamo + 14 días`, de la más próxima a la más lejana. Está en **3.2 Listar préstamos → opción 5**.

### 6. Demostración Array vs `List<T>`
La opción **4.4 Estructuras de datos: Array vs List<T>** usa los **mismos 2 libros** en ambas estructuras:

- `Libro[] arreglo = new Libro[2]`: muestra `arreglo.Length` (tamaño fijo).
- `List<Libro> lista`: muestra `Count` antes de agregar, después de `Add` dos veces y después de `Remove`.
- Se imprimen los títulos y la longitud (`Length`) de cada título.
- Se explica en consola y en el código la diferencia entre **tamaño fijo** (`Length`) y **tamaño dinámico** (`Count`).

### 7. Ruta de demostración completa
La opción **4.5 Recorrido de demostración** ejecuta, sobre los datos de prueba y sin escribir datos manualmente:

1. Datos **sin orden** (orden de inserción).
2. Búsquedas de libros y usuarios.
3. Ordenamientos: libros por título y año, usuarios por nombre, préstamos por vencimiento.
4. Estadísticas y clasificación 1/1/1.
5. Verificación del promedio (2 y 6 → 4).
6. Demostración Array vs `List<T>`.

También puede ejecutarse sin interacción con:

```bash
dotnet run --project biblioteca/biblioteca.csproj -- --demo
```

---

## Menú del Sistema

1. **Libros** — registrar, listar (todos / disponibles / prestados / por título / por año), ver detalle, actualizar, eliminar.
2. **Usuarios** — registrar, listar, listar ordenado por nombre, ver detalle, actualizar, activar/desactivar, eliminar.
3. **Préstamos** — crear, listar (todos con clasificación efectiva / activos / vencidos / cerrados / por vencimiento), ver detalle, registrar devolución, eliminar.
4. **Búsquedas, reportes y demostraciones** — buscar libro, buscar usuario, reportes, Array vs `List<T>` y recorrido de demostración.
5. **Guardar / Cargar datos** — guardar en SQLite, recargar, reiniciar datos de demostración.
6. **Pruebas de Modelos (EV07 POO)** — objetos de prueba con resúmenes, detalles y validaciones.
7. **Salir** — confirmación y guardado final.

Al iniciar con una base vacía, el sistema carga **5 libros, 3 usuarios y 3 préstamos** (1 activo, 1 vencido y 1 devuelto) para probar listados, ordenamientos y reportes de inmediato.

---

## Git Flow

Cada funcionalidad se desarrolló en su rama `feature/`, se integró a `develop` con `merge --no-ff` y luego `develop` se integró a `main`.

### Ramas obligatorias del Proyecto Final V2

| Rama | Contenido |
| --- | --- |
| `feature/libro-service` | Ordenamiento de libros por título y año (`LibroService` + menú 1.2) |
| `feature/usuario-service` | Ordenamiento de usuarios por nombre (`UsuarioService` + menú 2.3) |
| `feature/prestamo-service` | Clasificación efectiva, promedio de días y orden por vencimiento |
| `feature/services-kpis` | SQLite + patrón Repository, Array vs `List<T>`, recorrido de demostración y documentación |

### Evidencias anteriores

| Rama | Contenido |
| --- | --- |
| `feature/main-menu-navigation` | Navegación del menú principal |
| `feature/books-menu` | Módulo de libros |
| `feature/users-menu` | Módulo de usuarios |
| `feature/loans-menu` | Módulo de préstamos |
| `feature/search-reports-menu` | Búsquedas y reportes |
| `feature/persistence-menu` | Guardar / cargar / reiniciar |
| `feature/exit-flow` | Salida con confirmación |
| `feature/models-*` | Modelos del dominio (EV07) |
| `feature/services-*` | Servicios con `List<T>` (EV08) |

### Convención de commits

- `feat: ...` nueva funcionalidad
- `fix: ...` corrección
- `docs: ...` documentación
- `chore: ...` mantenimiento

---

## Instrucciones de Ejecución

Requiere el **SDK de .NET** (probado con .NET 10) y conexión a NuGet la primera vez para restaurar `Microsoft.Data.Sqlite`.

```bash
dotnet build biblioteca/biblioteca.csproj
dotnet run --project biblioteca/biblioteca.csproj
```

Modo demostración no interactivo:

```bash
dotnet run --project biblioteca/biblioteca.csproj -- --demo
```

Para empezar desde cero, elimine `biblioteca.db` o use **5. Guardar / Cargar datos → 3. Reiniciar datos de demostración**.
