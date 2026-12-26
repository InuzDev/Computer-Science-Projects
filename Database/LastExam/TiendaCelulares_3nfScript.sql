/* Tienda de equipos celulares - Modelo 3NF
   Fuente: Normalizacion - Base de datos ; Parcial 3(1).drawio
   SQL Server / SSMS. Solo estructura: no contiene INSERT ni datos de catalogo.
   Ejecutar en una base nueva. No elimina bases ni tablas existentes.
   Porcentajes en escala 0 a 100; importes DECIMAL(18,2).
*/

-- Didn't work well, I failed the class. Expecting a simplier exam, yet I didn't expect to get a real life example.
USE master;
GO
IF DB_ID(N'TiendaCelulares') IS NULL
    CREATE DATABASE TiendaCelulares;
GO
USE TiendaCelulares;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
-- Si ya existen tablas, no continuar: evita sobrescribir un esquema existente.
IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
    THROW 50000, 'La base ya contiene tablas. Use una base vacia.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

-- TipoDocumento
CREATE TABLE dbo.[TipoDocumento] (
    [IdTipoDocumento] INT IDENTITY(1,1) NOT NULL,
    [TipoDocumento] NVARCHAR(50) NOT NULL,
    CONSTRAINT PK_TipoDocumento PRIMARY KEY ([IdTipoDocumento]),
    CONSTRAINT UQ_TipoDocumento_TipoDocumento UNIQUE ([TipoDocumento])
);

-- TipoContacto
CREATE TABLE dbo.[TipoContacto] (
    [IdTipoContacto] INT IDENTITY(1,1) NOT NULL,
    [TipoContacto] NVARCHAR(50) NOT NULL,
    CONSTRAINT PK_TipoContacto PRIMARY KEY ([IdTipoContacto]),
    CONSTRAINT UQ_TipoContacto_TipoContacto UNIQUE ([TipoContacto])
);

-- Banco
CREATE TABLE dbo.[Banco] (
    [IdBanco] INT IDENTITY(1,1) NOT NULL,
    [NombreBanco] NVARCHAR(100) NOT NULL,
    CONSTRAINT PK_Banco PRIMARY KEY ([IdBanco]),
    CONSTRAINT UQ_Banco_NombreBanco UNIQUE ([NombreBanco])
);

-- AreaTrabajo
CREATE TABLE dbo.[AreaTrabajo] (
    [IdAreaTrabajo] INT IDENTITY(1,1) NOT NULL,
    [NombreArea] NVARCHAR(100) NOT NULL,
    [TelefonoArea] VARCHAR(30) NULL,
    CONSTRAINT PK_AreaTrabajo PRIMARY KEY ([IdAreaTrabajo]),
    CONSTRAINT UQ_AreaTrabajo_NombreArea UNIQUE ([NombreArea])
);

-- Puesto
CREATE TABLE dbo.[Puesto] (
    [IdPuesto] INT IDENTITY(1,1) NOT NULL,
    [NombrePuesto] NVARCHAR(100) NOT NULL,
    CONSTRAINT PK_Puesto PRIMARY KEY ([IdPuesto]),
    CONSTRAINT UQ_Puesto_NombrePuesto UNIQUE ([NombrePuesto])
);

-- Trabajo
CREATE TABLE dbo.[Trabajo] (
    [IdTrabajo] INT IDENTITY(1,1) NOT NULL,
    [IdAreaTrabajo] INT NOT NULL,
    [IdPuesto] INT NOT NULL,
    CONSTRAINT PK_Trabajo PRIMARY KEY ([IdTrabajo]),
    CONSTRAINT FK_Trabajo_IdAreaTrabajo FOREIGN KEY ([IdAreaTrabajo]) REFERENCES dbo.[AreaTrabajo] ([IdAreaTrabajo]),
    CONSTRAINT FK_Trabajo_IdPuesto FOREIGN KEY ([IdPuesto]) REFERENCES dbo.[Puesto] ([IdPuesto]),
    CONSTRAINT UQ_Trabajo_Regla1 UNIQUE (IdAreaTrabajo, IdPuesto)
);

-- Empleado
CREATE TABLE dbo.[Empleado] (
    [IdEmpleado] INT IDENTITY(1,1) NOT NULL,
    [NombreEmpleado] NVARCHAR(150) NOT NULL,
    [IdTipoDocumento] INT NOT NULL,
    [NumeroDocumento] VARCHAR(40) NOT NULL,
    [FechaIngreso] DATE NOT NULL,
    [FechaNacimiento] DATE NOT NULL,
    CONSTRAINT PK_Empleado PRIMARY KEY ([IdEmpleado]),
    CONSTRAINT FK_Empleado_IdTipoDocumento FOREIGN KEY ([IdTipoDocumento]) REFERENCES dbo.[TipoDocumento] ([IdTipoDocumento]),
    CONSTRAINT UQ_Empleado_Regla1 UNIQUE (IdTipoDocumento, NumeroDocumento),
    CONSTRAINT CK_Empleado_Regla2 CHECK (FechaNacimiento < FechaIngreso)
);

-- ContactoEmpleado
CREATE TABLE dbo.[ContactoEmpleado] (
    [IdContacto] INT IDENTITY(1,1) NOT NULL,
    [IdEmpleado] INT NOT NULL,
    [IdTipoContacto] INT NOT NULL,
    [Contacto] NVARCHAR(255) NOT NULL,
    CONSTRAINT PK_ContactoEmpleado PRIMARY KEY ([IdContacto]),
    CONSTRAINT FK_ContactoEmpleado_IdEmpleado FOREIGN KEY ([IdEmpleado]) REFERENCES dbo.[Empleado] ([IdEmpleado]),
    CONSTRAINT FK_ContactoEmpleado_IdTipoContacto FOREIGN KEY ([IdTipoContacto]) REFERENCES dbo.[TipoContacto] ([IdTipoContacto]),
    CONSTRAINT UQ_ContactoEmpleado_Regla1 UNIQUE (IdEmpleado, IdTipoContacto, Contacto)
);

-- HistorialLaboral
CREATE TABLE dbo.[HistorialLaboral] (
    [IdHistorial] INT IDENTITY(1,1) NOT NULL,
    [IdEmpleado] INT NOT NULL,
    [IdSupervisor] INT NULL,
    [IdTrabajo] INT NOT NULL,
    [Salario] DECIMAL(18,2) NOT NULL,
    [FechaInicio] DATE NOT NULL,
    [FechaFin] DATE NULL,
    CONSTRAINT PK_HistorialLaboral PRIMARY KEY ([IdHistorial]),
    CONSTRAINT FK_HistorialLaboral_IdEmpleado FOREIGN KEY ([IdEmpleado]) REFERENCES dbo.[Empleado] ([IdEmpleado]),
    CONSTRAINT FK_HistorialLaboral_IdSupervisor FOREIGN KEY ([IdSupervisor]) REFERENCES dbo.[Empleado] ([IdEmpleado]),
    CONSTRAINT FK_HistorialLaboral_IdTrabajo FOREIGN KEY ([IdTrabajo]) REFERENCES dbo.[Trabajo] ([IdTrabajo]),
    CONSTRAINT CK_HistorialLaboral_Salario CHECK ([Salario] >= 0),
    CONSTRAINT UQ_HistorialLaboral_Regla1 UNIQUE (IdEmpleado, FechaInicio),
    CONSTRAINT CK_HistorialLaboral_Regla2 CHECK (FechaFin IS NULL OR FechaFin >= FechaInicio),
    CONSTRAINT CK_HistorialLaboral_Regla3 CHECK (IdSupervisor IS NULL OR IdSupervisor <> IdEmpleado)
);

-- CuentaNomina
CREATE TABLE dbo.[CuentaNomina] (
    [IdCuentaNomina] INT IDENTITY(1,1) NOT NULL,
    [IdEmpleado] INT NOT NULL,
    [IdBanco] INT NOT NULL,
    [NumeroCuenta] VARCHAR(40) NOT NULL,
    [CuentaPrincipal] BIT NOT NULL CONSTRAINT DF_CuentaNomina_CuentaPrincipal DEFAULT (0),
    CONSTRAINT PK_CuentaNomina PRIMARY KEY ([IdCuentaNomina]),
    CONSTRAINT FK_CuentaNomina_IdEmpleado FOREIGN KEY ([IdEmpleado]) REFERENCES dbo.[Empleado] ([IdEmpleado]),
    CONSTRAINT FK_CuentaNomina_IdBanco FOREIGN KEY ([IdBanco]) REFERENCES dbo.[Banco] ([IdBanco]),
    CONSTRAINT UQ_CuentaNomina_Regla1 UNIQUE (IdBanco, NumeroCuenta)
);

-- Cliente
CREATE TABLE dbo.[Cliente] (
    [IdCliente] INT IDENTITY(1,1) NOT NULL,
    [NombreCliente] NVARCHAR(150) NOT NULL,
    CONSTRAINT PK_Cliente PRIMARY KEY ([IdCliente])
);

-- ContactoCliente
CREATE TABLE dbo.[ContactoCliente] (
    [IdContacto] INT IDENTITY(1,1) NOT NULL,
    [IdCliente] INT NOT NULL,
    [IdTipoContacto] INT NOT NULL,
    [Contacto] NVARCHAR(255) NOT NULL,
    CONSTRAINT PK_ContactoCliente PRIMARY KEY ([IdContacto]),
    CONSTRAINT FK_ContactoCliente_IdCliente FOREIGN KEY ([IdCliente]) REFERENCES dbo.[Cliente] ([IdCliente]),
    CONSTRAINT FK_ContactoCliente_IdTipoContacto FOREIGN KEY ([IdTipoContacto]) REFERENCES dbo.[TipoContacto] ([IdTipoContacto]),
    CONSTRAINT UQ_ContactoCliente_Regla1 UNIQUE (IdCliente, IdTipoContacto, Contacto)
);

-- EquipoCliente
CREATE TABLE dbo.[EquipoCliente] (
    [IdEquipoCliente] INT IDENTITY(1,1) NOT NULL,
    [IdCliente] INT NOT NULL,
    [Marca] NVARCHAR(80) NOT NULL,
    [Modelo] NVARCHAR(100) NOT NULL,
    [IMEI] VARCHAR(20) NULL,
    [Descripcion] NVARCHAR(500) NULL,
    CONSTRAINT PK_EquipoCliente PRIMARY KEY ([IdEquipoCliente]),
    CONSTRAINT FK_EquipoCliente_IdCliente FOREIGN KEY ([IdCliente]) REFERENCES dbo.[Cliente] ([IdCliente])
);

-- TipoServicio
CREATE TABLE dbo.[TipoServicio] (
    [IdTipoServicio] INT IDENTITY(1,1) NOT NULL,
    [NombreServicio] NVARCHAR(100) NOT NULL,
    [Descripcion] NVARCHAR(500) NULL,
    CONSTRAINT PK_TipoServicio PRIMARY KEY ([IdTipoServicio]),
    CONSTRAINT UQ_TipoServicio_NombreServicio UNIQUE ([NombreServicio])
);

-- Fase
CREATE TABLE dbo.[Fase] (
    [IdTipoFase] INT IDENTITY(1,1) NOT NULL,
    [Fase] NVARCHAR(100) NOT NULL,
    [Descripcion] NVARCHAR(500) NULL,
    CONSTRAINT PK_Fase PRIMARY KEY ([IdTipoFase]),
    CONSTRAINT UQ_Fase_Fase UNIQUE ([Fase])
);

-- TipoItem
CREATE TABLE dbo.[TipoItem] (
    [IdTipoItem] INT IDENTITY(1,1) NOT NULL,
    [TipoItem] NVARCHAR(50) NOT NULL,
    CONSTRAINT PK_TipoItem PRIMARY KEY ([IdTipoItem]),
    CONSTRAINT UQ_TipoItem_TipoItem UNIQUE ([TipoItem])
);

-- ItemFacturable
CREATE TABLE dbo.[ItemFacturable] (
    [IdItem] INT IDENTITY(1,1) NOT NULL,
    [IdTipoItem] INT NOT NULL,
    CONSTRAINT PK_ItemFacturable PRIMARY KEY ([IdItem]),
    CONSTRAINT FK_ItemFacturable_IdTipoItem FOREIGN KEY ([IdTipoItem]) REFERENCES dbo.[TipoItem] ([IdTipoItem])
);

-- EquipoVenta
CREATE TABLE dbo.[EquipoVenta] (
    [IdEquipo] INT IDENTITY(1,1) NOT NULL,
    [IdItem] INT NOT NULL,
    [DescripcionEquipo] NVARCHAR(255) NOT NULL,
    [PrecioAdquisicion] DECIMAL(18,2) NOT NULL,
    [PrecioVenta] DECIMAL(18,2) NOT NULL,
    [CantidadExistencia] INT NOT NULL,
    [PorcentajeComision] DECIMAL(5,2) NOT NULL,
    CONSTRAINT PK_EquipoVenta PRIMARY KEY ([IdEquipo]),
    CONSTRAINT UQ_EquipoVenta_IdItem UNIQUE ([IdItem]),
    CONSTRAINT FK_EquipoVenta_IdItem FOREIGN KEY ([IdItem]) REFERENCES dbo.[ItemFacturable] ([IdItem]),
    CONSTRAINT CK_EquipoVenta_PrecioAdquisicion CHECK ([PrecioAdquisicion] >= 0),
    CONSTRAINT CK_EquipoVenta_PrecioVenta CHECK ([PrecioVenta] >= 0),
    CONSTRAINT CK_EquipoVenta_CantidadExistencia CHECK ([CantidadExistencia] >= 0),
    CONSTRAINT CK_EquipoVenta_PorcentajeComision CHECK ([PorcentajeComision] BETWEEN 0 AND 100)
);

-- Pieza
CREATE TABLE dbo.[Pieza] (
    [IdPieza] INT IDENTITY(1,1) NOT NULL,
    [IdItem] INT NOT NULL,
    [DescripcionPieza] NVARCHAR(255) NOT NULL,
    [PrecioAdquisicion] DECIMAL(18,2) NOT NULL,
    [PrecioVenta] DECIMAL(18,2) NOT NULL,
    [CantidadExistencia] INT NOT NULL,
    [PorcentajeComision] DECIMAL(5,2) NOT NULL,
    CONSTRAINT PK_Pieza PRIMARY KEY ([IdPieza]),
    CONSTRAINT UQ_Pieza_IdItem UNIQUE ([IdItem]),
    CONSTRAINT FK_Pieza_IdItem FOREIGN KEY ([IdItem]) REFERENCES dbo.[ItemFacturable] ([IdItem]),
    CONSTRAINT CK_Pieza_PrecioAdquisicion CHECK ([PrecioAdquisicion] >= 0),
    CONSTRAINT CK_Pieza_PrecioVenta CHECK ([PrecioVenta] >= 0),
    CONSTRAINT CK_Pieza_CantidadExistencia CHECK ([CantidadExistencia] >= 0),
    CONSTRAINT CK_Pieza_PorcentajeComision CHECK ([PorcentajeComision] BETWEEN 0 AND 100)
);

-- TipoCaracteristica
CREATE TABLE dbo.[TipoCaracteristica] (
    [IdTipoCaracteristica] INT IDENTITY(1,1) NOT NULL,
    [TipoCaracteristica] NVARCHAR(100) NOT NULL,
    CONSTRAINT PK_TipoCaracteristica PRIMARY KEY ([IdTipoCaracteristica]),
    CONSTRAINT UQ_TipoCaracteristica_TipoCaracteristica UNIQUE ([TipoCaracteristica])
);

-- EquipoCaracteristica
CREATE TABLE dbo.[EquipoCaracteristica] (
    [IdEquipoCaracteristica] INT IDENTITY(1,1) NOT NULL,
    [IdEquipo] INT NOT NULL,
    [IdTipoCaracteristica] INT NOT NULL,
    [Caracteristica] NVARCHAR(255) NOT NULL,
    CONSTRAINT PK_EquipoCaracteristica PRIMARY KEY ([IdEquipoCaracteristica]),
    CONSTRAINT FK_EquipoCaracteristica_IdEquipo FOREIGN KEY ([IdEquipo]) REFERENCES dbo.[EquipoVenta] ([IdEquipo]),
    CONSTRAINT FK_EquipoCaracteristica_IdTipoCaracteristica FOREIGN KEY ([IdTipoCaracteristica]) REFERENCES dbo.[TipoCaracteristica] ([IdTipoCaracteristica]),
    CONSTRAINT UQ_EquipoCaracteristica_Regla1 UNIQUE (IdEquipo, IdTipoCaracteristica)
);

-- Servicio
CREATE TABLE dbo.[Servicio] (
    [IdServicio] INT IDENTITY(1,1) NOT NULL,
    [IdEquipoCliente] INT NOT NULL,
    [IdTipoServicio] INT NOT NULL,
    [IdItem] INT NOT NULL,
    [FechaSolicitudDiagnostico] DATETIME2(0) NOT NULL,
    [FechaSolicitudServicio] DATETIME2(0) NULL,
    [FechaFinalizacion] DATETIME2(0) NULL,
    [ComentarioServicio] NVARCHAR(1000) NULL,
    [CostoServicio] DECIMAL(18,2) NULL,
    CONSTRAINT PK_Servicio PRIMARY KEY ([IdServicio]),
    CONSTRAINT FK_Servicio_IdEquipoCliente FOREIGN KEY ([IdEquipoCliente]) REFERENCES dbo.[EquipoCliente] ([IdEquipoCliente]),
    CONSTRAINT FK_Servicio_IdTipoServicio FOREIGN KEY ([IdTipoServicio]) REFERENCES dbo.[TipoServicio] ([IdTipoServicio]),
    CONSTRAINT UQ_Servicio_IdItem UNIQUE ([IdItem]),
    CONSTRAINT FK_Servicio_IdItem FOREIGN KEY ([IdItem]) REFERENCES dbo.[ItemFacturable] ([IdItem]),
    CONSTRAINT CK_Servicio_CostoServicio CHECK ([CostoServicio] >= 0),
    CONSTRAINT CK_Servicio_Regla1 CHECK (FechaSolicitudServicio IS NULL OR FechaSolicitudServicio >= FechaSolicitudDiagnostico),
    CONSTRAINT CK_Servicio_Regla2 CHECK (FechaFinalizacion IS NULL OR (FechaSolicitudServicio IS NOT NULL AND FechaFinalizacion >= FechaSolicitudServicio))
);

-- EjecucionServicio
CREATE TABLE dbo.[EjecucionServicio] (
    [IdEjecucion] INT IDENTITY(1,1) NOT NULL,
    [IdServicio] INT NOT NULL,
    [IdEmpleado] INT NOT NULL,
    [IdTipoFase] INT NOT NULL,
    [NumeroSecuencia] INT NOT NULL,
    [ComentarioEmpleado] NVARCHAR(1000) NULL,
    [FechaHoraInicio] DATETIME2(0) NOT NULL,
    [FechaHoraFin] DATETIME2(0) NULL,
    CONSTRAINT PK_EjecucionServicio PRIMARY KEY ([IdEjecucion]),
    CONSTRAINT FK_EjecucionServicio_IdServicio FOREIGN KEY ([IdServicio]) REFERENCES dbo.[Servicio] ([IdServicio]),
    CONSTRAINT FK_EjecucionServicio_IdEmpleado FOREIGN KEY ([IdEmpleado]) REFERENCES dbo.[Empleado] ([IdEmpleado]),
    CONSTRAINT FK_EjecucionServicio_IdTipoFase FOREIGN KEY ([IdTipoFase]) REFERENCES dbo.[Fase] ([IdTipoFase]),
    CONSTRAINT CK_EjecucionServicio_NumeroSecuencia CHECK ([NumeroSecuencia] > 0),
    CONSTRAINT UQ_EjecucionServicio_Regla1 UNIQUE (IdServicio, NumeroSecuencia),
    CONSTRAINT CK_EjecucionServicio_Regla2 CHECK (FechaHoraFin IS NULL OR FechaHoraFin >= FechaHoraInicio)
);

-- ServicioPieza
CREATE TABLE dbo.[ServicioPieza] (
    [IdServicioPieza] INT IDENTITY(1,1) NOT NULL,
    [IdServicio] INT NOT NULL,
    [IdPieza] INT NOT NULL,
    [Cantidad] INT NOT NULL,
    [CostoUnitario] DECIMAL(18,2) NOT NULL,
    CONSTRAINT PK_ServicioPieza PRIMARY KEY ([IdServicioPieza]),
    CONSTRAINT FK_ServicioPieza_IdServicio FOREIGN KEY ([IdServicio]) REFERENCES dbo.[Servicio] ([IdServicio]),
    CONSTRAINT FK_ServicioPieza_IdPieza FOREIGN KEY ([IdPieza]) REFERENCES dbo.[Pieza] ([IdPieza]),
    CONSTRAINT CK_ServicioPieza_Cantidad CHECK ([Cantidad] > 0),
    CONSTRAINT CK_ServicioPieza_CostoUnitario CHECK ([CostoUnitario] >= 0)
);

-- AutorizacionServicio
CREATE TABLE dbo.[AutorizacionServicio] (
    [IdAutorizacion] INT IDENTITY(1,1) NOT NULL,
    [IdServicio] INT NOT NULL,
    [FechaSolicitud] DATETIME2(0) NOT NULL,
    [FechaRespuesta] DATETIME2(0) NULL,
    [EstadoAutorizacion] NVARCHAR(15) NOT NULL,
    [Comentario] NVARCHAR(1000) NULL,
    CONSTRAINT PK_AutorizacionServicio PRIMARY KEY ([IdAutorizacion]),
    CONSTRAINT FK_AutorizacionServicio_IdServicio FOREIGN KEY ([IdServicio]) REFERENCES dbo.[Servicio] ([IdServicio]),
    CONSTRAINT CK_AutorizacionServicio_Regla1 CHECK (EstadoAutorizacion IN (N'Pendiente', N'Autorizada', N'Rechazada')),
    CONSTRAINT CK_AutorizacionServicio_Regla2 CHECK ((EstadoAutorizacion = N'Pendiente' AND FechaRespuesta IS NULL) OR (EstadoAutorizacion IN (N'Autorizada', N'Rechazada') AND FechaRespuesta IS NOT NULL AND FechaRespuesta >= FechaSolicitud))
);

-- TipoPago
CREATE TABLE dbo.[TipoPago] (
    [IdTipoPago] INT IDENTITY(1,1) NOT NULL,
    [TipoPago] NVARCHAR(50) NOT NULL,
    CONSTRAINT PK_TipoPago PRIMARY KEY ([IdTipoPago]),
    CONSTRAINT UQ_TipoPago_TipoPago UNIQUE ([TipoPago])
);

-- Factura
CREATE TABLE dbo.[Factura] (
    [IdFactura] INT IDENTITY(1,1) NOT NULL,
    [IdCliente] INT NOT NULL,
    [IdTipoPago] INT NOT NULL,
    [FechaFacturacion] DATETIME2(0) NOT NULL,
    [MontoFactura] DECIMAL(18,2) NOT NULL,
    CONSTRAINT PK_Factura PRIMARY KEY ([IdFactura]),
    CONSTRAINT FK_Factura_IdCliente FOREIGN KEY ([IdCliente]) REFERENCES dbo.[Cliente] ([IdCliente]),
    CONSTRAINT FK_Factura_IdTipoPago FOREIGN KEY ([IdTipoPago]) REFERENCES dbo.[TipoPago] ([IdTipoPago]),
    CONSTRAINT CK_Factura_MontoFactura CHECK ([MontoFactura] >= 0)
);

-- DetalleFactura
CREATE TABLE dbo.[DetalleFactura] (
    [IdDetalleFactura] INT IDENTITY(1,1) NOT NULL,
    [IdFactura] INT NOT NULL,
    [IdItem] INT NOT NULL,
    [Descripcion] NVARCHAR(500) NOT NULL,
    [Cantidad] INT NOT NULL,
    [PrecioUnitario] DECIMAL(18,2) NOT NULL,
    CONSTRAINT PK_DetalleFactura PRIMARY KEY ([IdDetalleFactura]),
    CONSTRAINT FK_DetalleFactura_IdFactura FOREIGN KEY ([IdFactura]) REFERENCES dbo.[Factura] ([IdFactura]),
    CONSTRAINT FK_DetalleFactura_IdItem FOREIGN KEY ([IdItem]) REFERENCES dbo.[ItemFacturable] ([IdItem]),
    CONSTRAINT CK_DetalleFactura_Cantidad CHECK ([Cantidad] > 0),
    CONSTRAINT CK_DetalleFactura_PrecioUnitario CHECK ([PrecioUnitario] >= 0)
);

-- Impuesto
CREATE TABLE dbo.[Impuesto] (
    [IdImpuesto] INT IDENTITY(1,1) NOT NULL,
    [Impuesto] NVARCHAR(100) NOT NULL,
    [PorcentajeImpuesto] DECIMAL(5,2) NOT NULL,
    CONSTRAINT PK_Impuesto PRIMARY KEY ([IdImpuesto]),
    CONSTRAINT UQ_Impuesto_Impuesto UNIQUE ([Impuesto]),
    CONSTRAINT CK_Impuesto_PorcentajeImpuesto CHECK ([PorcentajeImpuesto] BETWEEN 0 AND 100)
);

-- FacturaImpuesto
CREATE TABLE dbo.[FacturaImpuesto] (
    [IdFacturaImpuesto] INT IDENTITY(1,1) NOT NULL,
    [IdFactura] INT NOT NULL,
    [IdImpuesto] INT NOT NULL,
    [MontoImpuesto] DECIMAL(18,2) NOT NULL,
    CONSTRAINT PK_FacturaImpuesto PRIMARY KEY ([IdFacturaImpuesto]),
    CONSTRAINT FK_FacturaImpuesto_IdFactura FOREIGN KEY ([IdFactura]) REFERENCES dbo.[Factura] ([IdFactura]),
    CONSTRAINT FK_FacturaImpuesto_IdImpuesto FOREIGN KEY ([IdImpuesto]) REFERENCES dbo.[Impuesto] ([IdImpuesto]),
    CONSTRAINT CK_FacturaImpuesto_MontoImpuesto CHECK ([MontoImpuesto] >= 0),
    CONSTRAINT UQ_FacturaImpuesto_Regla1 UNIQUE (IdFactura, IdImpuesto)
);

-- ComisionEmpleado
CREATE TABLE dbo.[ComisionEmpleado] (
    [IdComision] INT IDENTITY(1,1) NOT NULL,
    [IdDetalleFactura] INT NOT NULL,
    [IdEmpleado] INT NOT NULL,
    [MontoComision] DECIMAL(18,2) NOT NULL,
    CONSTRAINT PK_ComisionEmpleado PRIMARY KEY ([IdComision]),
    CONSTRAINT FK_ComisionEmpleado_IdDetalleFactura FOREIGN KEY ([IdDetalleFactura]) REFERENCES dbo.[DetalleFactura] ([IdDetalleFactura]),
    CONSTRAINT FK_ComisionEmpleado_IdEmpleado FOREIGN KEY ([IdEmpleado]) REFERENCES dbo.[Empleado] ([IdEmpleado]),
    CONSTRAINT CK_ComisionEmpleado_MontoComision CHECK ([MontoComision] >= 0),
    CONSTRAINT UQ_ComisionEmpleado_Regla1 UNIQUE (IdDetalleFactura, IdEmpleado)
);

-- TipoParentesco
CREATE TABLE dbo.[TipoParentesco] (
    [IdTipoParentesco] INT IDENTITY(1,1) NOT NULL,
    [Parentesco] NVARCHAR(50) NOT NULL,
    CONSTRAINT PK_TipoParentesco PRIMARY KEY ([IdTipoParentesco]),
    CONSTRAINT UQ_TipoParentesco_Parentesco UNIQUE ([Parentesco])
);

-- Beneficiario
CREATE TABLE dbo.[Beneficiario] (
    [IdBeneficiario] INT IDENTITY(1,1) NOT NULL,
    [IdEmpleado] INT NOT NULL,
    [IdCliente] INT NOT NULL,
    [IdTipoParentesco] INT NOT NULL,
    CONSTRAINT PK_Beneficiario PRIMARY KEY ([IdBeneficiario]),
    CONSTRAINT FK_Beneficiario_IdEmpleado FOREIGN KEY ([IdEmpleado]) REFERENCES dbo.[Empleado] ([IdEmpleado]),
    CONSTRAINT FK_Beneficiario_IdCliente FOREIGN KEY ([IdCliente]) REFERENCES dbo.[Cliente] ([IdCliente]),
    CONSTRAINT FK_Beneficiario_IdTipoParentesco FOREIGN KEY ([IdTipoParentesco]) REFERENCES dbo.[TipoParentesco] ([IdTipoParentesco]),
    CONSTRAINT UQ_Beneficiario_Regla1 UNIQUE (IdEmpleado, IdCliente)
);

-- EvaluacionDesempeno
CREATE TABLE dbo.[EvaluacionDesempeno] (
    [IdEvaluacion] INT IDENTITY(1,1) NOT NULL,
    [IdEmpleado] INT NOT NULL,
    [FechaEvaluacion] DATE NOT NULL,
    [Puntuacion] DECIMAL(5,2) NOT NULL,
    [Comentario] NVARCHAR(1000) NULL,
    CONSTRAINT PK_EvaluacionDesempeno PRIMARY KEY ([IdEvaluacion]),
    CONSTRAINT FK_EvaluacionDesempeno_IdEmpleado FOREIGN KEY ([IdEmpleado]) REFERENCES dbo.[Empleado] ([IdEmpleado]),
    CONSTRAINT CK_EvaluacionDesempeno_Puntuacion CHECK ([Puntuacion] BETWEEN 0 AND 100)
);

-- ReglaDescuento
CREATE TABLE dbo.[ReglaDescuento] (
    [IdReglaDescuento] INT IDENTITY(1,1) NOT NULL,
    [AntiguedadMinimaMeses] INT NOT NULL,
    [AntiguedadMaximaMeses] INT NULL,
    [PuntuacionMinima] DECIMAL(5,2) NOT NULL,
    [PuntuacionMaxima] DECIMAL(5,2) NOT NULL,
    [PorcentajeDescuento] DECIMAL(5,2) NOT NULL,
    CONSTRAINT PK_ReglaDescuento PRIMARY KEY ([IdReglaDescuento]),
    CONSTRAINT CK_ReglaDescuento_AntiguedadMinimaMeses CHECK ([AntiguedadMinimaMeses] >= 0),
    CONSTRAINT CK_ReglaDescuento_AntiguedadMaximaMeses CHECK ([AntiguedadMaximaMeses] >= 0),
    CONSTRAINT CK_ReglaDescuento_PuntuacionMinima CHECK ([PuntuacionMinima] BETWEEN 0 AND 100),
    CONSTRAINT CK_ReglaDescuento_PuntuacionMaxima CHECK ([PuntuacionMaxima] BETWEEN 0 AND 100),
    CONSTRAINT CK_ReglaDescuento_PorcentajeDescuento CHECK ([PorcentajeDescuento] BETWEEN 0 AND 100),
    CONSTRAINT CK_ReglaDescuento_Regla1 CHECK (AntiguedadMaximaMeses IS NULL OR AntiguedadMaximaMeses >= AntiguedadMinimaMeses),
    CONSTRAINT CK_ReglaDescuento_Regla2 CHECK (PuntuacionMaxima >= PuntuacionMinima)
);

-- FacturaDescuento
CREATE TABLE dbo.[FacturaDescuento] (
    [IdFacturaDescuento] INT IDENTITY(1,1) NOT NULL,
    [IdFactura] INT NOT NULL,
    [IdBeneficiario] INT NOT NULL,
    [IdReglaDescuento] INT NOT NULL,
    [IdEvaluacion] INT NOT NULL,
    [PorcentajeAplicado] DECIMAL(5,2) NOT NULL,
    [MontoDescuento] DECIMAL(18,2) NOT NULL,
    CONSTRAINT PK_FacturaDescuento PRIMARY KEY ([IdFacturaDescuento]),
    CONSTRAINT FK_FacturaDescuento_IdFactura FOREIGN KEY ([IdFactura]) REFERENCES dbo.[Factura] ([IdFactura]),
    CONSTRAINT FK_FacturaDescuento_IdBeneficiario FOREIGN KEY ([IdBeneficiario]) REFERENCES dbo.[Beneficiario] ([IdBeneficiario]),
    CONSTRAINT FK_FacturaDescuento_IdReglaDescuento FOREIGN KEY ([IdReglaDescuento]) REFERENCES dbo.[ReglaDescuento] ([IdReglaDescuento]),
    CONSTRAINT FK_FacturaDescuento_IdEvaluacion FOREIGN KEY ([IdEvaluacion]) REFERENCES dbo.[EvaluacionDesempeno] ([IdEvaluacion]),
    CONSTRAINT CK_FacturaDescuento_PorcentajeAplicado CHECK ([PorcentajeAplicado] BETWEEN 0 AND 100),
    CONSTRAINT CK_FacturaDescuento_MontoDescuento CHECK ([MontoDescuento] >= 0)
);

-- Indices unicos filtrados: como maximo un registro vigente / cuenta principal.
CREATE UNIQUE INDEX UX_HistorialLaboral_Vigente
    ON dbo.HistorialLaboral (IdEmpleado) WHERE FechaFin IS NULL;
CREATE UNIQUE INDEX UX_CuentaNomina_Principal
    ON dbo.CuentaNomina (IdEmpleado) WHERE CuentaPrincipal = 1;
CREATE UNIQUE INDEX UX_EquipoCliente_IMEI
    ON dbo.EquipoCliente (IMEI) WHERE IMEI IS NOT NULL;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
/* Reglas entre tablas pendientes para la etapa de logica de negocio:
   - ItemFacturable: exactamente un subtipo, compatible con TipoItem.
   - HistorialLaboral: periodos sin solapamiento y supervision sin ciclos.
   - Autorizacion aprobada antes de reparar cuando requiere piezas.
   - ReglaDescuento: rangos sin solapamiento; beneficiario, factura y evaluacion compatibles.
   - Calculo y consistencia de totales, comisiones, descuentos y movimientos de inventario.
   Estas reglas no quedan garantizadas por las FK/CHECK de este script.
*/
-- Verificacion de estructura (no modifica datos).
SELECT COUNT(*) AS CantidadTablas FROM sys.tables WHERE is_ms_shipped = 0;
SELECT COUNT(*) AS CantidadClavesForaneas FROM sys.foreign_keys;
GO
