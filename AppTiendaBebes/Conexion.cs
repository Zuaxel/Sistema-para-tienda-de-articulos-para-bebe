using Microsoft.Data.SqlClient;

namespace AppTiendaBebes
{
    /// <summary>
    /// Conexión del proyecto de desarrollo con SQL Server LocalDB.
    /// La app portable con SQLite se distribuye en sus carpetas separadas.
    /// </summary>
    public static class Conexion
    {
        private static readonly object bloqueoMigracion = new();
        private static bool migracionProveedorProductoLista;

        private static readonly string cadenaConexion = new SqlConnectionStringBuilder
        {
            DataSource = @"(localdb)\MSSQLLocalDB",
            InitialCatalog = "TiendaBebes",
            IntegratedSecurity = true,
            TrustServerCertificate = true,
            MultipleActiveResultSets = true,
            ConnectTimeout = 30
        }.ConnectionString;

        public static SqlConnection ObtenerConexion()
        {
            AsegurarColumnaProveedorProducto();
            return new SqlConnection(cadenaConexion);
        }

        private static void AsegurarColumnaProveedorProducto()
        {
            if (migracionProveedorProductoLista)
                return;

            lock (bloqueoMigracion)
            {
                if (migracionProveedorProductoLista)
                    return;

                using SqlConnection conexion = new(cadenaConexion);
                conexion.Open();

                using SqlCommand comando = new(@"
                    IF COL_LENGTH(N'dbo.Productos', N'IdProveedor') IS NULL
                    BEGIN
                        ALTER TABLE dbo.Productos ADD IdProveedor INT NULL;
                    END;

                    IF COL_LENGTH(N'dbo.Productos', N'IdProveedor') IS NOT NULL
                       AND NOT EXISTS (
                           SELECT 1 FROM sys.foreign_keys
                           WHERE name = N'FK_Productos_Proveedores_App'
                             AND parent_object_id = OBJECT_ID(N'dbo.Productos'))
                    BEGIN
                        ALTER TABLE dbo.Productos
                        ADD CONSTRAINT FK_Productos_Proveedores_App
                        FOREIGN KEY (IdProveedor) REFERENCES dbo.Proveedores(IdProveedor);
                    END;", conexion);
                comando.ExecuteNonQuery();
                migracionProveedorProductoLista = true;
            }
        }
    }
}
