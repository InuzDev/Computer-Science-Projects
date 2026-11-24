CREATE OR ALTER PROCEDURE dbo.sp_BloqueosExclusivos
    @EliminarBloqueo BIT = 0
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @dbid INT = DB_ID();

    SELECT
        session.session_id,
        session.login_name,
        session.nt_domain,
        session.nt_user_name,
        session.host_name,
        session.program_name,
        session.status,
        session.login_time, COUNT(*) AS total_bloqueos_X, SUM(CASE WHEN lock.resource_type = 'DATABASE' THEN 1 ELSE 0 END) AS bloqueos_X_a_nivel_BD
    INTO #Bloqueadores
    FROM sys.dm_tran_locks AS lock
    INNER JOIN sys.dm_exec_sessions AS session
            ON session.session_id = l.request_session_id
    WHERE lock.resource_database_id = @dbid
      AND lock.request_mode   = 'X'
      AND lock.request_status = 'GRANT'
      AND session.is_user_process = 1
      AND session.session_id <> @@SPID
    GROUP BY session.session_id, session.login_name, session.nt_domain, session.nt_user_name,
             session.host_name, session.program_name, session.status, session.login_time;

    IF NOT EXISTS (SELECT 1 FROM #Bloqueadores)
    BEGIN
        PRINT 'No hay usuarios con bloqueos exclusivos sobre la base de datos '
              + DB_NAME() + '.';
        DROP TABLE #Bloqueadores;
        RETURN;
    END;

    SELECT * FROM #Bloqueadores ORDER BY total_bloqueos_X DESC;

    IF @EliminarBloqueo = 1
    BEGIN
        DECLARE @spid INT, @login NVARCHAR(128), @sql NVARCHAR(50);

        DECLARE cur CURSOR LOCAL FAST_FORWARD FOR
            SELECT session_id, login_name FROM #Bloqueadores;

        OPEN cur;
        FETCH NEXT FROM cur INTO @spid, @login;

        WHILE @@FETCH_STATUS = 0
        BEGIN
            BEGIN TRY
                SET @sql = N'KILL ' + CAST(@spid AS NVARCHAR(10));
                EXEC (@sql);
                PRINT 'Sesion ' + CAST(@spid AS VARCHAR(10))
                      + ' del usuario ' + @login + ' eliminada.';
            END TRY
            BEGIN CATCH
                PRINT 'No se pudo eliminar la sesion ' + CAST(@spid AS VARCHAR(10))
                      + ': ' + ERROR_MESSAGE();
            END CATCH;

            FETCH NEXT FROM cur INTO @spid, @login;
        END;

        CLOSE cur;
        DEALLOCATE cur;
    END;

    DROP TABLE #Bloqueadores;
END;
GO
