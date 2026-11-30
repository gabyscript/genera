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

## Parte 2: decisiones

TODO

## Parte 3: uso de IA

TODO
