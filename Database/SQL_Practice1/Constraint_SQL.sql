-- 1. Para la tabla DiaSemana, que el atributo día solo acepte valores entre 0 y 6.
ALTER TABLE DiaSemana
ADD CONSTRAINT CK_DiaSemana_Dia CHECK (Dia BETWEEN 0 AND 6);

-- 2. Para la tabla Asignatura que el atributo CodAsignatura solo acepte la entrada si se cumple
-- que los 3 primeros caracteres incluyen letras del alfabeto de la A-Z, los siguientes 3 solo
-- incluyen números del 0 al 9 y el último carácter incluye los valores ‘T’ ó ‘P’. HorasTeoricas
-- más el 75% de HorasPracticas no puede ser mayor que Créditos.
ALTER TABLE Asignatura
ADD CONSTRAINT CK_Asignatura_Cod
CHECK (CodAsignatura COLLATE Latin1_General_100_BIN2
       LIKE '[A-Z][A-Z][A-Z][0-9][0-9][0-9][TP]');

ALTER TABLE Asignatura
ADD CONSTRAINT CK_Asignatura_Horas
CHECK (HorasTeoricas + 0.75 * HorasPracticas <= Creditos);

-- 3. En la tabla Estudiante el atributo Id solo puede permitir caracteres numéricos. Carrera
-- debe contener solo letras del alfabeto. CategoriaPago, puede contener letras ó números
-- del 1 al 9 en la primera posición y solo números en las siguientes. Nacionalidad solo debe
-- permitir letras del alfabeto, por defecto ‘DOM’.
ALTER TABLE Estudiante
ADD CONSTRAINT CK_Estudiante_Id
CHECK (LEN(Id) > 0 AND RTRIM(Id) NOT LIKE '%[^0-9]%');

ALTER TABLE Estudiante
ADD CONSTRAINT CK_Estudiante_Carrera
CHECK (LEN(Carrera) > 0 AND RTRIM(Carrera) NOT LIKE '%[^A-Za-z]%');

ALTER TABLE Estudiante
ADD CONSTRAINT CK_Estudiante_CategoriaPago
CHECK (RTRIM(CategoriaPago) LIKE '[A-Za-z1-9]%'
       AND SUBSTRING(RTRIM(CategoriaPago), 2, 3) NOT LIKE '%[^0-9]%');

ALTER TABLE Estudiante
ADD CONSTRAINT CK_Estudiante_Nacionalidad
CHECK (LEN(Nacionalidad) > 0 AND RTRIM(Nacionalidad) NOT LIKE '%[^A-Za-z]%');

ALTER TABLE Estudiante
ADD CONSTRAINT DF_Estudiante_Nacionalidad DEFAULT 'DOM' FOR Nacionalidad;

-- 4. Para la tabla PeriodoAcademico, que el atributo CodPeriodo solo acepte la entrada si se
-- cumple que los 9 caracteres son valores numéricos, el número compuesto por los
-- primeros cuatro caracteres debe ser menor en 1 al número conformado por los caracteres
-- incluidos desde la posición 5 hasta la 8 y que el carácter 9 solo permita valores del 1 al 3.
-- Ningún período se puede solapar. Es decir, que ninguna fechainicio puede estar incluida
-- entre la fechainicio y fechafin de ningún otro período académico. FechaInicioClases debe
-- ser menor por lo menos en 10 semanas de la Fecha FinClases. FechaInicioClases,
-- FechaFinClases, FechaPrematricula, FechaLimiteRetiro, FechaLimitePublicacionCalif
-- deben estar comprendidas entre FechaInicio y FechaFin. FechaPrematricula debe ser
-- mayor por lo menos 8 semanas de FechaInicioClases, FechaLimiteRetiro debe estar por lo
-- menos 4 semanas antes de FechaFinClases, FechaLimitePublicacionCalif debe ser menor
-- en no más de una semana de FechaFinClases.
ALTER TABLE PeriodoAcademico
ADD CONSTRAINT CK_Periodo_Cod
CHECK (
    CASE WHEN CodPeriodoAcad LIKE '[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9][1-3]'
         THEN CASE WHEN CAST(LEFT(CodPeriodoAcad, 4) AS int) + 1
                         = CAST(SUBSTRING(CodPeriodoAcad, 5, 4) AS int)
                   THEN 1 ELSE 0 END
         ELSE 0 END = 1
);

ALTER TABLE PeriodoAcademico
ADD CONSTRAINT CK_Periodo_Fechas
CHECK (
    FechaInicio < FechaFin

    AND DATEADD(WEEK, 10, FechaInicioClases) <= FechaFinClases

    AND FechaInicioClases             BETWEEN FechaInicio AND FechaFin
    AND FechaFinClases                BETWEEN FechaInicio AND FechaFin
    AND FechaLimitePrematricula       BETWEEN FechaInicio AND FechaFin
    AND FechaLimiteRetiro             BETWEEN FechaInicio AND FechaFin
    AND FechaLimitePublicacionCalif   BETWEEN FechaInicio AND FechaFin

    AND FechaLimitePrematricula >= DATEADD(WEEK, 8, FechaInicioClases)

    AND FechaLimiteRetiro <= DATEADD(WEEK, -4, FechaFinClases)

    AND FechaLimitePublicacionCalif BETWEEN DATEADD(WEEK, -1, FechaFinClases)
                                        AND DATEADD(WEEK, 1, FechaFinClases)
);

CREATE OR ALTER TRIGGER trg_Periodo_NoSolape
ON PeriodoAcademico
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        JOIN PeriodoAcademico p
          ON p.CodPeriodoAcad <> i.CodPeriodoAcad
         AND i.FechaInicio <= p.FechaFin
         AND p.FechaInicio <= i.FechaFin
    )
    BEGIN
        RAISERROR('El periodo academico se solapa con otro periodo existente.', 16, 1);
        ROLLBACK TRANSACTION;
    END
END;

-- 5. Crear los índices: Nombre1+Nombre2, Nombre1+Apellido1,
-- Nombre1+Nombre2+Apellido1+Apellido2 en estudiante.
CREATE NONCLUSTERED INDEX IX_Estudiante_Nombre1_Nombre2
ON Estudiante (Nombre1, Nombre2);

CREATE NONCLUSTERED INDEX IX_Estudiante_Nombre1_Apellido1
ON Estudiante (Nombre1, Apellido1);

CREATE NONCLUSTERED INDEX IX_Estudiante_NombreCompleto
ON Estudiante (Nombre1, Nombre2, Apellido1, Apellido2);
