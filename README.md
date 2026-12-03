# Progreteca - Sistema de Gestión Bibliotecaria (SENA ADSO)

Proyecto de consola en **C# / .NET 10** para las evidencias del programa **Tecnólogo en Análisis y Desarrollo de Software (ADSO)** del SENA. La versión **1.1.0** corresponde a la actividad **EV10 - Persistencia de datos con SQLite y patrón repositorio** y al **Proyecto Final V2**.

## Funcionalidades principales

- CRUD de **libros**, **usuarios** y **préstamos**.
- Persistencia real en **SQLite** (`biblioteca.db`), sin depender de listas en memoria.
- Búsquedas por ISBN, título, autor, categoría, documento, nombre, apellido y estado.
- Ordenamientos resueltos con `ORDER BY` en SQLite.
- KPIs resueltos con `COUNT`, `AVG` y `ExecuteScalar()`.
- Alta y devolución de préstamos dentro de una **única transacción**.
- Manejo controlado de errores y excepciones de negocio.
- Datos de demostración que solo se siembran cuando la base está vacía.

## Requisitos

- SDK de **.NET 10**.
- Paquete **Microsoft.Data.Sqlite 10.0.15** (se restaura con `dotnet restore`).
- Opcional para inspeccionar la base: **DB Browser for SQLite** o **sqlite3**.

## Estructura

```text
biblioteca/
├── Program.cs                  # Menús, orquestación y recorrido de demostración
├── biblioteca.csproj
├── Data/
│   └── Database.cs             # Ruta, conexión, PRAGMA y esquema
├── Exceptions/
│   ├── BibliotecaException.cs
│   ├── LibroNoDisponibleException.cs
│   ├── PrestamoNoEncontradoException.cs
│   └── PrestamoYaDevueltoException.cs
├── Models/
│   ├── EstadoPrestamo.cs
│   ├── Libro.cs
│   ├── Usuario.cs
│   └── Prestamo.cs
├── Repositories/
│   ├── ILibroRepository.cs
│   ├── IUsuarioRepository.cs
│   ├── IPrestamoRepository.cs
│   ├── LibroRepository.cs
│   ├── UsuarioRepository.cs
│   └── PrestamoRepository.cs
└── Services/
    ├── ErrorSqlite.cs
    ├── LibroService.cs
    ├── UsuarioService.cs
    └── PrestamoService.cs
```

## Base de datos

La base se ubica en:

```text
%LOCALAPPDATA%\Progreteca\biblioteca.db
```

`Database.GetConnection()` abre la conexión, activa `PRAGMA foreign_keys = ON` y libera la conexión si ocurre un error. `Database.Initialize()` crea el esquema con `CREATE TABLE IF NOT EXISTS` y controla la versión con `PRAGMA user_version = 3`.

| Tabla | Columnas principales | Restricciones |
| --- | --- | --- |
| `libros` | `id`, `isbn`, `titulo`, `autor`, `categoria`, `anio`, `disponible` | PK, `NOT NULL`, `UNIQUE(isbn)`, `CHECK`, `STRICT` |
| `usuarios` | `id`, `nombre`, `apellido`, `documento`, `telefono`, `activo` | PK, `NOT NULL`, `UNIQUE(documento)`, `CHECK`, `STRICT` |
| `prestamos` | `id`, `libro_id`, `usuario_id`, `fecha_prestamo`, `fecha_limite`, `fecha_devolucion`, `estado` | PK, `NOT NULL`, `CHECK`, `STRICT`, FK a libros y usuarios |

Los booleanos se almacenan como `INTEGER` con `CHECK (... IN (0, 1))`; las fechas se guardan como `TEXT` ISO 8601 y el estado como `TEXT` con `CHECK (estado IN ('Activo', 'Devuelto', 'Vencido'))`.

## Patrón Repository y capa Services

Cada repositorio implementa su interfaz y recibe `Database` por constructor. Las operaciones usan consultas **parametrizadas**:

- `ExecuteNonQuery()` para `INSERT`, `UPDATE` y `DELETE`.
- `ExecuteReader()` para consultas y mapeo de entidades.
- `ExecuteScalar()` para `COUNT`, `AVG` y para recuperar el Id generado con `RETURNING id`.

Los servicios (`LibroService`, `UsuarioService`, `PrestamoService`) ya **no tienen campos `List<T>`**: cada consulta vuelve al repositorio y a SQLite. Los KPIs visibles se calculan con SQL, por ejemplo:

```csharp
public int Total => _repositorio.Contar();                    // SELECT COUNT(*) FROM libros
public int TotalActivos => _repositorio.ContarActivos();      // SELECT COUNT(*) FROM prestamos ...
public double PromedioDiasPrestamo() => _repositorio.PromedioDiasDevueltos(); // AVG(...)
```

## Transacciones y excepciones

### Alta de préstamo

`PrestamoRepository.CrearPrestamo` ejecuta en una sola transacción:

1. `INSERT INTO prestamos ... RETURNING id`.
2. `UPDATE libros SET disponible = 0 WHERE id = $libroId AND disponible = 1`.
3. `Commit()` si ambos comandos tienen éxito.
4. `Rollback()` y `throw` si cualquiera falla.

Cada `SqliteCommand` recibe `command.Transaction = transaccion`. Si el libro ya no está disponible se lanza `LibroNoDisponibleException` y la transacción se revierte.

### Devolución

`PrestamoRepository.RegistrarDevolucion` hace en una transacción:

1. Consulta el préstamo y su libro.
2. Actualiza `estado = 'Devuelto'` y `fecha_devolucion`.
3. Marca el libro como disponible.
4. `Commit()` o `Rollback()` con relanzamiento.

### Errores controlados

- `SqliteException` con `when (ex.SqliteErrorCode == 19)` se traduce a mensajes claros para ISBN/documento duplicados, `CHECK` y llaves foráneas.
- `Program.Main` captura cualquier excepción no controlada y muestra un mensaje, sin cerrar la aplicación abruptamente.
- También se usan `PrestamoNoEncontradoException` y `PrestamoYaDevueltoException`.

## Ejecución

```bash
dotnet build biblioteca/biblioteca.csproj
dotnet run --project biblioteca/biblioteca.csproj
```

Recorrido automático de demostración (no requiere interacción):

```bash
dotnet run --project biblioteca/biblioteca.csproj -- --demo
```

El recorrido muestra:

1. Datos sin orden.
2. Búsquedas por ISBN, título, autor, documento, nombre y estado.
3. Ordenamientos por título, año, nombre y fecha límite.
4. KPIs con `COUNT`/`AVG`.
5. Transacción de préstamo y devolución con KPIs antes/después.
6. Validaciones de año, ISBN/documento duplicados, booleanos, estados y rollback.
7. Comparación Array vs `List<T>`.

## Persistencia entre ejecuciones

La ruta no depende del directorio de trabajo, sino de `LocalApplicationData`. Para comprobarlo:

```powershell
# Desde la raíz del repositorio
dotnet run --project biblioteca/biblioteca.csproj -- --demo

# Desde otra carpeta, usando el ejecutable compilado
cd $env:TEMP
dotnet "C:\ruta\al\repositorio\biblioteca\bin\Debug\net10.0\biblioteca.dll" --demo
```

En ambas ejecuciones se leen los mismos registros y la misma ruta `...\Progreteca\biblioteca.db`.

## Inspección con sqlite3

```bash
sqlite3 "%LOCALAPPDATA%\Progreteca\biblioteca.db" ".tables"
sqlite3 "%LOCALAPPDATA%\Progreteca\biblioteca.db" ".schema libros"
sqlite3 "%LOCALAPPDATA%\Progreteca\biblioteca.db" ".schema usuarios"
sqlite3 "%LOCALAPPDATA%\Progreteca\biblioteca.db" ".schema prestamos"
sqlite3 -header -column "%LOCALAPPDATA%\Progreteca\biblioteca.db" "SELECT * FROM libros;"
sqlite3 -header -column "%LOCALAPPDATA%\Progreteca\biblioteca.db" "SELECT * FROM usuarios;"
sqlite3 -header -column "%LOCALAPPDATA%\Progreteca\biblioteca.db" "SELECT * FROM prestamos;"
```

Las salidas reales están documentadas en el archivo `Evidencias_EV10.md`, entregado junto con el proyecto en el escritorio (no forma parte del repositorio).

## Git Flow

Ramas `feature/*` de la EV10:

| Rama | Contenido |
| --- | --- |
| `feature/sqlite-setup` | Paquete SQLite, `Database`, ruta y `GetConnection` seguro |
| `feature/database-schema` | Esquema `STRICT`, `CHECK`, `UNIQUE`, FKs e índices |
| `feature/libro-repository` | CRUD, búsquedas, ordenamientos y conteos de libros |
| `feature/usuario-repository` | CRUD, búsquedas, ordenamiento y conteos de usuarios |
| `feature/prestamo-repository` | CRUD con `JOIN`, estados y KPIs de préstamos |
| `feature/services-refactor` | Servicios sin `List<T>` y menús adaptados |
| `feature/prestamo-transactions` | Transacciones, excepciones y rollback |

Flujo de cierre:

```bash
git checkout develop
git checkout -b release/1.1.0
# ajustes finales de documentación y versión
git checkout main
git merge --no-ff release/1.1.0
git checkout develop
git merge --no-ff release/1.1.0
git tag -a v1.1.0 -m "EV10 - Persistencia SQLite y patrón repositorio"
```

## Evidencias y video

- Evidencias técnicas: `Evidencias_EV10.md` (entregado en el escritorio).
- Guion del video: `Guion_Video_EV10.md` (entregado en el escritorio).
- El video debe mostrar la ejecución, las búsquedas, los ordenamientos, los KPIs antes/después de un préstamo, el reinicio de la aplicación y la inspección de las tablas.

> `bin/`, `obj/`, `*.db`, `*.db-shm` y `*.db-wal` están excluidos por `.gitignore`.
