-- Prueba técnica Genera · Kit 02: procedimiento a revisar
-- Contrato de salida (NO cambiar nombres ni tipos de columna):
--   TrabajadorId INT · Rut · Nombre · Turno · Entrada DATETIME2 · Salida DATETIME2
--   HorasTrabajadas DECIMAL(5,2) (0.00 si falta entrada o salida) · AtrasoMin INT (0 si no hay atraso) · Estado ('Completo' | 'Sin salida' | 'Ausente')
-- Debe listar a TODOS los trabajadores activos de la empresa que tengan turno asignado ese día, incluidos los ausentes.
-- Prueba: EXEC dbo.sp_calcula_horas_dia @EmpresaId = 1, @Fecha = '2026-09-15';

IF OBJECT_ID('dbo.sp_calcula_horas_dia','P') IS NOT NULL DROP PROCEDURE dbo.sp_calcula_horas_dia;
GO
CREATE PROCEDURE dbo.sp_calcula_horas_dia
    @EmpresaId INT,
    @Fecha     DATE
AS
BEGIN
    SET NOCOUNT ON;

    -- Las marcaciones se buscan alrededor del turno programado y no por día calendario:
    -- así un turno nocturno (22:00 a 06:00) toma su salida del día siguiente y no la del turno anterior.
    -- 4 h cubren entradas anticipadas y horas extra sin alcanzar el turno del día siguiente (hay 15-16 h entre turnos).
    -- Es variable local y no parámetro para no cambiar la firma del procedimiento.
    DECLARE @MargenVentanaHoras INT = 4;

    SELECT
        t.TrabajadorId,
        t.Rut,
        t.Nombre,
        tu.Nombre AS Turno,
        m.Entrada,
        m.Salida,
        -- Contrato: 0.00 si falta entrada o salida (antes quedaba NULL).
        ISNULL(CAST(DATEDIFF(MINUTE, m.Entrada, m.Salida) / 60.0 AS DECIMAL(5,2)), 0) AS HorasTrabajadas,
        -- Se compara contra el inicio programado con fecha completa y no solo contra la hora (TIME), que fallaba en turnos
        -- nocturnos; una entrada anticipada no es atraso negativo (antes Ana daba -2) y sin entrada el atraso es 0 (antes NULL).
        CASE WHEN m.Entrada > p.InicioTurno THEN DATEDIFF(MINUTE, p.InicioTurno, m.Entrada) ELSE 0 END AS AtrasoMin,
        CASE
            -- Salida sin entrada: el contrato solo admite tres estados, así que se informa Ausente con 0.00 h, pero se
            -- muestra la Salida para no ocultar la marcación. Mejora propuesta: un estado 'Inconsistencia' (ver README).
            WHEN m.Entrada IS NULL THEN 'Ausente'
            WHEN m.Salida  IS NULL THEN 'Sin salida'
            ELSE 'Completo'
        END AS Estado
    FROM dbo.Trabajador t
    INNER JOIN dbo.TrabajadorTurno tt ON tt.TrabajadorId = t.TrabajadorId AND tt.Fecha = @Fecha
    INNER JOIN dbo.Turno tu           ON tu.TurnoId = tt.TurnoId
    -- Inicio y fin programados como fecha y hora completas (el fin pasa al día siguiente si el turno cruza medianoche).
    -- Se calculan una sola vez por fila para reutilizarlos en la ventana.
    CROSS APPLY (
        SELECT
            DATEADD(SECOND, DATEDIFF(SECOND, CAST('00:00' AS TIME(0)), tu.HoraEntrada), CAST(@Fecha AS DATETIME2(0))) AS InicioTurno,
            DATEADD(SECOND, DATEDIFF(SECOND, CAST('00:00' AS TIME(0)), tu.HoraSalida),
                    DATEADD(DAY, CAST(tu.CruzaMedianoche AS INT), CAST(@Fecha AS DATETIME2(0)))) AS FinTurno
    ) p
    -- OUTER APPLY devuelve siempre una fila (con NULL si no hay marcaciones), así los ausentes siguen en el resultado.
    -- Antes, filtrar la tabla del LEFT JOIN en el WHERE lo convertía en INNER JOIN y los ausentes desaparecían.
    -- Primera entrada y última salida de la ventana: las marcaciones repetidas (doble entrada) no alteran el cálculo.
    OUTER APPLY (
        SELECT
            MIN(CASE WHEN mm.Tipo = 'E' THEN mm.FechaHora END) AS Entrada,
            MAX(CASE WHEN mm.Tipo = 'S' THEN mm.FechaHora END) AS Salida
        FROM dbo.Marcacion mm
        -- Rango directo sobre FechaHora (sargable): puede usar un índice por (TrabajadorId, FechaHora).
        -- Antes, CONVERT(VARCHAR, FechaHora, 112) aplicaba una función a la columna y obligaba a leer todas sus filas.
        WHERE mm.TrabajadorId = t.TrabajadorId
          AND mm.FechaHora >= DATEADD(HOUR, -@MargenVentanaHoras, p.InicioTurno)
          AND mm.FechaHora <  DATEADD(HOUR,  @MargenVentanaHoras, p.FinTurno)
    ) m
    WHERE t.EmpresaId = @EmpresaId
      AND t.Activo = 1
    ORDER BY t.Nombre;
END
GO
