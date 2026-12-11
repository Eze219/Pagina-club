# Backend C# (ASP.NET Core 8 + SQL Server Express) — Club Atlético Huracán

Proyecto completo que integra tus páginas HTML/CSS con una API en **C# (.NET 8)** y **SQL Server Express**.

## 1. Requisitos previos
- **.NET 8 SDK** instalado.
- **SQL Server Express** + **SQL Server Management Studio (SSMS)**.

## 2. Crear la base de datos en SQL Server Express
1. Abrí **SSMS** y conectate a tu instancia (`localhost\SQLEXPRESS`).
2. Abrí el archivo `database.sql` y ejecutalo (**Execute / F5**).
   - Esto crea la base de datos `ClubHuracanDB`, todas las tablas (`Usuarios`, `Productos`, `Noticias`, `Pedidos`, `PedidoDetalles`, `ConsultasContacto`) y carga los 11 productos de tu tienda y las 2 noticias iniciales.

## 3. Configurar `appsettings.json`
- **Cadena de conexión**: verificá `ConnectionStrings:DefaultConnection` (por defecto apunta a `Server=localhost\SQLEXPRESS;Database=ClubHuracanDB;Trusted_Connection=True;TrustServerCertificate=True;`).
- **Correo SMTP (para el formulario de contacto)**: completá la sección `Smtp` (`User`, `Password` —en Gmail usá una *Contraseña de aplicación*— y `AdminEmail`).
- **Mercado Pago y WhatsApp**: en la sección `Tienda` actualizá `MercadoPagoAlias`, `MercadoPagoCvu`, `MercadoPagoTitular` y `WhatsAppNumero` (`5493533402597`).

## 4. Copiar tus imágenes y `index.html`
- Copiá tu carpeta `assets/` dentro de `wwwroot/assets/` (para que se vean el escudo, fotos de la tienda, noticias y disciplinas).
- Si querés usar tu propio `index.html`, reemplazá `wwwroot/index.html` por el tuyo.

## 5. Ejecutar el proyecto
En la carpeta raíz del proyecto (`ClubHuracanBackend`), ejecutá:
```bash
dotnet restore
dotnet run
```
Luego abrí en el navegador la URL que te muestre la consola (por ejemplo `http://localhost:5000` o `https://localhost:5001`).

## 6. Usuarios de prueba creados al iniciar
Al arrancar por primera vez, la aplicación crea automáticamente dos cuentas:
- **Admin**: `admin@clubhuracan.com` / `Admin123!` (accede a `/pages/admin.html`)
- **Cliente**: `cliente@clubhuracan.com` / `Cliente123!` (puede comprar y ver su historial en `/pages/login.html`)
