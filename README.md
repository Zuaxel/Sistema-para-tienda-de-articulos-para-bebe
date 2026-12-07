# Mi Tienda de Bebés — proyecto fuente

Aplicación de escritorio C# y WPF para productos, inventario, ventas, proveedores, empleados y reportes.

## Versión de este proyecto

El código fuente de este repositorio usa SQL Server LocalDB mediante `Microsoft.Data.SqlClient`. La conexión está en `AppTiendaBebes/Conexion.cs` y apunta a `(localdb)\MSSQLLocalDB`, base `TiendaBebes`, con autenticación integrada de Windows. No hace falta dejar SQL Server Management Studio abierto; sí debe estar instalado el motor SQL Server LocalDB y la base creada.

La carpeta de distribución portable se mantiene aparte y usa SQLite. No mezcles su archivo `TiendaBebes.db` con esta versión fuente.

## Preparar la base de datos

1. Instala SQL Server Express LocalDB si esta computadora todavía no lo tiene.
2. Abre SQL Server Management Studio y conéctate a `(localdb)\MSSQLLocalDB` usando autenticación de Windows.
3. Ejecuta una sola vez `Base de datos/Sistema completo TiendaBebes.sql` para crear el esquema en una instalación nueva. El script no incluye una cuenta ni contraseña predeterminadas.
4. La aplicación añade la columna opcional `Productos.IdProveedor` al iniciar si falta.

Para crear el primer jefe, después de ejecutar el script usa un usuario y contraseña propios en una consulta local como esta:

```sql
INSERT INTO dbo.Administradores (Nombre, Usuario, Contrasena, Estado, Rol)
VALUES (N'Jefe inicial', N'TU_USUARIO', N'TU_CONTRASEÑA', 1, 'Jefe');
```

La conexión necesita una base llamada `TiendaBebes`. Si usas otro nombre de instancia o catálogo, cambia `Conexion.cs`.

## Abrir el proyecto

1. Instala Visual Studio con la carga de trabajo **Desarrollo de escritorio de .NET** y el SDK de .NET 10 para Windows.
2. Abre `AppTiendaBebes.slnx`, restaura los paquetes NuGet y ejecuta `AppTiendaBebes`.

También puedes compilar desde la carpeta `AppTiendaBebes` con `dotnet build AppTiendaBebes.csproj`.

## Datos y seguridad

Las bases de datos locales (`.db`, `.mdf`, `.ldf`) y las credenciales no se suben al repositorio. Esta versión guarda las contraseñas sin hash y se debe usar solo con cuentas y datos ficticios hasta corregir ese punto.
