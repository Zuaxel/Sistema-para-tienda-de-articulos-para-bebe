# Sistema de gestión para una tienda de artículos para bebé
<img width="1985" height="146" alt="image" src="https://github.com/user-attachments/assets/8271f085-47cd-4a5d-83de-326025b7e8ec" />


Aplicación de escritorio para registrar productos, inventario, ventas de mostrador, proveedores y reportes.

## Tecnología

- C# y WPF
- .NET 10 para Windows
- SQLite mediante `Microsoft.Data.Sqlite`

## Abrir el proyecto

1. Instala Visual Studio con la carga de trabajo **Desarrollo de escritorio de .NET** y el SDK de .NET 10 para Windows.
2. Abre `AppTiendaBebes.slnx`.
3. Restaura los paquetes NuGet y ejecuta el proyecto `AppTiendaBebes`.

También puedes iniciar desde terminal con:

```powershell
dotnet run --project AppTiendaBebes\AppTiendaBebes.csproj
```

## Base de datos de demostración

La aplicación espera el archivo `Data\TiendaBebes.db` junto al proyecto publicado. El archivo local contiene cuentas y registros de demostración, por eso no se versiona en Git. Para ejecutar el sistema, copia una base de demostración autorizada a `AppTiendaBebes\Data\TiendaBebes.db`.

No subas bases con credenciales o información personal a GitHub. En esta versión, las contraseñas se almacenan sin hash; úsala solo con cuentas y datos ficticios hasta corregir ese punto.

## Publicación portable

El proyecto incluye configuración para WPF en Windows y el archivo SQLite debe acompañar al ejecutable dentro de `Data`. La publicación portable y sus binarios se mantienen fuera del repositorio; se generan desde el proyecto cuando se necesiten.
