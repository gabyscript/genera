# TASKS · Plan de desarrollo

**Objetivo:** corregir y optimizar `dbo.sp_calcula_horas_dia` (Parte 1) e importar `marcaciones.csv` a `dbo.Marcacion` con validaciones, rechazos e idempotencia (Parte 2), documentando decisiones y uso de IA (Parte 3).
Esfuerzo esperado por el enunciado: ~2 h. Se prioriza lo que da puntos; lo marcado *(opcional)* se hace solo si sobra tiempo.

**Estados:** `[ ]` pendiente · `[x]` hecha · `[~]` en curso

## Cómo usar este archivo
1. Se trabaja **una subtarea a la vez, en orden**.
2. Al terminarla: se marca `[x]`, se propone el mensaje de commit y se espera a que el usuario lo haga.
3. Al cerrar una fase se ejecuta su **checkpoint**; si no da el resultado esperado, la fase no está cerrada.
4. Cada subtarea cumple la "Definición de terminado" de CLAUDE.md (build sin advertencias nuevas, `dotnet test` en verde).

Comandos comunes (desde la raíz del repo):

```
# Conexión
set SQL=sqlcmd -S "(localdb)\MSSQLLocalDB" -E -b -f 65001
# Reiniciar datos: el kit 01 hace DROP/CREATE de las tablas, por lo que borra los índices; después hay que volver a ejecutar sql/
%SQL% -d PruebaGenera -i kit/01-esquema-y-datos.sql
%SQL% -d PruebaGenera -i sql/sp_calcula_horas_dia.sql
# EXEC de referencia
%SQL% -d PruebaGenera -Q "EXEC dbo.sp_calcula_horas_dia @EmpresaId = 1, @Fecha = '2026-09-15'"
```

Estimación total restante: **~2 h 40 min** (sin opcionales). Excede las 2 h sugeridas; si hay que recortar, la Fase 3.3 (kit 03) y el agente revisor en cada subtarea son lo primero que se omite.

---

## Fase 0 · Setup (~20 min, hecho)
**Objetivo:** solución compilable con estructura, configuración y reglas de trabajo.
**Depende de:** —

- [x] 0.1 Solución `GeneraPrueba`, proyectos consola + xUnit, paquetes, `appsettings.json`, `Program.cs` mínimo, kit, README base · `chore`
- [x] 0.2 `CLAUDE.md` con contexto, reglas y forma de trabajo · `chore`
- [x] 0.3 Agentes `revisor-pr` y `tester` · `chore`
- [x] 0.4 `TASKS.md` con el plan de desarrollo · `docs`

**Checkpoint:** `dotnet build` → 0 advertencias, 0 errores · `dotnet run --project src/Genera.Marcaciones` → imprime `Archivo a importar: data/marcaciones.csv`.

---

## Fase 1 · Base de datos local y línea base (~10 min)
**Objetivo:** tener PruebaGenera cargada con kit 01 + 02 y registrar el resultado actual (incorrecto) del procedimiento.
**Depende de:** 0

- [x] 1.1 Crear `PruebaGenera` en LocalDB, ejecutar `kit/01` y `kit/02` (sin cambios en el repo).
- [x] 1.2 Registrar en el README (sección Parte 1) la línea base: salida actual del EXEC del 15-09 · `docs`

**Checkpoint:**
- `%SQL% -Q "SELECT COUNT(*) FROM PruebaGenera.dbo.Marcacion"` → `21`
- EXEC de referencia devuelve **5 filas** (falta Carla), Ana con `AtrasoMin = -2`, Elena con `HorasTrabajadas = -15.92`, Felipe `Sin salida` con horas NULL.

---

## Fase 2 · Parte 1: corrección lógica del procedimiento (~35 min)
**Objetivo:** el procedimiento devuelve el resultado correcto para todos los trabajadores con turno, incluidos ausentes y turnos nocturnos, sin cambiar el contrato de salida.
**Depende de:** 1, decisiones D1 y D2 (tomadas)

Hallazgos verificados contra `kit/02`:
| # | Problema | Efecto en el 15-09 |
|---|---|---|
| H1 | Filtro sobre `m.FechaHora` en el WHERE convierte el LEFT JOIN en INNER | Carla (ausente) desaparece |
| H2 | Agrupa por día calendario, no por turno | Elena toma la salida del turno del 14 (−15,92 h); Felipe pierde su salida del 16 (`Sin salida`) |
| H3 | Atraso compara solo `TIME` contra `HoraEntrada` y no se acota a 0 | Ana −2, Elena −5 (entradas anticipadas); en turno nocturno una entrada después de medianoche daría ~−1300 |
| H4 | Sin `ISNULL`: horas y atraso quedan NULL | Carla/Felipe con NULL en vez de 0 |
| H5 | `LEFT JOIN Marcacion` sin rango de fecha en el ON + `CONVERT` no sargable + sin índices | Lee todo el historial del trabajador (ver Fase 3) |
| H6 | Salida sin entrada cae en `Ausente` sin regla explícita | Caso no presente en datos; se resuelve según D2 |
| H7 | Marcaciones dobles (Diego 08:00:00 y 08:00:40) | Correcto con MIN/MAX; la corrección debe mantener "primera E, última S" dentro de la ventana |

- [x] 2.1 Calcular por trabajador el inicio y fin programado del turno (`@Fecha + HoraEntrada`; fin +1 día si `CruzaMedianoche`) y buscar marcaciones en la ventana `[inicio − 4 h, fin + 4 h)` con `OUTER APPLY` (corrige H1, H2; D1) · `fix`
- [x] 2.2 Atraso como `DATEDIFF(MINUTE, inicio programado, Entrada)` acotado a 0; `ISNULL` a 0 en horas y atraso; salida sin entrada → `Ausente` mostrando la Salida, 0.00 h, con comentario en el SQL que explique la elección y remita a la mejora propuesta "Inconsistencia" (corrige H3, H4, H6; D2) · `fix`
- [ ] 2.3 Comentario de una línea por corrección en `sql/sp_calcula_horas_dia.sql` (qué estaba mal / qué cambió) · `docs` · revisor: `revisor-pr`

**Checkpoint:** reiniciar datos y ejecutar el EXEC de referencia. Resultado exacto (6 filas, orden por Nombre):

| Nombre | Estado | HorasTrabajadas | AtrasoMin |
|---|---|---|---|
| Ana Riquelme Soto | Completo | 9.08 | 0 |
| Bruno Salas Peña | Completo | 8.67 | 20 |
| Carla Núñez Rojas | Ausente | 0.00 | 0 |
| Diego Paredes Lara | Completo | 9.00 | 0 |
| Elena Vidal Castro | Completo | 8.12 | 0 |
| Felipe Ortiz Mora | Completo | 7.80 | 10 |

Gonzalo (inactivo) y Helena (empresa 2) no aparecen. Control adicional con `@Fecha = '2026-09-14'`: Elena `Completo 8.00` (22:00 → 06:00 del 15), Felipe `Ausente`, Bruno `Ausente`, Diego `Ausente`, Ana `Completo 8.98 atraso 1`, Carla `Completo 9.00`.

---

## Fase 3 · Parte 1: índices y medición (~10 min + 15 opcional)
**Objetivo:** el procedimiento hace *seek* sobre `Marcacion` y el índice único asegura la idempotencia de la Parte 2.
**Depende de:** 2

- [ ] 3.1 En `sql/sp_calcula_horas_dia.sql`, antes del procedimiento: índice único `UX_Marcacion_Trabajador_FechaHora_Tipo (TrabajadorId, FechaHora, Tipo)`, creado solo si no existe (script re-ejecutable) · `feat`
- [ ] 3.2 Explicar el índice en el README (sirve a la ventana del procedimiento y al control de duplicados) · `docs`
- [ ] 3.3 *(opcional)* Cargar `kit/03` y comparar `SET STATISTICS IO ON` antes y después; anotar lecturas lógicas de `Marcacion` en el README · `docs`

**Checkpoint:**
- `%SQL% -d PruebaGenera -Q "SELECT name FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.Marcacion') AND is_unique = 1 AND name LIKE 'UX_%'"` → 1 fila.
- Ejecutar `sql/sp_calcula_horas_dia.sql` dos veces seguidas → sin errores.
- Plan de ejecución real del EXEC (`SET STATISTICS XML ON`) → operador `Index Seek` sobre `UX_Marcacion_...`, sin `Clustered Index Scan` en Marcacion.
- EXEC de referencia → mismo resultado que la Fase 2.

---

## Fase 4 · Parte 2: dominio (RUT) (~15 min)
**Objetivo:** validar y normalizar RUT chilenos con lógica pura y probada.
**Depende de:** 0

- [ ] 4.1 `Dominio/Rut`: normaliza (sin puntos, con guion, DV en mayúscula, sin ceros a la izquierda) y valida el DV módulo 11 · `feat`
- [ ] 4.2 Pruebas de `Rut` (con/sin puntos, K mayúscula/minúscula, DV incorrecto, vacío, ceros a la izquierda, formato inválido) · `test` · agente: `tester`

**Checkpoint:** `dotnet test` → 0 fallas, ≥ 1 prueba de RUT. Casos clave: `9.876.543-3` → `9876543-3`; `11.223.344-k` → `11223344-K`; `12.345.678-1` → inválido; `22.222.222-2` → válido.

---

## Fase 5 · Parte 2: lectura y validación del CSV (~25 min)
**Objetivo:** convertir el archivo en filas numeradas y clasificar cada una como válida o rechazada con su motivo (pasos 1 a 3), sin base de datos.
**Depende de:** 4, decisiones D3 y D6 (tomadas)

- [ ] 5.1 `Importacion/LectorCsv`: quita BOM, valida encabezado (`rut;fecha_hora;tipo;origen` con trim), ignora líneas vacías conservando el número de línea; errores de archivo (ruta faltante, inexistente, vacío, encabezado inválido) como excepción propia · `feat`
- [ ] 5.2 `Dominio/MotivoRechazo` y `Dominio/Rechazo(linea, rut, motivo)`, con motivos explicativos (ver "Motivos de rechazo" al final) · `feat`
- [ ] 5.3 `Importacion/ValidadorFila`: reglas 1 a 3 en orden (columnas/obligatorios → RUT → fecha exacta, tipo, origen ≤ 20) y devuelve la marcación candidata o el rechazo. Tipo estricto: solo `E` o `S` en mayúscula (D3) · `feat`
- [ ] 5.4 Pruebas de `LectorCsv` (con contenido en memoria, sin archivo real) y `ValidadorFila` · `test` · agente: `tester`

**Checkpoint:** `dotnet test` → 0 fallas. Casos clave: hora `25:00:00` → rechazo por fecha; tipo `X` → rechazo por tipo; tipo `e` → rechazo por tipo; línea 19 de `data/marcaciones.csv` (rut vacío) → rechazo por campo obligatorio; línea vacía intermedia no cuenta como leída pero sí desplaza el número de línea.

---

## Fase 6 · Parte 2: acceso a datos e idempotencia (~20 min)
**Objetivo:** resolver trabajadores y duplicados contra la base sin consultas por fila, e insertar todo en una transacción.
**Depende de:** 3 (índice único), 5

- [ ] 6.1 `Importacion/ValidadorContexto` (lógica pura): reglas 4 y 5 sobre catálogos en memoria (diccionario RUT → trabajador, `HashSet` de marcaciones existentes y de las ya aceptadas en el archivo) · `feat`
- [ ] 6.2 Pruebas de reglas 4 y 5 (inexistente, inactivo, otra empresa, duplicado en archivo, mismo RUT con/sin puntos, mismo instante con distinto tipo no es duplicado, duplicado contra BD) · `test` · agente: `tester`
- [ ] 6.3 `Datos/BaseDatosMarcaciones` con Dapper, todo parametrizado: trabajadores por lista de RUT (`WHERE Rut IN @Ruts`), marcaciones existentes de esos trabajadores en el rango de fechas del archivo, inserción de las válidas en una sola transacción · `feat` · revisor: `revisor-pr`

**Checkpoint:** `dotnet test` → 0 fallas. `dotnet build` → 0 advertencias. Revisión con `revisor-pr` → sin hallazgos bloqueantes (cero SQL concatenado).

---

## Fase 7 · Parte 2: orquestación, rechazos.csv, resumen y Program.cs (~20 min)
**Objetivo:** la consola importa el archivo de punta a punta y es idempotente.
**Depende de:** 6, decisiones D4 y D5 (tomadas)

- [ ] 7.1 `Importacion/Importador`: lee → valida (1-3) → carga catálogos → valida (4-5) → inserta → devuelve resumen (leídas, aceptadas, rechazadas) · `feat`
- [ ] 7.2 `Importacion/EscritorRechazos`: `rechazos.csv` con `;` y encabezado `linea;rut;motivo` · `feat`
- [ ] 7.3 `Program.cs`: configuración, ruta desde `args[0]` o `Importacion:RutaArchivo`, resumen en consola, código de salida ≠ 0 en errores de archivo o de base de datos · `feat` · revisor: `revisor-pr`

**Checkpoint:** reiniciar datos y luego:
- 1.ª ejecución `dotnet run --project src/Genera.Marcaciones -- data/marcaciones.csv` → `Leídas: 18 · Aceptadas: 9 · Rechazadas: 9`, exit code 0.
- `rechazos.csv` en la raíz del repo → 9 filas: líneas 7 (duplicado en archivo), 12 (RUT inválido), 13 (inexistente), 14 (inactivo), 15 (otra empresa), 16 (fecha), 17 (tipo), 18 (duplicado en BD), 19 (campo vacío).
- `%SQL% -d PruebaGenera -Q "SELECT COUNT(*) FROM dbo.Marcacion"` → `30`.
- 2.ª ejecución → `Aceptadas: 0`, `Rechazadas: 18`, Marcacion sigue en `30`.
- `dotnet run --project src/Genera.Marcaciones -- no-existe.csv` → mensaje claro y exit code ≠ 0 (`echo %ERRORLEVEL%`).

---

## Fase 8 · README y Parte 3 (~15 min)
**Objetivo:** cualquiera puede preparar la base, ejecutar todo y entender las decisiones leyendo solo el README.
**Depende de:** 2, 3, 7

- [ ] 8.1 Secciones "Preparar la base de datos", "Ejecutar la importación" y "Ejecutar las pruebas" con comandos exactos · `docs`
- [ ] 8.2 "Parte 1": una línea por corrección (H1–H7), índice y antes/después del EXEC · `docs`
- [ ] 8.3 "Parte 2: decisiones": Dapper, `Split`, índice único, orden de validaciones, decisiones D1–D6 · `docs`
- [ ] 8.4 "Mejoras propuestas": estado `Inconsistencia` en el procedimiento (D2) y opción configurable para aceptar `tipo` en minúsculas (D3) · `docs`
- [ ] 8.5 "Parte 3: uso de IA" (≤ 10 líneas: herramienta, dos prompts útiles, una propuesta descartada y por qué, qué se verificó a mano, horas reales) · `docs`

**Checkpoint:** la sección Parte 3 tiene ≤ 10 líneas y los 5 puntos pedidos. Ninguna sección dice `TODO`. `git grep -n -i -E "password|pwd=|user id=|sa;"` → sin resultados.

---

## Fase 9 · Verificación final (~10 min)
**Objetivo:** confirmar que el repositorio corre a la primera en una carpeta limpia.
**Depende de:** 8

- [ ] 9.1 `git clone` del repo en una carpeta temporal, base recreada desde cero y README seguido paso a paso sin atajos · (sin commit, salvo correcciones)
- [ ] 9.2 Corregir lo que falle durante 9.1 · `fix` / `docs`

**Checkpoint:** en la carpeta clonada: `dotnet build` → 0 advertencias; `dotnet test` → 0 fallas; EXEC del 15-09 = tabla de la Fase 2; importación = `18 / 9 / 9` y luego `0` aceptadas. `git status` limpio (rechazos.csv ignorado).

---

## Decisiones tomadas (aprobadas por el usuario)

| # | Decisión | Elegido | Motivo |
|---|---|---|---|
| D1 | Margen de la ventana del turno | **4 h** antes del inicio y después del fin programado | Cubre entradas anticipadas y horas extra; con huecos de 15-16 h entre turnos, no se solapan días consecutivos del mismo turno. |
| D2 | Salida sin entrada en el procedimiento | **`Ausente`, mostrando la Salida, 0.00 h y atraso 0** | El contrato solo admite tres estados; no se oculta la marcación. Se deja un comentario en el SQL con la elección. **Mejora propuesta (README):** un estado `Inconsistencia` para marcaciones incompletas o incoherentes, que requiere ampliar el contrato. |
| D3 | `tipo` en minúsculas | **Rechazar** (solo `E` o `S`) | Regla literal de CLAUDE.md. Evita que `e` y `E` choquen en el índice único (intercalación insensible a mayúsculas) y tumben la transacción. **Mejora propuesta (README):** opción configurable para aceptar minúsculas normalizando a mayúscula. |
| D4 | Rutas relativas | **Relativas al directorio de trabajo** | Funciona con `dotnet run` desde la raíz; `rechazos.csv` queda en la raíz, ya ignorado por git. |
| D5 | `rechazos.csv` sin rechazos | **Se sobrescribe siempre; sin rechazos queda solo el encabezado** | El archivo corresponde siempre a la última ejecución. |
| D6 | Motivos de la regla 4 | **Tres motivos distintos y explicativos** | Quien recibe el archivo sabe qué corregir; se resuelve con la misma consulta. |

### Motivos de rechazo (propuesta de textos, Fase 5.2)
Cada motivo dice qué falló y, cuando aplica, qué se esperaba. `{n}` y `{campo}` se reemplazan por el valor real.

| Regla | Motivo |
|---|---|
| 1 | `Cantidad de columnas inválida: se esperaban 4 y se encontraron {n}` |
| 1 | `Campo obligatorio vacío: {campo}` |
| 2 | `RUT con formato inválido: se esperaba 12345678-5 o 12.345.678-5` |
| 2 | `RUT inválido: el dígito verificador no corresponde` |
| 3 | `Fecha y hora inválida: se esperaba el formato yyyy-MM-dd HH:mm:ss` |
| 3 | `Tipo inválido: debe ser E (entrada) o S (salida) en mayúscula` |
| 3 | `Origen demasiado largo: máximo 20 caracteres, se encontraron {n}` |
| 4 | `Trabajador no registrado: el RUT no existe en la base de datos` |
| 4 | `Trabajador inactivo: no se registran marcaciones de trabajadores inactivos` |
| 4 | `Trabajador de otra empresa: el RUT no pertenece a la empresa {EmpresaId}` |
| 5 | `Marcación duplicada en el archivo: igual a la línea {n}` |
| 5 | `Marcación ya registrada en la base de datos` |

## Fuera de alcance
- **Docker, CI, logging estructurado, inyección de dependencias, EF Core, CsvHelper:** no suman puntos y CLAUDE.md los descarta.
- **Pruebas de integración contra SQL Server:** CLAUDE.md fija pruebas de lógica pura; la parte de datos se verifica con los checkpoints manuales de las Fases 6, 7 y 9.
- **Ventanas solapadas entre turnos distintos en días consecutivos** (por ejemplo, nocturno el 14 y diurno el 15): no ocurre en los datos; se menciona como limitación en el README.
- **Importaciones concurrentes:** el índice único evita duplicados; si dos procesos chocan, la transacción falla completa y se reintenta. No se implementa reintento.
- **Archivos de gran volumen (streaming / bulk copy):** el CSV es pequeño; `SqlBulkCopy` se menciona como mejora, no se implementa.
- **Validar RUT del kit 03:** el propio kit indica que sus DV son ficticios.
- **Múltiples empresas o parámetros por línea de comandos más allá de la ruta:** la empresa sale de `Importacion:EmpresaId`.
