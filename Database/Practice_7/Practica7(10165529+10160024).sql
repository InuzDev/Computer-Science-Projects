CREATE OR ALTER PROCEDURE dbo.usp_HorarioEstudiante
    @Id              char(8),
    @CodPeriodoAcad  char(9)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT
        'Estudiante: ' + RTRIM(e.Id) + ' '
            + RTRIM(e.Nombre1) + ' '
            + ISNULL(LEFT(NULLIF(RTRIM(e.Nombre2), ''), 1) + '. ', '')
            + RTRIM(e.Apellido1) + ' '
            + ISNULL(LEFT(NULLIF(RTRIM(e.Apellido2), ''), 1) + '.', '') AS Estudiante,
        RTRIM(e.Carrera)                      AS Carrera,
        'Período: ' + RTRIM(p.Descripcion)    AS Periodo
    FROM dbo.Estudiante e
    CROSS JOIN dbo.PeriodoAcademico p
    WHERE e.Id = @Id
      AND p.CodPeriodoAcad = @CodPeriodoAcad;

    ;WITH Horas AS (
        SELECT DATEADD(HOUR, v.n, CAST('00:00' AS time(0))) AS Hora
        FROM (VALUES (7),(8),(9),(10),(11),(12),(13),(14),
                     (15),(16),(17),(18),(19),(20),(21),(22)) AS v(n)
    ),
    Clases AS (
        SELECT
            gh.Dia,
            gh.HoraInicial,
            gh.HoraFinal,
            RTRIM(gh.CodAsignatura) + '-' + RTRIM(gh.NumGrupo) AS Codigo
        FROM dbo.Inscripcion i
        JOIN dbo.GrupoHorario gh
          ON  gh.CodPeriodoAcad = i.CodPeriodoAcad
          AND gh.CodAsignatura  = i.CodAsignatura
          AND gh.NumGrupo       = i.NumGrupo
        WHERE i.Id = @Id
          AND i.CodPeriodoAcad = @CodPeriodoAcad
    )
    SELECT
        LEFT(CONVERT(varchar(8), h.Hora, 108), 5) AS [Hora/Día],
        ISNULL(STRING_AGG(CASE WHEN c.Dia = 1 THEN c.Codigo END, ' / '), '') AS Lunes,
        ISNULL(STRING_AGG(CASE WHEN c.Dia = 2 THEN c.Codigo END, ' / '), '') AS Martes,
        ISNULL(STRING_AGG(CASE WHEN c.Dia = 3 THEN c.Codigo END, ' / '), '') AS Miércoles,
        ISNULL(STRING_AGG(CASE WHEN c.Dia = 4 THEN c.Codigo END, ' / '), '') AS Jueves,
        ISNULL(STRING_AGG(CASE WHEN c.Dia = 5 THEN c.Codigo END, ' / '), '') AS Viernes,
        ISNULL(STRING_AGG(CASE WHEN c.Dia = 6 THEN c.Codigo END, ' / '), '') AS Sábado
    FROM Horas h
    LEFT JOIN Clases c
      ON  c.HoraInicial < DATEADD(HOUR, 1, h.Hora)
      AND c.HoraFinal   > h.Hora
    GROUP BY h.Hora
    ORDER BY h.Hora;
END
GO
