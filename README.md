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

> `bin/`, `obj/`, `*.db`, `*.db-shm` y `*.db-wal` están excluidos por `.gitignore`.

---

## Correcciones aplicadas de la retroalimentación EV10

Esta sección registra, en el mismo orden de la retroalimentación, cuál era el problema y cómo se solucionó. Resultado: **23 puntos resueltos** y **1 pendiente** (video).

| # | Problema detectado | Cómo se solucionó | Estado |
| --- | --- | --- | --- |
| 1.2 | Separar el alta de la actualización; no usar un solo `Guardar`. | Las tres interfaces declaran `Crear` y `Actualizar` por separado. `Crear` devuelve el ID generado y `Actualizar` devuelve `false` si el ID no existe. | ✅ |
| 1.5 | Recuperar los identificadores con `RETURNING id`. | Los tres repositorios usan `INSERT ... RETURNING id` y `ExecuteScalar`; las escrituras usan `ExecuteNonQuery` y las consultas `ExecuteReader`. | ✅ |
| 2.2 | Agregar `CHECK` y `STRICT` al esquema. | `Database.cs` crea las tablas `STRICT` con `NOT NULL` y `CHECK` para año, booleanos y estado. | ✅ |
| 2.3 | Persistir `isbn` y hacer `documento` único. | `isbn` y `documento` son `TEXT NOT NULL UNIQUE`; los duplicados se rechazan con `SqliteErrorCode == 19`. | ✅ |
| 3.1 | Quitar las listas como almacenamiento en los servicios. | Los servicios reciben interfaces de repositorio y devuelven `IReadOnlyList`; no tienen campos `List<T>` como almacenamiento. | ✅ |
| 3.2 | Búsquedas, ordenamientos y KPIs con datos persistidos. | Las consultas usan `WHERE`, `LIKE`, `ORDER BY`, `COUNT` y `AVG`; `isbn` está persistido y se puede buscar. | ✅ |
| 3.3 | Al menos dos KPIs con `ExecuteScalar`. | `Contar*()` y `PromedioDiasDevueltos()` usan `COUNT` y `AVG` con `ExecuteScalar`. | ✅ |
| 3.6 | Evidenciar el contenido de las tablas. | Se documentaron `.tables`, `.schema` y `SELECT` de las tres tablas. | ✅ |
| 3.7 | Entregar el video de YouTube. | Pendiente de grabación y publicación; el guion problema → solución está en el escritorio. El video debe mostrar todas las funcionalidades y la persistencia. | ❌ |
| 4.1 | Registrar el préstamo en una sola transacción. | `CrearPrestamo` inserta el préstamo y actualiza `libros.disponible = 0`; hace `Commit` al final. | ✅ |
| 4.2 | Registrar la devolución en una sola transacción. | `RegistrarDevolucion` actualiza estado y fecha, y marca el libro disponible en la misma transacción. | ✅ |
| 4.3 | Asignar la transacción a cada comando. | Cada comando de las transacciones recibe `Transaction = transaccion`. | ✅ |
| 4.4 | Hacer `Commit` y `Rollback` con relanzamiento. | `Commit()` al final y `Rollback()` en el `catch`, relanzando la excepción. | ✅ |
| 5.1 | Usar `Microsoft.Data.Sqlite` 10.0 y compilar. | El `.csproj` referencia `Microsoft.Data.Sqlite 10.0.15`; `dotnet build` da 0 errores y 0 advertencias. | ✅ |
| 5.2 | Configurar el builder con `Mode` y `ForeignKeys`. | `SqliteConnectionStringBuilder` usa `DataSource`, `Mode = ReadWriteCreate` y `ForeignKeys = true`. | ✅ |
| 5.3 | Ubicar la base en `LocalApplicationData`. | La base se guarda en `%LOCALAPPDATA%\Progreteca\biblioteca.db`, sin depender del directorio actual. | ✅ |
| 5.4 | Liberar la conexión si falla la apertura. | `GetConnection` usa `try/catch`, libera la conexión con `Dispose()` y relanza la excepción. | ✅ |
| 6.1 | Filtrar `SqliteException` por código 19. | Los servicios y el menú capturan `SqliteException` con `when (ex.SqliteErrorCode == 19)`. | ✅ |
| 6.3 | Lanzar una excepción de negocio propia. | `LibroNoDisponibleException` se lanza al intentar prestar un libro no disponible. | ✅ |
| 6.4 | Evitar que una excepción cierre la aplicación sin mensaje. | `Main` envuelve la inicialización y la ejecución en `try/catch` y muestra `ERROR CONTROLADO`. | ✅ |
| 7.1 | Crear las siete ramas `feature/*` de la EV10. | Las siete ramas existen y están fusionadas en `develop`. | ✅ |
| 7.2 | Integrar cada rama a `develop` con PR y merge. | Se abrieron y fusionaron los Pull Requests #1 a #7 contra `develop`, uno por cada rama `feature/*`. La captura de la integración está más abajo. | ✅ |
| 7.3 | Crear `release/1.1.0` y el tag `v1.1.0`. | `release/1.1.0` está integrada en `main` y `develop`; el tag anotado `v1.1.0` apunta a `main`. | ✅ |
| 7.5 | Excluir `bin/`, `obj/` y `*.db` con `.gitignore`. | `.gitignore` contiene `bin/`, `obj/`, `*.db`, `*.db-shm` y `*.db-wal`. | ✅ |

> Para la próxima revisión, las filas se pueden mostrar en este mismo orden. La columna **Estado** resume qué quedó resuelto y qué falta.

### Evidencia de la integración 7.2

La siguiente captura es real y muestra los siete Pull Requests fusionados en `develop`. Cada PR corresponde a una rama `feature/*` de la EV10 y fue cerrado con merge desde GitHub.

![Evidencia 7.2: siete Pull Requests fusionados en develop](evidencia-7.2-prs.png)

Los PR #1 a #7 quedaron en estado **merged**, con `sergioosoriozapata-source` como autor del merge. La rama `develop` conserva los siete commits de integración y el historial completo de cada rama.
