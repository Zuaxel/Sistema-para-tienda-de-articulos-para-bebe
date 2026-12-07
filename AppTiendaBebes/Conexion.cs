using Microsoft.Data.Sqlite;
using System.IO;

namespace AppTiendaBebes
{
    public static class Conexion
    {
        private static readonly object bloqueoMigracion = new();
        private static bool migracionProveedorProductoLista;
        public static SqlConnection ObtenerConexion()
        {
            string rutaBase = Path.Combine(AppContext.BaseDirectory, "Data", "TiendaBebes.db");
            if (!File.Exists(rutaBase))
                throw new FileNotFoundException(
                    "No se encontró la base de datos incluida. Mantén la carpeta Data junto a la aplicación.", rutaBase);

            var configuracion = new SqliteConnectionStringBuilder
            {
                DataSource = rutaBase,
                Mode = SqliteOpenMode.ReadWrite,
                Cache = SqliteCacheMode.Shared,
                ForeignKeys = true,
                Pooling = false,
                DefaultTimeout = 30
            };
            if (!migracionProveedorProductoLista)
            {
                lock (bloqueoMigracion)
                {
                    if (!migracionProveedorProductoLista)
                    {
                        using var migracion = new Microsoft.Data.Sqlite.SqliteConnection(configuracion.ConnectionString);
                        migracion.Open();
                        using var columnas = migracion.CreateCommand();
                        columnas.CommandText = "PRAGMA table_info('Productos');";
                        bool existe = false;
                        using (var lector = columnas.ExecuteReader())
                            while (lector.Read())
                                if (string.Equals(lector.GetString(1), "IdProveedor", System.StringComparison.OrdinalIgnoreCase)) existe = true;
                        if (!existe)
                        {
                            using var alterar = migracion.CreateCommand();
                            alterar.CommandText = "ALTER TABLE Productos ADD COLUMN IdProveedor INTEGER NULL REFERENCES Proveedores(IdProveedor);";
                            alterar.ExecuteNonQuery();
                        }
                        migracionProveedorProductoLista = true;
                    }
                }
            }
            return new SqlConnection(configuracion.ConnectionString);
        }
    }
}
