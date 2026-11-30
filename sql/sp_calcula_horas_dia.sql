-- Prueba técnica Genera · Kit 02: procedimiento corregido
--
-- Correcciones (qué estaba mal → qué se cambió):
--   1. Ausentes omitidos: el filtro de fecha sobre Marcacion en el WHERE convertía el LEFT JOIN en INNER JOIN → OUTER APPLY.
--   2. Turno nocturno mal calculado: se agrupaba por día calendario → ventana alrededor del turno programado (±4 h).
--   3. Filtro no sargable: CONVERT sobre FechaHora impedía usar índices → rango directo sobre FechaHora.
--   4. Atraso negativo y erróneo en turno nocturno: comparaba solo TIME → contra el inicio programado completo, mínimo 0.
--   5. NULL en HorasTrabajadas y AtrasoMin: el contrato pide 0 → ISNULL y CASE con 0 por defecto.
--   6. Salida sin entrada sin regla explícita → Ausente mostrando la Salida (el contrato no admite otro estado).
--   7. Horas con DATEDIFF(MINUTE) contaban cambios de minuto y no tiempo transcurrido → DATEDIFF(SECOND) / 3600.
--
-- Contrato de salida (NO cambiar nombres ni tipos de columna):
--   TrabajadorId INT · Rut · Nombre · Turno · Entrada DATETIME2 · Salida DATETIME2
--   HorasTrabajadas DECIMAL(5,2) (0.00 si falta entrada o salida) · AtrasoMin INT (0 si no hay atraso) · Estado ('Completo' | 'Sin salida' | 'Ausente')
-- Debe listar a TODOS los trabajadores activos de la empresa que tengan turno asignado ese día, incluidos los ausentes.
-- Prueba: EXEC dbo.sp_calcula_horas_dia @EmpresaId = 1, @Fecha = '2026-09-15';

-- Índice único (TrabajadorId, FechaHora, Tipo):
--   · Procedimiento: seek por trabajador y rango de FechaHora; incluye Tipo, así que cubre la consulta sin ir a la tabla.
--   · Importador (Parte 2): impide insertar dos veces la misma marcación, lo que asegura la idempotencia.
-- Se crea solo si no existe para que el script se pueda ejecutar más de una vez.
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE object_id = OBJECT_ID('dbo.Marcacion') AND name = 'UX_Marcacion_Trabajador_FechaHora_Tipo')
    CREATE UNIQUE NONCLUSTERED INDEX UX_Marcacion_Trabajador_FechaHora_Tipo
        ON dbo.Marcacion (TrabajadorId, FechaHora, Tipo);
GO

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
    -- 4 h cubren entradas anticipadas y horas extra. Es variable local y no parámetro para no cambiar la firma.
    DECLARE @MargenVentanaHoras INT = 4;

    SELECT
        t.TrabajadorId,
        t.Rut,
        t.Nombre,
        tu.Nombre AS Turno,
        marcas.Entrada,
        marcas.Salida,
        -- Segundos y no minutos: DATEDIFF(MINUTE) cuenta cambios de minuto y no el tiempo transcurrido.
        ISNULL(CAST(DATEDIFF(SECOND, marcas.Entrada, marcas.Salida) / 3600.0 AS DECIMAL(5,2)), 0) AS HorasTrabajadas,
        -- Contra el inicio programado con fecha completa (válido en turnos nocturnos); una entrada anticipada es atraso 0.
        CASE WHEN marcas.Entrada > programado.InicioTurno
             THEN DATEDIFF(MINUTE, programado.InicioTurno, marcas.Entrada)
             ELSE 0
        END AS AtrasoMin,
        CASE
            -- Salida sin entrada: el contrato solo admite tres estados, así que se informa Ausente con 0.00 h, pero se
            -- muestra la Salida para no ocultar la marcación. Mejora propuesta: un estado 'Inconsistencia' (ver README).
            WHEN marcas.Entrada IS NULL THEN 'Ausente'
            WHEN marcas.Salida  IS NULL THEN 'Sin salida'
            ELSE 'Completo'
        END AS Estado
    FROM dbo.Trabajador t
    INNER JOIN dbo.TrabajadorTurno tt ON tt.TrabajadorId = t.TrabajadorId AND tt.Fecha = @Fecha
    INNER JOIN dbo.Turno tu           ON tu.TurnoId = tt.TurnoId
    -- Inicio y fin como fecha y hora completas: el fin pasa al día siguiente si el turno cruza medianoche.
    CROSS APPLY (
        SELECT
            DATEADD(SECOND, DATEDIFF(SECOND, CAST('00:00' AS TIME(0)), tu.HoraEntrada), CAST(@Fecha AS DATETIME2(0))) AS InicioTurno,
            DATEADD(SECOND, DATEDIFF(SECOND, CAST('00:00' AS TIME(0)), tu.HoraSalida),
                    DATEADD(DAY, CAST(tu.CruzaMedianoche AS INT), CAST(@Fecha AS DATETIME2(0)))) AS FinTurno
    ) programado
    -- OUTER APPLY devuelve siempre una fila (con NULL si no hay marcaciones), así los ausentes siguen en el resultado.
    OUTER APPLY (
        -- Primera entrada y última salida: las marcaciones repetidas (doble entrada) no alteran el cálculo.
        SELECT
            MIN(CASE WHEN mc.Tipo = 'E' THEN mc.FechaHora END) AS Entrada,
            MAX(CASE WHEN mc.Tipo = 'S' THEN mc.FechaHora END) AS Salida
        FROM dbo.Marcacion mc
        -- Rango directo sobre FechaHora (sargable): permite un seek sobre el índice (TrabajadorId, FechaHora, Tipo).
        WHERE mc.TrabajadorId = t.TrabajadorId
          AND mc.FechaHora >= DATEADD(HOUR, -@MargenVentanaHoras, programado.InicioTurno)
          AND mc.FechaHora <  DATEADD(HOUR,  @MargenVentanaHoras, programado.FinTurno)
          -- La entrada solo cuenta antes del fin programado y la salida solo después del inicio: si cambia el turno
          -- entre días (nocturno seguido de diurno) las ventanas se solapan y no deben tomarse marcaciones del turno vecino.
          AND (   (mc.Tipo = 'E' AND mc.FechaHora < programado.FinTurno)
               OR (mc.Tipo = 'S' AND mc.FechaHora > programado.InicioTurno))
    ) marcas
    WHERE t.EmpresaId = @EmpresaId
      AND t.Activo = 1
    ORDER BY t.Nombre;
END
GO
