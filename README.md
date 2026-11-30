# Prueba técnica Genera: importación de marcaciones

## Requisitos

- .NET 8 SDK
- SQL Server 2016+ (LocalDB por defecto)

## Preparar la base de datos

TODO

## Ejecutar la importación

TODO

## Ejecutar las pruebas

TODO

## Parte 1: correcciones al procedimiento

TODO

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

## Parte 2: decisiones

TODO

## Parte 3: uso de IA

TODO
