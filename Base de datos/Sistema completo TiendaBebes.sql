-- SCRIPT CONSOLIDADO DEL SISTEMA: TIENDABEBES
-- Contiene la estructura actual de la base de datos y consultas de referencia.
-- Ejecutar una sola vez para instalar en una base nueva.
-- No crea cuentas; registra el primer jefe manualmente en la instalación local.
-- Los cambios de esquema de los scripts de migracion ya estan incorporados aqui.

-- SISTEMA DE GESTION DE TIENDA DE PRODUCTOS PARA BEBE
-- BASE DE DATOS: TiendaBebes

USE master;
GO

IF DB_ID('TiendaBebes') IS NULL
BEGIN
    CREATE DATABASE TiendaBebes;
END;
GO

-- Seleccionar la base de datos
USE TiendaBebes;
GO
-- 1. CLIENTES
CREATE TABLE Clientes (
    IdCliente INT IDENTITY(1,1) PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL,
    Apellido VARCHAR(100) NOT NULL,
    Telefono VARCHAR(20),
    Direccion VARCHAR(200),
    Estado BIT NOT NULL DEFAULT 1,
    FechaRegistro DATETIME2 DEFAULT SYSDATETIME()
);
GO
-- 2. ADMINISTRADORES
CREATE TABLE Administradores (
    IdAdministrador INT IDENTITY(1,1) PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL,
    Usuario VARCHAR(50) NOT NULL UNIQUE,
    Contrasena VARCHAR(255) NOT NULL,
    Estado BIT NOT NULL DEFAULT 1,
    Rol VARCHAR(20) NOT NULL DEFAULT 'Empleado',
    NumeroCelular VARCHAR(20) NULL,
    FechaNacimiento DATE NULL,
    CarnetIdentidad VARCHAR(30) NULL,
    Ubicacion VARCHAR(200) NULL,
    FechaIngreso DATE NULL,
    CONSTRAINT CK_Administradores_Rol CHECK (Rol IN ('Jefe', 'Empleado'))
);
GO
-- 3. CATEGORIAS
CREATE TABLE Categorias (
    IdCategoria INT IDENTITY(1,1) PRIMARY KEY,
    Nombre VARCHAR(100) NOT NULL UNIQUE,
    Descripcion VARCHAR(250),
    Estado BIT NOT NULL DEFAULT 1
);
GO
-- 4. PRODUCTOS
CREATE TABLE Productos (
    IdProducto INT IDENTITY(1,1) PRIMARY KEY,
    IdCategoria INT NOT NULL,
    Nombre VARCHAR(150) NOT NULL,
    Descripcion VARCHAR(300),
    PrecioCompra DECIMAL(10,2) NOT NULL DEFAULT 0,
    Precio DECIMAL(10,2) NOT NULL,
    Industria VARCHAR(150) NOT NULL DEFAULT 'Sin especificar',
    Stock INT NOT NULL DEFAULT 0,
    UnidadesPorPaquete INT NOT NULL DEFAULT 1,
    UnidadesSueltas INT NOT NULL DEFAULT 0,
    Estado BIT NOT NULL DEFAULT 1,
    FechaRegistro DATETIME2 DEFAULT SYSDATETIME(),

    CONSTRAINT FK_Productos_Categorias
        FOREIGN KEY (IdCategoria)
        REFERENCES Categorias(IdCategoria),

    CONSTRAINT CK_Productos_Precio
        CHECK (Precio >= 0),

    CONSTRAINT CK_Productos_PrecioVentaMayorCompra
        CHECK (Precio >= PrecioCompra),

    CONSTRAINT CK_Productos_Stock
        CHECK (Stock >= 0),

    CONSTRAINT CK_Productos_UnidadesPorPaquete
        CHECK (UnidadesPorPaquete > 0),
    CONSTRAINT CK_Productos_UnidadesSueltas
        CHECK (UnidadesSueltas >= 0 AND UnidadesSueltas < UnidadesPorPaquete)
);
GO
-- IMÁGENES ASOCIADAS A CADA PRODUCTO
CREATE TABLE ImagenesProducto (
    IdImagen INT IDENTITY(1,1) PRIMARY KEY,
    IdProducto INT NOT NULL,
    NombreArchivo NVARCHAR(260) NOT NULL,
    TipoMime VARCHAR(100) NOT NULL,
    DatosImagen VARBINARY(MAX) NOT NULL,
    FechaRegistro DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
    FOREIGN KEY (IdProducto) REFERENCES Productos(IdProducto)
);
GO
-- 5. DIRECCIONES DE CLIENTES
CREATE TABLE DireccionesCliente (
    IdDireccion INT IDENTITY(1,1) PRIMARY KEY,
    IdCliente INT NOT NULL,
    Direccion VARCHAR(200) NOT NULL,
    Ciudad VARCHAR(100),
    Departamento VARCHAR(100),
    Referencia VARCHAR(200),
    EsPrincipal BIT NOT NULL DEFAULT 0,

    FOREIGN KEY (IdCliente)
        REFERENCES Clientes(IdCliente)
);
GO
-- 6. CARRITOS
CREATE TABLE Carritos (
    IdCarrito INT IDENTITY(1,1) PRIMARY KEY,
    IdCliente INT NOT NULL,
    FechaCreacion DATETIME2 DEFAULT SYSDATETIME(),
    Estado VARCHAR(20) NOT NULL DEFAULT 'Abierto',

    FOREIGN KEY (IdCliente)
        REFERENCES Clientes(IdCliente),

    CHECK (Estado IN ('Abierto', 'Comprado', 'Cancelado'))
);
GO
-- 7. DETALLE DEL CARRITO
CREATE TABLE DetalleCarrito (
    IdDetalleCarrito INT IDENTITY(1,1) PRIMARY KEY,
    IdCarrito INT NOT NULL,
    IdProducto INT NOT NULL,
    Cantidad INT NOT NULL,

    FOREIGN KEY (IdCarrito)
        REFERENCES Carritos(IdCarrito),

    FOREIGN KEY (IdProducto)
        REFERENCES Productos(IdProducto),

    CHECK (Cantidad > 0),

    CONSTRAINT UQ_Carrito_Producto
        UNIQUE (IdCarrito, IdProducto)
);
GO
-- 8. PEDIDOS
CREATE TABLE Pedidos (
    IdPedido INT IDENTITY(1,1) PRIMARY KEY,
    IdCliente INT NULL,
    NombreCliente VARCHAR(100) NULL,
    ApellidoCliente VARCHAR(100) NULL,
    CarnetCliente VARCHAR(30) NULL,
    IdAdministrador INT NULL,
    IdDireccion INT NULL,
    FechaPedido DATETIME2 DEFAULT SYSDATETIME(),
    Estado VARCHAR(20) NOT NULL DEFAULT 'Pendiente',
    Total DECIMAL(12,2) NOT NULL DEFAULT 0,

    FOREIGN KEY (IdCliente)
        REFERENCES Clientes(IdCliente),

    FOREIGN KEY (IdAdministrador)
        REFERENCES Administradores(IdAdministrador),

    FOREIGN KEY (IdDireccion)
        REFERENCES DireccionesCliente(IdDireccion),

    CHECK (Estado IN (
        'Pendiente', 'Pagado', 'Enviado',
        'Entregado', 'Cancelado'
    )),

    CHECK (Total >= 0)
);
GO
-- 9. DETALLE DE PEDIDOS
CREATE TABLE DetallePedido (
    IdDetallePedido INT IDENTITY(1,1) PRIMARY KEY,
    IdPedido INT NOT NULL,
    IdProducto INT NOT NULL,
    Cantidad INT NOT NULL,
    CantidadPaquetes INT NULL,
    CantidadUnidades INT NULL,
    PrecioUnitario DECIMAL(10,2) NOT NULL,

    FOREIGN KEY (IdPedido)
        REFERENCES Pedidos(IdPedido),

    FOREIGN KEY (IdProducto)
        REFERENCES Productos(IdProducto),

    CHECK (Cantidad > 0),
    CHECK (PrecioUnitario >= 0)
);
GO
-- 10. MOVIMIENTOS DE INVENTARIO
CREATE TABLE MovimientosInventario (
    IdMovimiento INT IDENTITY(1,1) PRIMARY KEY,
    IdProducto INT NOT NULL,
    IdAdministrador INT NULL,
    TipoMovimiento VARCHAR(10) NOT NULL,
    Cantidad INT NOT NULL,
    CantidadPaquetes INT NULL,
    CantidadUnidades INT NULL,
    FechaMovimiento DATETIME2 DEFAULT SYSDATETIME(),
    Observacion VARCHAR(250),

    FOREIGN KEY (IdProducto)
        REFERENCES Productos(IdProducto),

    FOREIGN KEY (IdAdministrador)
        REFERENCES Administradores(IdAdministrador),

    CHECK (TipoMovimiento IN ('Entrada', 'Salida')),
    CHECK (Cantidad > 0)
);
GO
-- 11. CONTACTOS Y ATENCION AL CLIENTE
CREATE TABLE Contactos (
    IdContacto INT IDENTITY(1,1) PRIMARY KEY,
    IdCliente INT NULL,
    Asunto VARCHAR(150) NOT NULL,
    Mensaje VARCHAR(1000) NOT NULL,
    FechaContacto DATETIME2 DEFAULT SYSDATETIME(),
    Estado VARCHAR(20) NOT NULL DEFAULT 'Pendiente',
    Respuesta VARCHAR(1000),

    FOREIGN KEY (IdCliente)
        REFERENCES Clientes(IdCliente),

    CHECK (Estado IN ('Pendiente', 'Respondido', 'Cerrado'))
);
GO
-- 12. PROVEEDORES
-- La app permite seleccionar un proveedor desde un botón y asociar una lista
-- de productos a una compra. IdProveedor admite NULL para "Sin proveedor".
CREATE TABLE Proveedores (
    IdProveedor INT IDENTITY(1,1) PRIMARY KEY,
    Nombre VARCHAR(150) NOT NULL,
    Telefono VARCHAR(20),
    Direccion VARCHAR(200),
    Estado BIT NOT NULL DEFAULT 1
);
GO
-- 13. COMPRAS A PROVEEDORES (encabezado de cada lista de productos recibidos)
CREATE TABLE ComprasProveedor (
    IdCompraProveedor INT IDENTITY(1,1) PRIMARY KEY,
    IdProveedor INT NULL,
    IdAdministrador INT NOT NULL,
    FechaCompra DATETIME2 DEFAULT SYSDATETIME(),
    Estado VARCHAR(20) NOT NULL DEFAULT 'Pendiente',
    Total DECIMAL(12,2) NOT NULL DEFAULT 0,

    FOREIGN KEY (IdProveedor)
        REFERENCES Proveedores(IdProveedor),

    FOREIGN KEY (IdAdministrador)
        REFERENCES Administradores(IdAdministrador),

    CHECK (Estado IN ('Pendiente', 'Recibida', 'Cancelada')),
    CHECK (Total >= 0)
);
GO
-- 14. DETALLE DE COMPRAS A PROVEEDORES (una fila por producto de la lista)
-- Cantidad se guarda en unidades individuales; el desglose paquete/unidad
-- se conserva también en MovimientosInventario.
CREATE TABLE DetalleCompraProveedor (
    IdDetalleCompra INT IDENTITY(1,1) PRIMARY KEY,
    IdCompraProveedor INT NOT NULL,
    IdProducto INT NOT NULL,
    Cantidad INT NOT NULL,
    CostoUnitario DECIMAL(10,2) NOT NULL,

    FOREIGN KEY (IdCompraProveedor)
        REFERENCES ComprasProveedor(IdCompraProveedor),

    FOREIGN KEY (IdProducto)
        REFERENCES Productos(IdProducto),

    CHECK (Cantidad > 0),
    CHECK (CostoUnitario >= 0)
);
GO
-- 15. PAGOS
CREATE TABLE Pagos (
    IdPago INT IDENTITY(1,1) PRIMARY KEY,
    IdPedido INT NOT NULL,
    FechaPago DATETIME2 DEFAULT SYSDATETIME(),
    MetodoPago VARCHAR(30) NOT NULL,
    Importe DECIMAL(12,2) NOT NULL,
    Estado VARCHAR(20) NOT NULL DEFAULT 'Pendiente',
    Referencia VARCHAR(100),

    FOREIGN KEY (IdPedido)
        REFERENCES Pedidos(IdPedido),

    CHECK (MetodoPago IN (
        'Efectivo', 'Tarjeta', 'Transferencia', 'QR'
    )),

    CHECK (Estado IN (
        'Pendiente', 'Aprobado', 'Rechazado', 'Reembolsado'
    )),

    CHECK (Importe > 0)
);
GO
-- 16. AUDITORIA ADMINISTRATIVA
CREATE TABLE Auditoria (
    IdAuditoria INT IDENTITY(1,1) PRIMARY KEY,
    IdAdministrador INT NULL,
    Accion VARCHAR(100) NOT NULL,
    TablaAfectada VARCHAR(100),
    Detalle VARCHAR(500),
    FechaAccion DATETIME2 DEFAULT SYSDATETIME(),

    FOREIGN KEY (IdAdministrador)
        REFERENCES Administradores(IdAdministrador)
);
GO
-- 17. CATEGORIAS DE EJEMPLO
INSERT INTO Categorias (Nombre, Descripcion)
VALUES
('Cochesitos', 'Coches para transportar bebes'),
('Cunas', 'Cunas para bebes'),
('Baneras', 'Baneras para bebes'),
('Cargadores', 'Cargadores para transportar bebes'),
('Mesas para comer', 'Mesas y sillas para alimentacion'),
('Corrales', 'Corrales para bebes'),
('Vacines', 'Articulos de higiene para bebes');

-- 18. PRODUCTOS DE EJEMPLO

INSERT INTO Productos
    (IdCategoria, Nombre, Descripcion, Precio, Stock)
VALUES
(1, 'Cochesito clasico', 'Cochesito para bebe', 850.00, 10),
(1, 'Cochesito plegable', 'Cochesito compacto', 650.00, 8),
(2, 'Cuna de madera', 'Cuna para bebe', 1200.00, 5),
(3, 'Banera infantil', 'Banera de plastico', 180.00, 15),
(4, 'Cargador de bebe', 'Cargador ajustable', 250.00, 12),
(5, 'Mesa para comer', 'Mesa infantil de alimentacion', 400.00, 7),
(6, 'Corral infantil', 'Corral para bebe', 700.00, 6),
(7, 'Vacin infantil', 'Articulo de higiene infantil', 90.00, 20);
GO
-- 19. INDICES PARA MEJORAR LAS CONSULTAS
CREATE INDEX IX_Productos_Categoria
ON Productos(IdCategoria);

CREATE INDEX IX_Pedidos_Cliente_Fecha
ON Pedidos(IdCliente, FechaPedido);

CREATE INDEX IX_Movimientos_Producto_Fecha
ON MovimientosInventario(IdProducto, FechaMovimiento);

CREATE INDEX IX_DetallePedido_Pedido
ON DetallePedido(IdPedido);

CREATE INDEX IX_Pagos_Pedido
ON Pagos(IdPedido);
GO

-- 20. PROCEDIMIENTO PARA REALIZAR UN PEDIDO
CREATE OR ALTER PROCEDURE RealizarPedido
    @IdCliente INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @IdCarrito INT;
        DECLARE @IdPedido INT;
        DECLARE @Total DECIMAL(12,2);

        -- Buscar y bloquear el carrito abierto
        SELECT TOP 1 @IdCarrito = IdCarrito
        FROM Carritos WITH (UPDLOCK, HOLDLOCK)
        WHERE IdCliente = @IdCliente
          AND Estado = 'Abierto'
        ORDER BY IdCarrito DESC;

        IF @IdCarrito IS NULL
            THROW 50001, 'El cliente no tiene carrito abierto.', 1;

        IF NOT EXISTS (
            SELECT 1
            FROM DetalleCarrito
            WHERE IdCarrito = @IdCarrito
        )
            THROW 50002, 'El carrito esta vacio.', 1;

        -- Bloquear productos y verificar stock
        IF EXISTS (
            SELECT 1
            FROM DetalleCarrito DC
            INNER JOIN Productos P WITH (UPDLOCK, HOLDLOCK)
                ON P.IdProducto = DC.IdProducto
            WHERE DC.IdCarrito = @IdCarrito
              AND (P.Stock < DC.Cantidad OR P.Estado = 0)
        )
            THROW 50003, 'Stock insuficiente o producto inactivo.', 1;

        -- Calcular el total
        SELECT @Total = SUM(DC.Cantidad * P.Precio)
        FROM DetalleCarrito DC
        INNER JOIN Productos P
            ON P.IdProducto = DC.IdProducto
        WHERE DC.IdCarrito = @IdCarrito;

        -- Crear el pedido
        INSERT INTO Pedidos (IdCliente, Total, Estado)
        VALUES (@IdCliente, @Total, 'Pendiente');

        SET @IdPedido = SCOPE_IDENTITY();

        -- Guardar los productos y sus precios
        INSERT INTO DetallePedido
            (IdPedido, IdProducto, Cantidad, PrecioUnitario)
        SELECT
            @IdPedido,
            DC.IdProducto,
            DC.Cantidad,
            P.Precio
        FROM DetalleCarrito DC
        INNER JOIN Productos P
            ON P.IdProducto = DC.IdProducto
        WHERE DC.IdCarrito = @IdCarrito;

        -- Descontar el stock
        UPDATE P
        SET P.Stock = P.Stock - DC.Cantidad
        FROM Productos P
        INNER JOIN DetalleCarrito DC
            ON DC.IdProducto = P.IdProducto
        WHERE DC.IdCarrito = @IdCarrito;

        -- Registrar las salidas del inventario
        INSERT INTO MovimientosInventario
            (IdProducto, IdAdministrador, TipoMovimiento,
             Cantidad, Observacion)
        SELECT
            DC.IdProducto,
            NULL,
            'Salida',
            DC.Cantidad,
            'Pedido numero ' + CAST(@IdPedido AS VARCHAR(20))
        FROM DetalleCarrito DC
        WHERE DC.IdCarrito = @IdCarrito;

        -- Cerrar el carrito
        UPDATE Carritos
        SET Estado = 'Comprado'
        WHERE IdCarrito = @IdCarrito;

        COMMIT TRANSACTION;

        SELECT
            @IdPedido AS IdPedido,
            @Total AS Total,
            'Pedido registrado correctamente' AS Mensaje;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH
END;
GO
-- 21. CONSULTAR TODOS LOS PRODUCTOS
SELECT
    P.IdProducto,
    P.Nombre AS Producto,
    C.Nombre AS Categoria,
    P.Precio,
    P.Stock,
    P.Estado
FROM Productos P
INNER JOIN Categorias C
    ON P.IdCategoria = C.IdCategoria;
GO
-- 22. CONSULTAR STOCK DISPONIBLE
SELECT Nombre, Stock
FROM Productos
WHERE Estado = 1 AND Stock > 0
ORDER BY Nombre;
GO
-- 23. CONSULTAR PRODUCTOS CON POCO STOCK
SELECT IdProducto, Nombre, Stock
FROM Productos
WHERE Estado = 1 AND Stock <= 5
ORDER BY Stock ASC;
GO
-- 24. CONSULTAR PEDIDOS Y CLIENTES
SELECT
    P.IdPedido,
    COALESCE(P.NombreCliente, C.Nombre) AS Nombre,
    COALESCE(P.ApellidoCliente, C.Apellido) AS Apellido,
    P.FechaPedido,
    P.Total,
    P.Estado
FROM Pedidos P
LEFT JOIN Clientes C
    ON P.IdCliente = C.IdCliente
ORDER BY P.FechaPedido DESC;
GO
-- 25. REPORTE DE VENTAS POR MES
SELECT
    YEAR(FechaPedido) AS Anio,
    MONTH(FechaPedido) AS Mes,
    COUNT(*) AS NumeroPedidos,
    SUM(Total) AS Ingresos
FROM Pedidos
WHERE Estado IN ('Pagado', 'Enviado', 'Entregado')
GROUP BY YEAR(FechaPedido), MONTH(FechaPedido)
ORDER BY Anio DESC, Mes DESC;
GO
-- 26. PRODUCTOS MAS VENDIDOS
SELECT
    P.Nombre AS Producto,
    SUM(D.Cantidad) AS UnidadesVendidas,
    SUM(D.Cantidad * D.PrecioUnitario) AS Importe
FROM DetallePedido D
INNER JOIN Productos P
    ON D.IdProducto = P.IdProducto
INNER JOIN Pedidos PE
    ON D.IdPedido = PE.IdPedido
WHERE PE.Estado IN ('Pagado', 'Enviado', 'Entregado')
GROUP BY P.Nombre
ORDER BY UnidadesVendidas DESC;
GO
-- 27. CLIENTES QUE MAS COMPRAN
SELECT
    C.IdCliente,
    C.Nombre,
    C.Apellido,
    COUNT(P.IdPedido) AS CantidadPedidos,
    SUM(P.Total) AS TotalComprado
FROM Clientes C
INNER JOIN Pedidos P
    ON C.IdCliente = P.IdCliente
WHERE P.Estado IN ('Pagado', 'Enviado', 'Entregado')
GROUP BY C.IdCliente, C.Nombre, C.Apellido
ORDER BY TotalComprado DESC;
GO
-- 28. HISTORIAL DEL INVENTARIO
SELECT
    M.IdMovimiento,
    P.Nombre AS Producto,
    A.Usuario AS Administrador,
    M.TipoMovimiento,
    M.Cantidad,
    M.FechaMovimiento,
    M.Observacion
FROM MovimientosInventario M
INNER JOIN Productos P
    ON M.IdProducto = P.IdProducto
LEFT JOIN Administradores A
    ON M.IdAdministrador = A.IdAdministrador
ORDER BY M.FechaMovimiento DESC;
GO
-- 29. RESUMEN DE VENTAS
SELECT
    COUNT(*) AS CantidadPedidos,
    COALESCE(SUM(Total), 0) AS TotalVentas
FROM Pedidos
WHERE Estado IN ('Pagado', 'Enviado', 'Entregado');
GO

USE TiendaBebes;
GO

-- USUARIOS Y JEFES REGISTRADOS
SELECT
    IdAdministrador,
    Nombre,
    Usuario,
    Rol,
    Estado
FROM Administradores
ORDER BY Rol, Usuario;
GO

-- Crea la primera cuenta Jefe manualmente en tu instalación local.
GO
-- CONSULTA FINAL: usuarios y jefes registrados
SELECT IdAdministrador, Nombre, Usuario, Rol, Estado
FROM dbo.Administradores
ORDER BY Rol, Usuario;
GO

-- HISTORIAL DE COMPRAS A PROVEEDORES Y PRODUCTOS INCLUIDOS EN CADA LISTA
SELECT
    CP.IdCompraProveedor,
    COALESCE(PR.Nombre, 'Sin proveedor') AS Proveedor,
    A.Nombre AS RegistradoPor,
    CP.FechaCompra,
    CP.Estado,
    P.Nombre AS Producto,
    DCP.Cantidad AS CantidadUnidades,
    DCP.CostoUnitario,
    CAST(DCP.Cantidad * DCP.CostoUnitario AS DECIMAL(12,2)) AS Subtotal,
    CP.Total AS TotalCompra
FROM dbo.ComprasProveedor CP
LEFT JOIN dbo.Proveedores PR ON PR.IdProveedor = CP.IdProveedor
INNER JOIN dbo.Administradores A ON A.IdAdministrador = CP.IdAdministrador
INNER JOIN dbo.DetalleCompraProveedor DCP ON DCP.IdCompraProveedor = CP.IdCompraProveedor
INNER JOIN dbo.Productos P ON P.IdProducto = DCP.IdProducto
ORDER BY CP.FechaCompra DESC, CP.IdCompraProveedor DESC, P.Nombre;
GO\n