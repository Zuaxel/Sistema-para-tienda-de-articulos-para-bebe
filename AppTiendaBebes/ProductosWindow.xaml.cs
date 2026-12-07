using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using System.Text;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AppTiendaBebes
{
    public partial class ProductosView : UserControl
    {
        private readonly int administradorId;
        private int? productoSeleccionadoId;
        private readonly List<ImagenPendiente> imagenesPendientes = new();

        private sealed record ImagenPendiente(string NombreArchivo, string TipoMime, byte[] Datos);

        public ProductosView(int administradorId = 0)
        {
            InitializeComponent();
            this.administradorId = administradorId;
            btnEliminar.IsEnabled = false;
            btnGuardar.IsEnabled = false;
            CargarCategorias();
            CargarProveedores();
            CargarProductos();
        }

        private void CargarCategorias()
        {
            using SqlConnection conexion = Conexion.ObtenerConexion();
            using SqlDataAdapter adaptador = new SqlDataAdapter(
                "SELECT IdCategoria, Nombre FROM Categorias WHERE Estado = 1 ORDER BY Nombre;",
                conexion
            );
            DataTable categorias = new DataTable();
            adaptador.Fill(categorias);
            cmbCategoria.ItemsSource = categorias.DefaultView;
        }


        private void CargarProveedores()
        {
            using SqlConnection conexion = Conexion.ObtenerConexion();
            using SqlDataAdapter adaptador = new("SELECT IdProveedor, Nombre FROM Proveedores WHERE Estado=1 ORDER BY Nombre;", conexion);
            DataTable proveedores = new();
            adaptador.Fill(proveedores);
            DataRow sinProveedor = proveedores.NewRow();
            sinProveedor["IdProveedor"] = DBNull.Value;
            sinProveedor["Nombre"] = "Sin proveedor";
            proveedores.Rows.InsertAt(sinProveedor, 0);
            cmbProveedorProducto.ItemsSource = proveedores.DefaultView;
            cmbProveedorProducto.SelectedIndex = 0;
        }

        private void BtnNuevaCategoria_Click(object sender, RoutedEventArgs e)
        {
            TextBox entrada = new() { Width = 300, Height = 36, Margin = new Thickness(0, 8, 0, 16), MaxLength = 100 };
            Button guardar = new() { Content = "Guardar categoría", MinWidth = 145, Height = 40, Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#267BAA")!, Foreground = System.Windows.Media.Brushes.White };
            Button cancelar = new() { Content = "Cancelar", MinWidth = 100, Height = 40, Margin = new Thickness(8, 0, 0, 0) };
            StackPanel botones = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            botones.Children.Add(cancelar); botones.Children.Add(guardar);
            StackPanel contenido = new() { Margin = new Thickness(22) };
            contenido.Children.Add(new TextBlock { Text = "Nombre de la categoría", Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#354B5A")!, FontWeight = FontWeights.SemiBold });
            contenido.Children.Add(entrada); contenido.Children.Add(botones);
            Window dialogo = new()
            {
                Title = "Nueva categoría", Content = contenido, SizeToContent = SizeToContent.WidthAndHeight,
                WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = Window.GetWindow(this),
                ResizeMode = ResizeMode.NoResize, Background = System.Windows.Media.Brushes.White
            };
            cancelar.Click += (_, _) => dialogo.DialogResult = false;
            guardar.Click += (_, _) =>
            {
                string nombre = entrada.Text.Trim();
                if (nombre.Length == 0) { MessageBox.Show(dialogo, "Escribe el nombre de la categoría.", "Nueva categoría", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
                try
                {
                    using SqlConnection conexion = Conexion.ObtenerConexion(); conexion.Open();
                    using SqlCommand comando = new("INSERT INTO Categorias (Nombre, Descripcion, Estado) OUTPUT INSERTED.IdCategoria VALUES (@Nombre, @Descripcion, 1);", conexion);
                    comando.Parameters.Add("@Nombre", SqlDbType.VarChar, 100).Value = nombre;
                    comando.Parameters.Add("@Descripcion", SqlDbType.VarChar, 250).Value = "Categoría agregada desde Productos";
                    int id = Convert.ToInt32(comando.ExecuteScalar());
                    CargarCategorias(); cmbCategoria.SelectedValue = id; dialogo.DialogResult = true;
                }
                catch (Exception ex) { MessageBox.Show(dialogo, "No se pudo agregar la categoría. Comprueba que no exista otra con el mismo nombre.\n\n" + ex.Message, "Nueva categoría", MessageBoxButton.OK, MessageBoxImage.Error); }
            };
            dialogo.ShowDialog();
        }

        private void CargarProductos()
        {
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                using SqlDataAdapter adaptador = new SqlDataAdapter(
                    @"SELECT P.IdProducto, P.Nombre, P.IdCategoria, C.Nombre AS Categoria,
                             P.PrecioCompra, P.Precio AS PrecioVenta, P.Descripcion,
                             P.Industria, P.Stock, P.UnidadesPorPaquete, P.IdProveedor, COALESCE(PR.Nombre, 'Sin proveedor') AS Proveedor,
                             CASE WHEN P.Estado = 1 THEN 'Activo' ELSE 'Inactivo' END AS EstadoProducto,
                             P.Estado
                      FROM Productos P
                      INNER JOIN Categorias C ON C.IdCategoria = P.IdCategoria
                      LEFT JOIN Proveedores PR ON PR.IdProveedor = P.IdProveedor
                      WHERE P.Estado = 1
                      ORDER BY P.Nombre;",
                    conexion
                );

                DataTable productos = new DataTable();
                adaptador.Fill(productos);
                grillaProductos.ItemsSource = productos.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "No se pudieron cargar los productos. Ejecuta la actualización del esquema de productos.\n\n" + ex.Message,
                    "Error al cargar productos",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }

        private void GrillaProductos_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (grillaProductos.SelectedItem is not DataRowView fila)
                return;

            productoSeleccionadoId = Convert.ToInt32(fila["IdProducto"]);
            txtNombre.Text = fila["Nombre"].ToString();
            cmbCategoria.SelectedValue = Convert.ToInt32(fila["IdCategoria"]);
            txtPrecioCompra.Text = Convert.ToDecimal(fila["PrecioCompra"]).ToString("0.00", CultureInfo.CurrentCulture);
            txtPrecioVenta.Text = Convert.ToDecimal(fila["PrecioVenta"]).ToString("0.00", CultureInfo.CurrentCulture);
            txtDescripcion.Text = fila["Descripcion"] == DBNull.Value ? "" : fila["Descripcion"].ToString();
            txtIndustria.Text = fila["Industria"].ToString();
            txtStock.Text = Convert.ToInt32(fila["Stock"]).ToString(CultureInfo.CurrentCulture);
            txtUnidadesPorPaquete.Text = Convert.ToInt32(fila["UnidadesPorPaquete"]).ToString(CultureInfo.CurrentCulture);
            cmbProveedorProducto.SelectedValue = fila["IdProveedor"] == DBNull.Value ? null : fila["IdProveedor"];
            if (fila["IdProveedor"] == DBNull.Value) cmbProveedorProducto.SelectedIndex = 0;
            btnAgregar.IsEnabled = false;
            btnGuardar.IsEnabled = true;
            btnEliminar.IsEnabled = true;
            CargarImagenesExistentes(productoSeleccionadoId.Value);
        }

        private void BtnSeleccionarImagenes_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog dialogo = new()
            {
                Title = "Selecciona una o varias imágenes del producto",
                Filter = "Imágenes|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff|Todos los archivos|*.*",
                Multiselect = true,
                CheckFileExists = true
            };
            if (dialogo.ShowDialog() != true) return;

            try
            {
                foreach (string ruta in dialogo.FileNames)
                {
                    if (imagenesPendientes.Any(i => string.Equals(i.NombreArchivo, Path.GetFileName(ruta), StringComparison.OrdinalIgnoreCase)))
                        continue;
                    string mime = ObtenerTipoMime(Path.GetExtension(ruta));
                    imagenesPendientes.Add(new ImagenPendiente(Path.GetFileName(ruta), mime, File.ReadAllBytes(ruta)));
                    lstImagenesProducto.Items.Add(Path.GetFileName(ruta));
                }
                ActualizarEstadoImagenes();
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudieron leer las imágenes seleccionadas.\n\n" + ex.Message,
                    "Imágenes de producto", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string ObtenerTipoMime(string extension) => extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".bmp" => "image/bmp",
            ".gif" => "image/gif",
            ".tif" or ".tiff" => "image/tiff",
            _ => "application/octet-stream"
        };

        private void CargarImagenesExistentes(int idProducto)
        {
            imagenesPendientes.Clear();
            lstImagenesProducto.Items.Clear();
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                using SqlCommand comando = new("SELECT NombreArchivo FROM ImagenesProducto WHERE IdProducto=@IdProducto ORDER BY IdImagen;", conexion);
                comando.Parameters.Add("@IdProducto", SqlDbType.Int).Value = idProducto;
                conexion.Open();
                using SqlDataReader lector = comando.ExecuteReader();
                while (lector.Read()) lstImagenesProducto.Items.Add(lector.GetString(0));
                ActualizarEstadoImagenes();
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudieron cargar las imágenes. Ejecuta el script 'agregar imagenes a productos.sql'.\n\n" + ex.Message,
                    "Imágenes de producto", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ActualizarEstadoImagenes()
        {
            int total = lstImagenesProducto.Items.Count;
            txtEstadoImagenes.Text = total == 0 ? "Sin imágenes" : $"{total} imagen(es)";
        }

        private void GuardarImagenesPendientes(SqlTransaction transaccion, SqlConnection conexion, int idProducto)
        {
            foreach (ImagenPendiente imagen in imagenesPendientes)
            {
                using SqlCommand comando = new(
                    @"INSERT INTO ImagenesProducto (IdProducto, NombreArchivo, TipoMime, DatosImagen)
                      VALUES (@IdProducto, @NombreArchivo, @TipoMime, @DatosImagen);", conexion, transaccion);
                comando.Parameters.Add("@IdProducto", SqlDbType.Int).Value = idProducto;
                comando.Parameters.Add("@NombreArchivo", SqlDbType.NVarChar, 260).Value = imagen.NombreArchivo;
                comando.Parameters.Add("@TipoMime", SqlDbType.VarChar, 100).Value = imagen.TipoMime;
                comando.Parameters.Add("@DatosImagen", SqlDbType.VarBinary, -1).Value = imagen.Datos;
                comando.ExecuteNonQuery();
            }
        }

        private bool LeerFormulario(out string nombre, out int categoriaId, out string descripcion,
            out string industria, out decimal precioCompra, out decimal precioVenta, out int stock, out int unidadesPorPaquete, out int? proveedorId)
        {
            nombre = txtNombre.Text.Trim();
            descripcion = txtDescripcion.Text.Trim();
            industria = txtIndustria.Text.Trim();
            categoriaId = 0;
            precioCompra = 0;
            precioVenta = 0;
            stock = 0;
            unidadesPorPaquete = 1;
            proveedorId = null;

            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(industria) ||
                cmbCategoria.SelectedValue is null)
            {
                MessageBox.Show("Completa el nombre, la categoría y la industria.", "Datos incompletos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            categoriaId = Convert.ToInt32(cmbCategoria.SelectedValue);
            if (cmbProveedorProducto.SelectedValue is not null && cmbProveedorProducto.SelectedValue != DBNull.Value)
                proveedorId = Convert.ToInt32(cmbProveedorProducto.SelectedValue);
            if (!decimal.TryParse(txtPrecioCompra.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out precioCompra) ||
                !decimal.TryParse(txtPrecioVenta.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out precioVenta) ||
                precioCompra < 0 || precioVenta < 0 ||
                !int.TryParse(txtStock.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out stock) || stock < 0 ||
                !int.TryParse(txtUnidadesPorPaquete.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out unidadesPorPaquete) || unidadesPorPaquete < 1)
            {
                MessageBox.Show("Ingresa precios válidos, paquetes en stock (0 o más) y unidades por paquete (1 o más).", "Datos inválidos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            if (precioVenta < precioCompra)
            {
                MessageBox.Show("El precio de venta no puede ser menor que el precio de compra.",
                    "Precio de venta inválido", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            return true;
        }

        private void BtnMeter_Click(object sender, RoutedEventArgs e)
        {
            if (productoSeleccionadoId.HasValue)
            {
                MessageBox.Show("Tienes un producto seleccionado para editar. Usa Guardar cambios; para agregar otro, pulsa Limpiar primero.",
                    "Producto seleccionado", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (!LeerFormulario(out string nombre, out int categoriaId, out string descripcion,
                    out string industria, out decimal precioCompra, out decimal precioVenta, out int stock, out int unidadesPorPaquete, out int? proveedorId))
                return;

            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                conexion.Open();
                using SqlTransaction transaccion = conexion.BeginTransaction();
                using SqlCommand comando = new SqlCommand(
                    @"INSERT INTO Productos
                          (IdCategoria, IdProveedor, Nombre, Descripcion, PrecioCompra, Precio, Industria, Stock, UnidadesPorPaquete, Estado)
                      OUTPUT INSERTED.IdProducto
                      VALUES (@IdCategoria, @IdProveedor, @Nombre, @Descripcion, @PrecioCompra, @PrecioVenta, @Industria, @Stock, @UnidadesPorPaquete, 1);",
                    conexion, transaccion
                );

                AgregarParametrosProducto(comando, nombre, categoriaId, proveedorId, descripcion, industria, precioCompra, precioVenta, stock, unidadesPorPaquete);
                int nuevoId = Convert.ToInt32(comando.ExecuteScalar());
                if (stock > 0)
                    RegistrarMovimiento(transaccion, conexion, nuevoId, "Entrada", stock, "Stock inicial del producto");
                GuardarImagenesPendientes(transaccion, conexion, nuevoId);
                RegistroAuditoria.Registrar(conexion, transaccion, administradorId, "Agregó producto", "Productos",
                    $"ID {nuevoId}; {nombre}; categoría {categoriaId}; compra {precioCompra}; venta {precioVenta}; {stock} paquetes de {unidadesPorPaquete} unidades.");
                transaccion.Commit();
                CargarProductos();
                LimpiarFormulario();
                MessageBox.Show("Producto agregado.", "Productos", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo agregar el producto.\n\n" + ex.Message, "Error al agregar", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (productoSeleccionadoId is null)
            {
                MessageBox.Show("Selecciona un producto de la grilla para modificarlo. Para agregar uno nuevo, pulsa Agregar.", "Selecciona un producto", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!LeerFormulario(out string nombre, out int categoriaId, out string descripcion,
                    out string industria, out decimal precioCompra, out decimal precioVenta, out int stock, out int unidadesPorPaquete, out int? proveedorId))
                return;

            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                conexion.Open();
                using SqlTransaction transaccion = conexion.BeginTransaction();
                int stockAnterior;
                using (SqlCommand consultarStock = new("SELECT Stock FROM Productos WHERE IdProducto=@IdProducto;", conexion, transaccion))
                {
                    consultarStock.Parameters.Add("@IdProducto", SqlDbType.Int).Value = productoSeleccionadoId.Value;
                    object? valorStock = consultarStock.ExecuteScalar();
                    if (valorStock is null || valorStock == DBNull.Value)
                        throw new InvalidOperationException("El producto ya no existe.");
                    stockAnterior = Convert.ToInt32(valorStock);
                }
                using SqlCommand comando = new SqlCommand(
                    @"UPDATE Productos
                      SET IdCategoria = @IdCategoria,
                          IdProveedor = @IdProveedor,
                          Nombre = @Nombre,
                          Descripcion = @Descripcion,
                          PrecioCompra = @PrecioCompra,
                          Precio = @PrecioVenta,
                          Industria = @Industria,
                          Stock = @Stock,
                          UnidadesPorPaquete = @UnidadesPorPaquete
                      WHERE IdProducto = @IdProducto;",
                    conexion, transaccion
                );

                AgregarParametrosProducto(comando, nombre, categoriaId, proveedorId, descripcion, industria, precioCompra, precioVenta, stock, unidadesPorPaquete);
                comando.Parameters.Add("@IdProducto", SqlDbType.Int).Value = productoSeleccionadoId.Value;
                comando.ExecuteNonQuery();
                int diferenciaStock = stock - stockAnterior;
                if (diferenciaStock > 0)
                    RegistrarMovimiento(transaccion, conexion, productoSeleccionadoId.Value, "Entrada", diferenciaStock, "Aumento de stock desde Productos");
                else if (diferenciaStock < 0)
                    RegistrarMovimiento(transaccion, conexion, productoSeleccionadoId.Value, "Salida", Math.Abs(diferenciaStock), "Reducción de stock desde Productos");
                GuardarImagenesPendientes(transaccion, conexion, productoSeleccionadoId.Value);
                RegistroAuditoria.Registrar(conexion, transaccion, administradorId, "Modificó producto", "Productos",
                    $"ID {productoSeleccionadoId.Value}; {nombre}; compra {precioCompra}; venta {precioVenta}; stock {stock} paquetes de {unidadesPorPaquete} unidades; cambio de stock {diferenciaStock} paquetes.");
                transaccion.Commit();
                CargarProductos();
                LimpiarFormulario();
                MessageBox.Show("Cambios guardados.", "Productos", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudieron guardar los cambios.\n\n" + ex.Message, "Error al guardar", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (productoSeleccionadoId is null)
            {
                MessageBox.Show("Selecciona un producto de la grilla para eliminarlo.", "Selecciona un producto", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult confirmacion = MessageBox.Show(
                "El producto se quitará del catálogo y ya no aparecerá en Productos, Ventas ni Inventario. Se conservará el historial de ventas. ¿Continuar?",
                "Eliminar producto", MessageBoxButton.YesNo, MessageBoxImage.Question
            );
            if (confirmacion != MessageBoxResult.Yes)
                return;

            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                conexion.Open();
                using SqlTransaction transaccion = conexion.BeginTransaction();
                string nombreProducto = txtNombre.Text.Trim();
                using SqlCommand comando = new SqlCommand(
                    "UPDATE Productos SET Estado = 0 WHERE IdProducto = @IdProducto AND Estado = 1;", conexion, transaccion
                );
                comando.Parameters.Add("@IdProducto", SqlDbType.Int).Value = productoSeleccionadoId.Value;
                int afectadas = comando.ExecuteNonQuery();
                if (afectadas > 0) RegistroAuditoria.Registrar(conexion, transaccion, administradorId,
                    "Quitó producto", "Productos", $"ID {productoSeleccionadoId.Value}; {nombreProducto}; eliminado del catálogo.");
                transaccion.Commit();
                if (afectadas == 0)
                {
                    MessageBox.Show("El producto ya no está activo.", "Productos", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                CargarProductos();
                LimpiarFormulario();
                if (afectadas > 0)
                    MessageBox.Show("Producto eliminado del catálogo. El historial de ventas se conservó.", "Productos", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo eliminar el producto.\n\n" + ex.Message, "Error al eliminar", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void AgregarParametrosProducto(SqlCommand comando, string nombre, int categoriaId, int? proveedorId,
            string descripcion, string industria, decimal precioCompra, decimal precioVenta, int stock, int unidadesPorPaquete)
        {
            comando.Parameters.Add("@IdCategoria", SqlDbType.Int).Value = categoriaId;
            comando.Parameters.Add("@IdProveedor", SqlDbType.Int).Value = proveedorId.HasValue ? proveedorId.Value : DBNull.Value;
            comando.Parameters.Add("@Nombre", SqlDbType.VarChar, 150).Value = nombre;
            comando.Parameters.Add("@Descripcion", SqlDbType.VarChar, 300).Value = string.IsNullOrWhiteSpace(descripcion) ? DBNull.Value : descripcion;
            comando.Parameters.Add("@Industria", SqlDbType.VarChar, 150).Value = industria;
            comando.Parameters.Add("@Stock", SqlDbType.Int).Value = stock;
            comando.Parameters.Add("@UnidadesPorPaquete", SqlDbType.Int).Value = unidadesPorPaquete;

            SqlParameter parametroCompra = comando.Parameters.Add("@PrecioCompra", SqlDbType.Decimal);
            parametroCompra.Precision = 10;
            parametroCompra.Scale = 2;
            parametroCompra.Value = precioCompra;
            SqlParameter parametroVenta = comando.Parameters.Add("@PrecioVenta", SqlDbType.Decimal);
            parametroVenta.Precision = 10;
            parametroVenta.Scale = 2;
            parametroVenta.Value = precioVenta;
        }

        private void RegistrarMovimiento(SqlTransaction transaccion, SqlConnection conexion, int productoId,
            string tipo, int cantidad, string observacion)
        {
            using SqlCommand movimiento = new(
                @"INSERT INTO MovimientosInventario (IdProducto, IdAdministrador, TipoMovimiento, Cantidad, Observacion)
                  VALUES (@Producto, @Administrador, @Tipo, @Cantidad, @Observacion);", conexion, transaccion);
            movimiento.Parameters.Add("@Producto", SqlDbType.Int).Value = productoId;
            movimiento.Parameters.Add("@Administrador", SqlDbType.Int).Value = administradorId > 0 ? administradorId : DBNull.Value;
            movimiento.Parameters.Add("@Tipo", SqlDbType.VarChar, 10).Value = tipo;
            movimiento.Parameters.Add("@Cantidad", SqlDbType.Int).Value = cantidad;
            movimiento.Parameters.Add("@Observacion", SqlDbType.VarChar, 250).Value = observacion;
            movimiento.ExecuteNonQuery();
        }

        private void BtnLimpiar_Click(object sender, RoutedEventArgs e) => LimpiarFormulario();

        private void LimpiarFormulario()
        {
            productoSeleccionadoId = null;
            grillaProductos.SelectedItem = null;
            btnAgregar.IsEnabled = true;
            btnGuardar.IsEnabled = false;
            btnEliminar.IsEnabled = false;
            txtNombre.Clear();
            cmbCategoria.SelectedIndex = -1;
            cmbProveedorProducto.SelectedIndex = 0;
            txtDescripcion.Clear();
            txtIndustria.Clear();
            txtStock.Clear();
            txtUnidadesPorPaquete.Text = "1";
            txtPrecioCompra.Clear();
            txtPrecioVenta.Clear();
            imagenesPendientes.Clear();
            lstImagenesProducto.Items.Clear();
            ActualizarEstadoImagenes();
        }

        private void BtnImprimirReporte_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dialogo = new()
            {
                Title = "Guardar reporte de movimientos de productos",
                Filter = "Archivo CSV (*.csv)|*.csv",
                InitialDirectory = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Mi Tienda de Bebes", "Reportes descargados"),
                FileName = $"Movimientos_productos_{DateTime.Now:yyyyMMdd_HHmm}.csv",
                DefaultExt = ".csv", AddExtension = true, OverwritePrompt = true
            };
            try { Directory.CreateDirectory(dialogo.InitialDirectory); } catch { }
            if (dialogo.ShowDialog() != true) return;
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                    using SqlDataAdapter adaptador = new(@"SELECT FechaHora, Responsable, Accion, Detalle FROM (
                    SELECT AU.FechaAccion AS FechaHora,
                        COALESCE(NULLIF(CONCAT(A.Nombre, ' (', A.Usuario, ')'), ' ()'), 'Usuario no disponible') AS Responsable,
                        AU.Accion, AU.Detalle, AU.IdAuditoria AS Orden
                    FROM Auditoria AU LEFT JOIN Administradores A ON A.IdAdministrador=AU.IdAdministrador
                    WHERE AU.TablaAfectada='Productos'
                    UNION ALL
                    SELECT M.FechaMovimiento,
                        COALESCE(NULLIF(CONCAT(A.Nombre, ' (', A.Usuario, ')'), ' ()'), 'Usuario no disponible'),
                        CASE WHEN M.TipoMovimiento='Entrada' THEN 'Ingresó stock' ELSE 'Retiró stock' END,
                        CONCAT('Producto: ', P.Nombre, '; cantidad: ', COALESCE(M.CantidadPaquetes,M.Cantidad), ' paquetes y ',
                            COALESCE(M.CantidadUnidades,0), ' unidades sueltas; total unidades: ',
                            CASE WHEN M.CantidadPaquetes IS NULL THEN M.Cantidad * P.UnidadesPorPaquete ELSE M.Cantidad END,
                            '; tipo: ', M.TipoMovimiento, '; observación: ', COALESCE(M.Observacion,'')),
                        M.IdMovimiento
                    FROM MovimientosInventario M INNER JOIN Productos P ON P.IdProducto=M.IdProducto
                    LEFT JOIN Administradores A ON A.IdAdministrador=M.IdAdministrador
                    ) Movimientos ORDER BY FechaHora DESC, Orden DESC;", conexion);
                DataTable tabla = new(); adaptador.Fill(tabla);
                StringBuilder csv = new();
                csv.AppendLine("Fecha y hora;Responsable;Acción;Detalle");
                foreach (DataRow fila in tabla.Rows)
                    csv.AppendLine(string.Join(";", fila.ItemArray.Select(v => "\"" + Convert.ToString(v)?.Replace("\"", "\"\"") + "\"")));
                File.WriteAllText(dialogo.FileName, "\uFEFF" + csv, Encoding.UTF8);
                MessageBox.Show($"Reporte guardado en:\n{dialogo.FileName}\n\nMovimientos incluidos: {tabla.Rows.Count}", "Reporte de productos", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show("No se pudo generar el reporte. Ejecuta el script de creación/actualización de la base de datos.\n\n" + ex.Message, "Reporte de productos", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

    }
}
