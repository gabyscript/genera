# Prueba técnica Genera: importación de marcaciones

- **Parte 1:** corrección y optimización de `dbo.sp_calcula_horas_dia` → `sql/sp_calcula_horas_dia.sql`.
- **Parte 2:** aplicación de consola .NET 8 que importa `data/marcaciones.csv` a `dbo.Marcacion` para la empresa 1, con validaciones, `rechazos.csv` y un resumen en consola → `src/` y `tests/`.
- **Parte 3:** uso de IA, al final de este documento.

Todos los datos son ficticios. `kit/` contiene los archivos originales del enunciado, sin modificar.

## Requisitos

- .NET 8 SDK (`global.json` fija la versión 8.0.100 o superior dentro de la 8.0).
- SQL Server 2016+ (LocalDB por defecto) y `sqlcmd`.

## Preparar la base de datos

Desde la raíz del repositorio (los comandos funcionan igual en CMD y PowerShell):

```
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "IF DB_ID('PruebaGenera') IS NULL CREATE DATABASE PruebaGenera"
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -f 65001 -d PruebaGenera -i kit/01-esquema-y-datos.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -f 65001 -d PruebaGenera -i sql/sp_calcula_horas_dia.sql
```

- Los tres comandos se pueden repetir: la base se crea solo si no existe, el kit 01 recrea las tablas con sus datos originales y `sql/sp_calcula_horas_dia.sql` crea el índice solo si no existe.
- `sql/sp_calcula_horas_dia.sql` reemplaza a `kit/02`: crea el índice único sobre `Marcacion` y el procedimiento corregido.
- `-f 65001` lee los scripts como UTF-8 (los nombres llevan tildes y Ñ).
- El kit 01 hace `DROP`/`CREATE` de las tablas: si se recarga, hay que volver a ejecutar `sql/sp_calcula_horas_dia.sql`.

Comprobación:

```
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -d PruebaGenera -Q "EXEC dbo.sp_calcula_horas_dia @EmpresaId = 1, @Fecha = '2026-09-15'"
```

Para usar otro servidor local, la cadena de conexión de `appsettings.json` se sobrescribe con la variable de entorno `ConnectionStrings__PruebaGenera` (en PowerShell: `$env:ConnectionStrings__PruebaGenera = "Server=localhost\SQLEXPRESS;Database=PruebaGenera;Trusted_Connection=True;TrustServerCertificate=True;"`).

## Ejecutar la importación

Desde la raíz del repositorio, con la base recién preparada:

```
dotnet run --project src/Genera.Marcaciones -- data/marcaciones.csv
```

```
Archivo: data/marcaciones.csv
Leídas: 18 · Aceptadas: 9 · Rechazadas: 9
Rechazos en: rechazos.csv
```

- Sin argumento se usa `Importacion:RutaArchivo` de `appsettings.json`.
- Las rutas son relativas al directorio desde donde se ejecuta; `rechazos.csv` queda en la raíz (está en `.gitignore`).
- **Desde Visual Studio o Rider (F5):** `Properties/launchSettings.json` fija el directorio de trabajo en la raíz del repositorio, así que funciona sin cambios. `dotnet run` no usa ese ajuste: hay que ejecutarlo desde la raíz, como arriba.
- **Idempotencia:** una segunda ejecución con el mismo archivo da `Aceptadas: 0` y no inserta nada.

| Código de salida | Significado |
|---|---|
| 0 | Importación completa (aunque haya filas rechazadas) |
| 1 | Error de archivo (ruta faltante, inexistente, vacío, encabezado inválido) o configuración inválida. No se inserta nada |
| 2 | Error de base de datos. La transacción se revierte y no queda nada insertado |
| 3 | Las marcaciones se cargaron, pero no se pudo escribir `rechazos.csv` (por ejemplo, abierto en Excel) |

Configuración (`src/Genera.Marcaciones/appsettings.json`): `ConnectionStrings:PruebaGenera`, `Importacion:EmpresaId`, `Importacion:RutaArchivo`, `Importacion:RutaRechazos`. Cualquiera se puede sobrescribir con una variable de entorno (`Seccion__Clave`).

## Ejecutar las pruebas

```
dotnet test
```

140 pruebas xUnit de la lógica pura, sin base de datos ni archivos reales: normalización y dígito verificador del RUT, lectura del CSV (BOM, encabezado, líneas vacías, errores de archivo), reglas de validación 1 a 5 en su orden y detección de duplicados.

## Parte 1: correcciones al procedimiento

Cada corrección también está comentada en la cabecera de `sql/sp_calcula_horas_dia.sql`.

| # | Qué estaba mal | Qué se cambió |
|---|---|---|
| 1 | El filtro de fecha sobre `Marcacion` en el `WHERE` convertía el `LEFT JOIN` en `INNER JOIN`: los ausentes desaparecían (Carla) | `OUTER APPLY`, que siempre devuelve una fila |
| 2 | Se agrupaba por día calendario: el turno nocturno tomaba la salida del turno anterior (Elena: −15,92 h) y perdía la del día siguiente (Felipe: `Sin salida`) | Las marcaciones se buscan en una ventana de ±4 h alrededor del turno programado; la entrada solo cuenta antes del fin y la salida solo después del inicio, para no tomar marcaciones de un turno vecino |
| 3 | `CONVERT(VARCHAR, FechaHora, 112)` aplicaba una función a la columna e impedía usar índices; `Marcacion` no tenía índices | Rango directo sobre `FechaHora` (sargable) e índice único `(TrabajadorId, FechaHora, Tipo)` |
| 4 | El atraso comparaba solo la hora (`TIME`): negativo con entradas anticipadas (Ana −2, Elena −5) y erróneo en turnos que cruzan medianoche | Diferencia contra el inicio programado con fecha completa, mínimo 0 |
| 5 | `HorasTrabajadas` y `AtrasoMin` quedaban en `NULL` | 0 cuando falta entrada o salida, como pide el contrato |
| 6 | Una salida sin entrada no tenía regla explícita | `Ausente` mostrando la salida y 0,00 h (el contrato no admite otro estado; ver mejoras) |
| 7 | `DATEDIFF(MINUTE)` cuenta cambios de minuto, no tiempo transcurrido | Horas con `DATEDIFF(SECOND) / 3600` |

### Resultado corregido

`EXEC dbo.sp_calcula_horas_dia @EmpresaId = 1, @Fecha = '2026-09-15'`:

| Nombre | Turno | Entrada | Salida | HorasTrabajadas | AtrasoMin | Estado |
|---|---|---|---|---|---|---|
| Ana Riquelme Soto | Diurno | 2026-09-15 07:58 | 2026-09-15 17:03 | 9.08 | 0 | Completo |
| Bruno Salas Peña | Diurno | 2026-09-15 08:20 | 2026-09-15 17:00 | 8.67 | 20 | Completo |
| Carla Núñez Rojas | Diurno | NULL | NULL | 0.00 | 0 | Ausente |
| Diego Paredes Lara | Diurno | 2026-09-15 08:00 | 2026-09-15 17:00 | 9.00 | 0 | Completo |
| Elena Vidal Castro | Nocturno | 2026-09-15 21:55 | 2026-09-16 06:02 | 8.12 | 0 | Completo |
| Felipe Ortiz Mora | Nocturno | 2026-09-15 22:10 | 2026-09-16 05:58 | 7.80 | 10 | Completo |

Gonzalo (inactivo) y Helena (empresa 2) no aparecen. Los nombres y tipos de las columnas de salida no cambiaron (verificado con `sys.dm_exec_describe_first_result_set`).

### Línea base: procedimiento original

`EXEC dbo.sp_calcula_horas_dia @EmpresaId = 1, @Fecha = '2026-09-15'` sobre kit 01 + 02 sin cambios:

| TrabajadorId | Nombre | Turno | Entrada | Salida | HorasTrabajadas | AtrasoMin | Estado |
|---|---|---|---|---|---|---|---|
| 1 | Ana Riquelme Soto | Diurno | 2026-09-15 07:58 | 2026-09-15 17:03 | 9.08 | **-2** | Completo |
| 2 | Bruno Salas Peña | Diurno | 2026-09-15 08:20 | 2026-09-15 17:00 | 8.67 | 20 | Completo |
| 4 | Diego Paredes Lara | Diurno | 2026-09-15 08:00 | 2026-09-15 17:00 | 9.00 | 0 | Completo |
| 5 | Elena Vidal Castro | Nocturno | 2026-09-15 21:55 | **2026-09-15 06:00** | **-15.92** | **-5** | Completo |
| 6 | Felipe Ortiz Mora | Nocturno | 2026-09-15 22:10 | **NULL** | **NULL** | 10 | **Sin salida** |

Falta Carla Núñez Rojas (id 3), que tiene turno ese día y no marcó: debería aparecer como `Ausente`.

### Índice sobre Marcacion

`sql/sp_calcula_horas_dia.sql` crea, antes del procedimiento, el índice:

```sql
CREATE UNIQUE NONCLUSTERED INDEX UX_Marcacion_Trabajador_FechaHora_Tipo
    ON dbo.Marcacion (TrabajadorId, FechaHora, Tipo);
```

- **Por qué esas columnas y en ese orden:** el procedimiento busca por trabajador (igualdad) y luego por un rango de `FechaHora` (la ventana del turno). Con `TrabajadorId` primero y `FechaHora` después, cada trabajador se resuelve con un *seek* sobre un rango acotado, en lugar de leer todo su historial.
- **Por qué incluye `Tipo`:** es la única otra columna que lee el procedimiento, así que el índice cubre la consulta y no hace falta ir a la tabla.
- **Por qué es único:** una misma marcación (trabajador, fecha y hora, tipo) no puede registrarse dos veces. Es la garantía de idempotencia del importador de la Parte 2, aunque su propia validación de duplicados fallara.
- **Re-ejecutable:** se crea solo si no existe, así el script se puede correr más de una vez.
- **Verificado:** el plan de ejecución del EXEC usa `Index Seek` sobre este índice y no hay *scan* sobre `Marcacion`.

Como el kit 01 hace `DROP`/`CREATE` de las tablas, al recargarlo se pierde el índice: después de recargarlo hay que volver a ejecutar `sql/sp_calcula_horas_dia.sql`.

### Medición con volumen (kit 03, opcional)

Kit 01 + kit 03 (292.021 marcaciones). `SET STATISTICS IO, TIME ON`, segunda ejecución (caché caliente), LocalDB en un equipo de escritorio:

| Escenario | Empresa 1 · 15-09 (6 trabajadores) | Empresa 3 · 14-09 (200 trabajadores) |
|---|---|---|
| A · Original, sin índice | 1.348 lecturas lógicas · 57 ms | 1.348 lecturas lógicas · 60 ms |
| B · Corregido, sin índice | 1.348 lecturas lógicas · 631 ms | 1.348 lecturas lógicas · 583 ms |
| C · Corregido, con índice | **24 lecturas lógicas · 27 ms** | **866 lecturas lógicas · 3 ms** |

- **A → C:** en la empresa 1, las lecturas sobre `Marcacion` bajan de 1.348 a 24 (unas 56 veces menos): un *seek* por trabajador en vez de recorrer la tabla completa.
- **B:** sin el índice, el procedimiento corregido igual recorre toda la tabla y además gasta más CPU, porque evalúa la ventana de cada trabajador sobre todas las filas. La corrección lógica y el índice van juntos: el rango sargable solo rinde con el índice.
- Los tiempos son orientativos (dependen del equipo y la caché); las lecturas lógicas son la comparación estable.
- Con el volumen cargado, el resultado de la empresa 1 es idéntico al de la tabla esperada.

## Parte 2: decisiones

**Estructura:** `Dominio/` (RUT, marcación, rechazo y motivos: lógica pura), `Importacion/` (lectura del CSV, validación y orquestación) y `Datos/` (único punto de acceso a SQL Server). Sin capas ni patrones adicionales: no aportan en una carga de un solo archivo.

**Tecnología**
- **Dapper y no EF Core:** una sola carga sobre una tabla existente; el SQL queda visible y no hay migraciones ni modelo que mantener.
- **`string.Split(';')` y no CsvHelper:** el formato no tiene comillas ni separadores dentro de los campos.
- **Microsoft.Data.SqlClient 7.1.2:** la 8.0.0 solo trae implementación para .NET 10 y .NET Framework; en .NET 8 compila, pero falla al conectarse (`PlatformNotSupportedException`).

**Validación**
- **Orden de las reglas:** columnas y campos obligatorios → RUT → fecha, tipo y origen → trabajador → duplicado. Cada fila se rechaza con el primer motivo que falla y la carga sigue.
- **Dos etapas:** las reglas 1 a 3 se validan en memoria; para las 4 y 5 se hacen **dos consultas en total** (trabajadores por RUT y marcaciones ya registradas en el rango de fechas del archivo), no una por fila.
- **RUT:** se acepta con o sin puntos y se normaliza (sin puntos, con guion, DV en mayúscula, sin ceros a la izquierda). Sin guion se rechaza por formato.
- **Encabezado:** debe estar en la línea 1; no distingue mayúsculas ni espacios alrededor de los nombres.
- **Tipo:** solo `E` o `S` en mayúscula. Aceptar `e` sin normalizar sería peligroso: la intercalación de la base no distingue mayúsculas, así que `e` y `E` chocarían en el índice único y harían fallar toda la transacción.
- **Origen:** obligatorio y de 20 caracteres como máximo; uno más largo haría fallar la transacción completa.
- **Motivos de rechazo:** explicativos y distintos para cada caso (por ejemplo, trabajador no registrado, inactivo o de otra empresa); `rechazos.csv` muestra el RUT tal como vino en el archivo.

**Datos e idempotencia**
- **Una sola transacción** para todas las filas válidas: o se insertan todas o ninguna.
- **Idempotencia en dos niveles:** la validación descarta lo que ya está en la base, y el índice único lo impide aunque la validación fallara.
- **Parámetros con el tipo de su columna** (`VARCHAR(12)`, `CHAR(1)`, `VARCHAR(20)`, `DATETIME2`): evita conversiones implícitas que impiden usar índices, caracteres alterados al guardar y el desbordamiento de `datetime` con fechas anteriores a 1753.

**Salidas**
- **`rechazos.csv`** se sobrescribe en cada ejecución (sin rechazos queda solo el encabezado), en UTF-8 con BOM para que Excel muestre bien las tildes.
- **Códigos de salida** distintos para errores de archivo o configuración, de base de datos y de escritura de rechazos (ver "Ejecutar la importación").

## Limitaciones y mejoras propuestas

- **Estado `Inconsistencia` en el procedimiento:** hoy una salida sin entrada se informa como `Ausente` porque el contrato solo admite tres estados. Un estado propio para marcaciones incompletas o incoherentes sería más claro, pero requiere ampliar el contrato.
- **Tipo en minúsculas configurable:** una opción (`Importacion:AceptarTipoEnMinusculas`) podría aceptar `e`/`s` convirtiéndolas a mayúscula antes de detectar duplicados. No se implementó porque el enunciado pide solo `E` o `S`.
- **Índice por empresa en `Trabajador`:** el procedimiento recorre `Trabajador` completo porque no hay índice por `EmpresaId`. Con pocas filas no importa; si la tabla creciera, convendría un índice `(EmpresaId, Activo)`.
- **Inserción fila por fila:** las marcaciones válidas se insertan con un `INSERT` parametrizado por fila dentro de una sola transacción. Es correcto y suficiente para el tamaño del archivo; para cargas grandes convendría `SqlBulkCopy` con la misma `SqlTransaction`, que envía todo en un solo viaje.
- **Límite de 2.100 parámetros:** los trabajadores se buscan con `WHERE Rut IN @Ruts` (un parámetro por RUT distinto), y SQL Server admite como máximo 2.100 parámetros por consulta. Un archivo con más RUT distintos fallaría; la alternativa es un parámetro con valores de tabla (TVP) o `STRING_SPLIT`.

## Parte 3: uso de IA

- **Herramienta:** Claude Code (Claude Opus) en la terminal, con un `CLAUDE.md` de reglas del proyecto y dos subagentes propios: `tester` (pruebas xUnit) y `revisor-pr` (revisión de cada cambio como un pull request).
- **Prompt útil 1:** "Crea TASKS.md con el plan completo: fases con subtareas de un commit cada una y un checkpoint verificable por fase, con el comando exacto y el resultado esperado". Ordenó el trabajo y dejó cada avance comprobable.
- **Prompt útil 2:** la regla de `CLAUDE.md` "Antes de un cambio que toque varios archivos o implique una decisión de diseño, presentar un plan corto y esperar aprobación", junto con la revisión de `revisor-pr` al cerrar cada parte (detectó, por ejemplo, ventanas de turnos solapadas y fechas que `datetime` no admite).
- **Propuesta descartada:** un agente de arquitectura, porque era sobreingeniería; preferí mantener la solución simple, acorde a una prueba técnica.
- **Verificación manual:** revisé y probé a mano cada parte durante todo el desarrollo, antes de cada commit; como cierre, sumé una prueba completa de punta a punta.
- **Horas reales:** 3 horas.
