# Guion del video - EV10 / Proyecto Final V2

**Duración sugerida:** 10 a 14 minutos  
**Herramientas:** consola de PowerShell, Visual Studio Code, DB Browser for SQLite y navegador con GitHub.

## Antes de grabar

1. Verificar que la base esté sembrada:

   ```powershell
   dotnet run --project biblioteca/biblioteca.csproj -- --demo
   ```

2. Tener abierto DB Browser for SQLite con:

   ```text
   %LOCALAPPDATA%\Progreteca\biblioteca.db
   ```

3. Tener abierto el repositorio en GitHub y las ramas `feature/*`.
4. Cerrar notificaciones y dejar la consola con fuente legible.

---

## Escena 1 - Presentación (30 s)

**Narración:**

> Hola, soy [nombre]. Presento la evidencia EV10 y el Proyecto Final V2 del Sistema de Biblioteca, desarrollado en C# con .NET 10. En esta versión reemplacé el almacenamiento en listas por SQLite, implementé el patrón Repository, transacciones y manejo de excepciones.

**Mostrar:** `README.md` y estructura del proyecto.

---

## Escena 2 - Base de datos y esquema (1:30 min)

**Mostrar:** `biblioteca/Data/Database.cs`.

**Narración:**

> La clase `Database` construye la cadena con `SqliteConnectionStringBuilder`, usa `Mode = ReadWriteCreate` y `ForeignKeys = true`, y guarda `biblioteca.db` en `LocalApplicationData`. `GetConnection()` abre la conexión, activa `PRAGMA foreign_keys = ON` y la libera si falla.

**Mostrar en DB Browser, pestaña Database Structure:**

- `libros`: PK, `isbn UNIQUE`, `CHECK` de año y `disponible IN (0,1)`, `STRICT`.
- `usuarios`: PK, `documento UNIQUE`, `activo IN (0,1)`, `STRICT`.
- `prestamos`: PK, FKs a libros y usuarios, `CHECK` de estado, `STRICT`.

**Narración:**

> El esquema usa nombres en minúscula, `NOT NULL`, `CHECK`, `UNIQUE`, `STRICT` y llaves foráneas. `user_version` vale 3.

---

## Escena 3 - Repositorios y servicios (1:30 min)

**Mostrar:** `biblioteca/Repositories/LibroRepository.cs` y `PrestamoRepository.cs`.

**Narración:**

> Cada repositorio implementa su interfaz y recibe `Database` por constructor. El CRUD está separado: `Crear`, `ObtenerTodos`, `ObtenerPorId`, `Actualizar` y `Eliminar`. Las escrituras usan `ExecuteNonQuery`; las consultas usan `ExecuteReader`; los conteos usan `ExecuteScalar`. Los IDs se generan en SQLite y se recuperan con `RETURNING id`.

**Mostrar:** `LibroService.cs` y `PrestamoService.cs`.

**Narración:**

> Los servicios ya no guardan `List<T>`. Toda consulta vuelve al repositorio. Los KPIs se calculan con `COUNT` y `AVG` directamente en SQLite.

---

## Escena 4 - Búsquedas, ordenamientos y KPIs (2 min)

**Ejecutar:**

```powershell
dotnet run --project biblioteca/biblioteca.csproj -- --demo
```

**Detenerse en:**

- Sección 1: datos sin orden.
- Sección 2: búsquedas por ISBN, título, autor, documento, nombre y estado.
- Sección 3: ordenamientos por título, año, nombre y fecha límite.
- Sección 4: KPIs con `COUNT` y `AVG`.

**Narración:**

> Las búsquedas y ordenamientos se resuelven con `WHERE`, `LIKE` y `ORDER BY` en SQLite. Los KPIs muestran 5 libros, 3 disponibles, 3 usuarios, 3 préstamos, 1 activo, 1 vencido y 1 devuelto.

---

## Escena 5 - Transacción de préstamo y devolución (2 min)

**Continuar en la sección 5 del demo.**

**Narración mientras aparece la salida:**

> Antes del préstamo hay 3 disponibles y 1 préstamo activo. Al crear el préstamo, la transacción inserta en `prestamos` y actualiza `libros.disponible = 0`. Los KPIs cambian a 2 disponibles y 2 préstamos activos. Si algo falla, se ejecuta `Rollback` y no queda ningún cambio parcial.

**Mostrar el bloque de devolución:**

> Al devolver, la misma transacción actualiza el préstamo a `Devuelto`, guarda `fecha_devolucion` y vuelve a marcar el libro como disponible. Los KPIs regresan a 3 disponibles.

**Mostrar el rollback de la sección 6:**

> Aquí intento prestar un libro que ya está prestado. Se lanza `LibroNoDisponibleException`, la transacción se revierte y los contadores quedan iguales: 3 préstamos y 3 disponibles.

---

## Escena 6 - Validaciones y errores controlados (1:30 min)

**Mostrar sección 6 del demo:**

- Año 0 rechazado por el servicio y por `CHECK`.
- ISBN duplicado rechazado por `UNIQUE`.
- Documento duplicado rechazado por `UNIQUE`.
- Booleano `2` rechazado por `CHECK`.
- Estado `Perdido` rechazado por `CHECK`.

**Narración:**

> Los servicios validan antes de escribir y capturan `SqliteException` con `when (ex.SqliteErrorCode == 19)`. Así se muestran mensajes comprensibles sin ocultar el mensaje real de SQLite. `Main` también captura cualquier error no controlado.

---

## Escena 7 - Persistencia al reiniciar desde dos directorios (1:30 min)

**Cerrar la aplicación y ejecutar de nuevo desde la raíz:**

```powershell
dotnet run --project biblioteca/biblioteca.csproj -- --demo
```

**Mostrar:** los mismos 5 libros, 3 usuarios y 3 préstamos.

**Luego ejecutar desde otra carpeta:**

```powershell
cd $env:TEMP
dotnet "C:\Users\yanet\Desktop\Prograteca\biblioteca\bin\Debug\net10.0\biblioteca.dll" --demo
```

**Narración:**

> La ruta es `%LOCALAPPDATA%\Progreteca\biblioteca.db`, no depende del directorio de trabajo. Por eso los datos se conservan al reiniciar y al ejecutar desde otra carpeta.

**Mostrar en DB Browser, pestaña Browse Data:**

- Tabla `libros`.
- Tabla `usuarios`.
- Tabla `prestamos`.

**Mostrar en Execute SQL:**

```sql
.tables
.schema libros
.schema usuarios
.schema prestamos
SELECT * FROM libros;
SELECT * FROM usuarios;
SELECT * FROM prestamos;
```

---

## Escena 8 - Git Flow y cierre (1:30 min)

**Mostrar en GitHub o en la terminal:**

```powershell
git branch -a
git log --oneline --graph --decorate -20
git tag -n
```

**Narración:**

> Desarrollé siete ramas `feature/*`: sqlite-setup, database-schema, libro-repository, usuario-repository, prestamo-repository, services-refactor y prestamo-transactions. Cada una se integró a `develop` con `merge --no-ff`. Al final creé `release/1.1.0`, la integré en `main` y en `develop`, y etiqueté `v1.1.0`.

**Cierre:**

> Con esto queda demostrada la persistencia en SQLite, el patrón Repository, las transacciones, las búsquedas, los ordenamientos, los KPIs y el manejo controlado de errores. Gracias.

---

## Checklist antes de publicar en YouTube

- [ ] Se ve la ruta `%LOCALAPPDATA%\Progreteca\biblioteca.db`.
- [ ] Se ve el esquema de las tres tablas.
- [ ] Se ve un `SELECT` de cada tabla.
- [ ] Se ve el KPI antes y después del préstamo.
- [ ] Se ve el rollback.
- [ ] Se ve el reinicio desde dos directorios.
- [ ] Se ven las ramas, merges y el tag `v1.1.0`.
- [ ] El video está en YouTube como **no listado** o **público** con enlace accesible.
