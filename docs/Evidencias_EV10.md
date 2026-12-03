# Evidencias EV10 - Persistencia SQLite y patrón Repository

**Proyecto:** Progreteca - Sistema de Gestión Bibliotecaria  
**Actividad:** 220501097-04-AA1 - EV10 / Proyecto Final V2  
**Fecha de verificación:** 03/12/2026  
**Base de datos:** `C:\Users\yanet\AppData\Local\Progreteca\biblioteca.db`  
**Paquete:** `Microsoft.Data.Sqlite 10.0.15`  
**SDK:** .NET 10

---

## 1. Compilación

Comando:

```powershell
dotnet build biblioteca/biblioteca.csproj -v q --nologo
```

Resultado:

```text
Compilación correcta.
    0 Advertencia(s)
    0 Errores
```

---

## 2. Tablas creadas (`.tables`)

Comando:

```powershell
sqlite3 "%LOCALAPPDATA%\Progreteca\biblioteca.db" ".tables"
```

Salida:

```text
libros     prestamos     usuarios
```

---

## 3. Esquema de las tres tablas (`.schema`)

### 3.1 `libros`

```text
CREATE TABLE libros (
                    id          TEXT PRIMARY KEY NOT NULL,
                    isbn        TEXT NOT NULL UNIQUE CHECK (length(trim(isbn)) > 0),
                    titulo      TEXT NOT NULL CHECK (length(trim(titulo)) > 0),
                    autor       TEXT NOT NULL CHECK (length(trim(autor)) > 0),
                    categoria   TEXT NOT NULL CHECK (length(trim(categoria)) > 0),
                    anio        INTEGER NOT NULL CHECK (anio BETWEEN 1 AND 2100),
                    disponible  INTEGER NOT NULL DEFAULT 1 CHECK (disponible IN (0, 1))
                ) STRICT;
CREATE INDEX idx_libros_titulo   ON libros (titulo);
CREATE INDEX idx_libros_autor    ON libros (autor);
```

### 3.2 `usuarios`

```text
CREATE TABLE usuarios (
                    id          TEXT PRIMARY KEY NOT NULL,
                    nombre      TEXT NOT NULL CHECK (length(trim(nombre)) > 0),
                    apellido    TEXT NOT NULL CHECK (length(trim(apellido)) > 0),
                    documento   TEXT NOT NULL UNIQUE CHECK (length(trim(documento)) > 0),
                    telefono    TEXT NOT NULL DEFAULT '',
                    activo      INTEGER NOT NULL DEFAULT 1 CHECK (activo IN (0, 1))
                ) STRICT;
CREATE INDEX idx_usuarios_nombre ON usuarios (nombre, apellido);
```

### 3.3 `prestamos`

```text
CREATE TABLE prestamos (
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
CREATE INDEX idx_prestamos_estado ON prestamos (estado);
```

### 3.4 Versión del esquema

```text
PRAGMA user_version = 3
```

### 3.5 Llaves foráneas activas

La aplicación activa `PRAGMA foreign_keys = ON` en cada conexión desde `Database.GetConnection()`. Comprobación con sqlite3:

```text
sqlite3 ... "PRAGMA foreign_keys=ON; PRAGMA foreign_keys;"
1
```

---

## 4. Contenido de las tablas (`SELECT`)

### 4.1 `libros`

```text
 id         isbn                titulo                  autor               categoria       anio  disponible
----  -----------------  ---------------------  ----------------------  ------------------  ----  ----------
L001  978-84-376-0494-7  Cien años de soledad   Gabriel García Márquez  Realismo mágico     1967           0
L002  978-958-30-0000-1  La vorágine            José Eustasio Rivera    Novela de la selva  1924           0
L003  978-958-30-0001-8  María                  Jorge Isaacs            Romanticismo        1867           1
L004  978-958-42-0000-2  El olvido que seremos  Héctor Abad Faciolince  Memoria             2006           1
L005  978-958-42-0001-9  Satanás                Mario Mendoza           Novela negra        2002           1
```

### 4.2 `usuarios`

```text
 id   nombre  apellido  documento    telefono   activo
----  ------  --------  ----------  ----------  ------
U001  Carlos  Gómez     1039485721  3001234567       1
U002  María   López     1012938475  3109876543       1
U003  Juan    Ramírez   1002345678  3123456789       1
```

### 4.3 `prestamos`

```text
 id   libro_id  usuario_id           fecha_prestamo                      fecha_limite                     fecha_devolucion            estado
----  --------  ----------  ---------------------------------  ---------------------------------  ---------------------------------  --------
P001  L001      U001        2026-11-28T13:30:23.9297348-05:00  2026-12-12T13:30:23.9297348-05:00                                     Activo
P002  L002      U002        2026-11-03T13:30:23.9297348-05:00  2026-11-17T13:30:23.9297348-05:00                                     Vencido
P003  L003      U001        2026-10-24T13:30:23.9297348-05:00  2026-11-07T13:30:23.9297348-05:00  2026-11-23T13:30:23.9297348-05:00  Devuelto
```

---

## 5. KPIs con `COUNT` y `AVG`

Consulta:

```sql
SELECT
  (SELECT COUNT(*) FROM libros) AS total_libros,
  (SELECT COUNT(*) FROM libros WHERE disponible = 1) AS disponibles,
  (SELECT COUNT(*) FROM prestamos WHERE estado = 'Activo') AS prestamos_activos,
  (SELECT COUNT(*) FROM prestamos
    WHERE estado = 'Vencido'
       OR (estado = 'Activo' AND julianday(fecha_limite) < julianday('now'))) AS vencidos,
  ROUND(COALESCE(AVG(julianday(fecha_devolucion) - julianday(fecha_prestamo)), 0), 2)
    AS promedio_dias_devueltos;
```

Salida:

```text
total_libros  disponibles  prestamos_activos  vencidos  promedio_dias_devueltos
------------  -----------  -----------------  --------  -----------------------
           5            3                  1         1                     30.0
```

---

## 6. KPI antes / después de un préstamo (transacción)

Salida real del recorrido `--demo`:

```text
KPI ANTES DEL PRÉSTAMO:
  [SQL COUNT] Libros: 5 | Disponibles: 3 | Prestados: 2
  [SQL COUNT] Usuarios: 3 | Activos: 3 | Inactivos: 0
  [SQL COUNT] Préstamos: 3 | Activos: 1 | Vencidos: 1 | Devueltos: 1
  [SQL AVG]   Promedio días devueltos: 30,00

OK: Préstamo P004 creado correctamente. Devolver antes del 17/12/2026.

KPI DESPUÉS DE CREAR EL PRÉSTAMO (transacción confirmada):
  [SQL COUNT] Libros: 5 | Disponibles: 2 | Prestados: 3
  [SQL COUNT] Usuarios: 3 | Activos: 3 | Inactivos: 0
  [SQL COUNT] Préstamos: 4 | Activos: 2 | Vencidos: 1 | Devueltos: 1
  [SQL AVG]   Promedio días devueltos: 30,00
  Estado del libro en SQLite: False

OK: Devolución registrada para el préstamo P004. El libro 'El olvido que seremos' quedó disponible.

KPI DESPUÉS DE DEVOLVER EL LIBRO (transacción confirmada):
  [SQL COUNT] Libros: 5 | Disponibles: 3 | Prestados: 2
  [SQL COUNT] Usuarios: 3 | Activos: 3 | Inactivos: 0
  [SQL COUNT] Préstamos: 4 | Activos: 1 | Vencidos: 1 | Devueltos: 2
  [SQL AVG]   Promedio días devueltos: 15,00
  Estado del libro en SQLite: True
```

---

## 7. Validaciones y restricciones reales

Salida real del recorrido:

```text
Año fuera de rango -> RECHAZADO: El año debe estar entre 1 y 2100.
ISBN duplicado -> RECHAZADO: Ya existe un libro con el ISBN 978-84-376-0494-7.
SQLite (código 19) rechazó el ISBN duplicado: SQLite Error 19: 'UNIQUE constraint failed: libros.isbn'.
Documento duplicado -> RECHAZADO: Ya existe un usuario con el documento 1039485721.
SQLite (código 19) rechazó el documento duplicado: SQLite Error 19: 'UNIQUE constraint failed: usuarios.documento'.
Año 0 insertado directamente -> RECHAZADO por CHECK (código 19): SQLite Error 19: 'CHECK constraint failed: anio BETWEEN 1 AND 2100'.
Booleano disponible = 2 -> RECHAZADO por CHECK (código 19): SQLite Error 19: 'CHECK constraint failed: disponible IN (0, 1)'.
Estado de préstamo 'Perdido' -> RECHAZADO por CHECK (código 19): SQLite Error 19: 'CHECK constraint failed: estado IN ('Activo', 'Devuelto', 'Vencido')'.
Rollback verificado -> El libro 'Cien años de soledad' (Id L001) ya no está disponible.
  Préstamos antes/después: 3/3
  Disponibles antes/después: 3/3
```

El rollback se fuerza intentando prestar un libro que ya está prestado directamente desde el repositorio. La transacción inserta el préstamo, falla al actualizar el libro y revierte: los conteos quedan iguales.

---

## 8. Persistencia al reiniciar desde dos directorios

### 8.1 Desde la raíz del repositorio

```powershell
dotnet run --project biblioteca/biblioteca.csproj -- --demo
```

Salida relevante:

```text
Total libros: 5
Total: 3
Datos persistidos en SQLite: C:\Users\yanet\AppData\Local\Progreteca\biblioteca.db
```

### 8.2 Desde otra carpeta (`%TEMP%`)

```powershell
cd $env:TEMP
dotnet "C:\Users\yanet\Desktop\Prograteca\biblioteca\bin\Debug\net10.0\biblioteca.dll" --demo
```

Salida relevante:

```text
Total libros: 5
Total: 3
Datos persistidos en SQLite: C:\Users\yanet\AppData\Local\Progreteca\biblioteca.db
```

La ruta y los datos son los mismos: la aplicación no depende del directorio de trabajo y no vuelve a sembrar datos porque las tablas ya contienen registros.

---

## 9. Git Flow

Ramas `feature/*` de la EV10:

```text
feature/sqlite-setup
feature/database-schema
feature/libro-repository
feature/usuario-repository
feature/prestamo-repository
feature/services-refactor
feature/prestamo-transactions
```

Cierre:

```text
release/1.1.0 -> main y develop
tag v1.1.0
```

Verificación:

```powershell
git log --oneline --graph --decorate --all
git tag -n
```

---

## 10. Cómo repetir las capturas para el video

1. Ejecutar `dotnet run --project biblioteca/biblioteca.csproj -- --demo` y mostrar las secciones 1 a 7.
2. Abrir DB Browser for SQLite con `%LOCALAPPDATA%\Progreteca\biblioteca.db`.
3. Pestaña **Database Structure**: mostrar `libros`, `usuarios`, `prestamos`, sus columnas, PK, UNIQUE, CHECK y FKs.
4. Pestaña **Browse Data**: mostrar las tres tablas.
5. Pestaña **Execute SQL**: ejecutar `.tables`, `.schema` y los `SELECT` de este documento (o los equivalentes de DB Browser).
6. Reiniciar la aplicación y mostrar que los datos siguen allí.
7. Cerrar con la rama `release/1.1.0`, el merge a `main`, el merge a `develop` y el tag `v1.1.0`.
