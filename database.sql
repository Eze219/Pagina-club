-- =============================================================
-- Script de Base de Datos: Club Atlético Huracán (SQL Server Express)
-- =============================================================

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'ClubHuracanDB')
BEGIN
    CREATE DATABASE ClubHuracanDB;
END
GO

USE ClubHuracanDB;
GO

-- 1. Tabla de Usuarios (Roles: 'Admin' y 'Cliente')
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = N'Usuarios')
BEGIN
    CREATE TABLE Usuarios (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Nombre NVARCHAR(100) NOT NULL,
        Email NVARCHAR(150) NOT NULL UNIQUE,
        PasswordHash NVARCHAR(255) NOT NULL,
        Rol NVARCHAR(20) NOT NULL CHECK (Rol IN ('Admin', 'Cliente')),
        Telefono NVARCHAR(50) NULL,
        FechaCreacion DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
END
GO

-- 2. Tabla de Productos (Globo Shop)
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = N'Productos')
BEGIN
    CREATE TABLE Productos (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Nombre NVARCHAR(150) NOT NULL,
        Descripcion NVARCHAR(500) NOT NULL,
        Precio DECIMAL(10, 2) NOT NULL CHECK (Precio >= 0),
        Stock INT NOT NULL DEFAULT 10 CHECK (Stock >= 0),
        ImagenUrl NVARCHAR(300) NOT NULL,
        Activo BIT NOT NULL DEFAULT 1,
        FechaCreacion DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
END
GO

-- 3. Tabla de Noticias
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = N'Noticias')
BEGIN
    CREATE TABLE Noticias (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Titulo NVARCHAR(200) NOT NULL,
        Contenido NVARCHAR(MAX) NOT NULL,
        ImagenUrl NVARCHAR(300) NOT NULL,
        FechaPublicacion DATETIME2 NOT NULL DEFAULT SYSDATETIME(),
        Activa BIT NOT NULL DEFAULT 1
    );
END
GO

-- 4. Tabla de Pedidos
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = N'Pedidos')
BEGIN
    CREATE TABLE Pedidos (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        UsuarioId INT NULL FOREIGN KEY REFERENCES Usuarios(Id),
        ClienteNombre NVARCHAR(150) NOT NULL,
        ClienteEmail NVARCHAR(150) NOT NULL,
        ClienteTelefono NVARCHAR(50) NOT NULL,
        MetodoPago NVARCHAR(50) NOT NULL CHECK (MetodoPago IN ('MercadoPago', 'Efectivo')),
        Estado NVARCHAR(50) NOT NULL DEFAULT 'Pendiente',
        Total DECIMAL(10, 2) NOT NULL,
        Notas NVARCHAR(500) NULL,
        FechaPedido DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
END
GO

-- 5. Tabla de Detalles del Pedido
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = N'PedidoDetalles')
BEGIN
    CREATE TABLE PedidoDetalles (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        PedidoId INT NOT NULL FOREIGN KEY REFERENCES Pedidos(Id) ON DELETE CASCADE,
        ProductoId INT NOT NULL FOREIGN KEY REFERENCES Productos(Id),
        NombreProducto NVARCHAR(150) NOT NULL,
        Cantidad INT NOT NULL CHECK (Cantidad > 0),
        PrecioUnitario DECIMAL(10, 2) NOT NULL
    );
END
GO

-- 6. Tabla de Consultas de Contacto
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = N'ConsultasContacto')
BEGIN
    CREATE TABLE ConsultasContacto (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        Nombre NVARCHAR(150) NOT NULL,
        Email NVARCHAR(150) NOT NULL,
        Telefono NVARCHAR(50) NULL,
        Direccion NVARCHAR(250) NULL,
        Motivo NVARCHAR(100) NULL,
        Mensaje NVARCHAR(MAX) NOT NULL,
        Leida BIT NOT NULL DEFAULT 0,
        FechaEnvio DATETIME2 NOT NULL DEFAULT SYSDATETIME()
    );
END
GO

-- =============================================================
-- Datos iniciales (Productos de shop.html y Noticias de noticias.html)
-- Nota: Los usuarios iniciales (Admin y Cliente) se crean automáticamente
-- al iniciar la API en C# para generar el PasswordHash seguro.
-- =============================================================

IF NOT EXISTS (SELECT 1 FROM Productos)
BEGIN
    INSERT INTO Productos (Nombre, Descripcion, Precio, Stock, ImagenUrl, Activo) VALUES
    (N'Conjunto de fútbol', N'Remera y short de entrenamiento.', 35000.00, 15, N'../assets/img/shop/shop1.jpg', 1),
    (N'Conjunto Oficial Titular', N'Camiseta de juego titular y campera de entrenamiento.', 55000.00, 12, N'../assets/img/shop/shop2.jpg', 1),
    (N'Conjunto Oficial Visitante', N'Camiseta de juego visitante y pantalon joggins de entrenamiento.', 55000.00, 10, N'../assets/img/shop/shop3.jpg', 1),
    (N'Vaso cervecero', N'Vaso térmico de acero inoxidable con tapa y destapador.', 18000.00, 25, N'../assets/img/shop/shop4.jpg', 1),
    (N'Botella térmica', N'Botella térmica rebatible con manija.', 22000.00, 20, N'../assets/img/shop/shop5.jpg', 1),
    (N'Vaso cafetero', N'Vaso cafetero de 500ml con tapa hermética.', 16500.00, 20, N'../assets/img/shop/shop6.jpg', 1),
    (N'Mate listo', N'Mate autocebante de acero inoxidable de 500ml.', 24000.00, 18, N'../assets/img/shop/shop7.jpg', 1),
    (N'Vaso quencher', N'Vaso quencher de acero inoxidable de 900ml, con boquilla rebatible y manija.', 28000.00, 15, N'../assets/img/shop/shop8.jpg', 1),
    (N'Set matero', N'Termo 1/2l con mate de acero inoxidable y set yerba y azucar.', 42000.00, 10, N'../assets/img/shop/shop9.jpg', 1),
    (N'Vaso fernetero', N'Vaso fernetero térmico de acero inoxidable.', 19000.00, 25, N'../assets/img/shop/shop10.jpg', 1),
    (N'Botella aluminio', N'Botella de aluminio de 500ml con cierre hermético, ideal para tus actividades.', 14000.00, 30, N'../assets/img/shop/shop11.jpg', 1);
END
GO

IF NOT EXISTS (SELECT 1 FROM Noticias)
BEGIN
    INSERT INTO Noticias (Titulo, Contenido, ImagenUrl, Activa) VALUES
    (N'FUTBOL INFANTIL', N'!Arranca el Torneo Absoluto! Este viernes 10/10 a partir de las 12hs. Parque Álvarez Luque - Las Varillas. Huracán vs Proyecto Crecer A. ¡Vamos Globo!', N'../assets/img/noticias/noticia1.jpg', 1),
    (N'FUTBOL MAYOR', N'Arranca el Torneo Clasificatorio. Nuestro Fútbol Mayor visita a Atlético M. Belgrano de Río Primero por la 1° fecha del torneo. Domingo 05/10 | 15:00hs Reserva | 17:00hs Primera | Cancha CAB de Río Primero - Córdoba.', N'../assets/img/noticias/noticia2.jpg', 1);
END
GO
