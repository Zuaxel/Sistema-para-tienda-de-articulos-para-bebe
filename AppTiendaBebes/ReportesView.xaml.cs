using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace AppTiendaBebes
{
    public partial class ReportesView : UserControl
    {
        private DataTable reporteActual = new();
        private DataTable detalleActual = new();
        private DateTime desdeActual;
        private DateTime hastaActual;
        private string tipoActual = "Ventas";

        public ReportesView()
        {
            InitializeComponent();
            dpFechaInicio.SelectedDate = DateTime.Today;
            dpFechaFin.SelectedDate = DateTime.Today;
            cmbPeriodo.SelectedIndex = 0;
            btnReporteVentas.Tag = "Selected";
            ConsultarReporte();
        }

        private void CmbPeriodo_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            panelFechaFin.Visibility = cmbPeriodo.SelectedIndex == 4 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void BtnConsultar_Click(object sender, RoutedEventArgs e) => ConsultarReporte();

        private void BtnReporteProductos_Click(object sender, RoutedEventArgs e) => SeleccionarTipo("Productos", btnReporteProductos);
        private void BtnReporteInventario_Click(object sender, RoutedEventArgs e) => SeleccionarTipo("Inventario", btnReporteInventario);
        private void BtnReporteVentas_Click(object sender, RoutedEventArgs e) => SeleccionarTipo("Ventas", btnReporteVentas);
        private void BtnReporteProveedores_Click(object sender, RoutedEventArgs e) => SeleccionarTipo("Proveedores", btnReporteProveedores);

        private void SeleccionarTipo(string tipo, Button botonActivo)
        {
            tipoActual = tipo;
            Button[] botones = { btnReporteProductos, btnReporteInventario, btnReporteVentas, btnReporteProveedores };
            foreach (Button boton in botones)
            {
                boton.Tag = null;
                boton.Background = System.Windows.Media.Brushes.White;
                boton.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#354B5A")!;
            }
            botonActivo.Tag = "Selected";
            botonActivo.Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#267BAA")!;
            botonActivo.Foreground = System.Windows.Media.Brushes.White;
            ConsultarReporte();
        }

        private bool ObtenerRango(out DateTime desde, out DateTime hasta)
        {
            desde = DateTime.Today;
            hasta = desde.AddDays(1);
            if (dpFechaInicio.SelectedDate is not DateTime fecha)
            {
                MessageBox.Show("Selecciona una fecha de referencia.", "Reportes", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            fecha = fecha.Date;
            switch (cmbPeriodo.SelectedIndex)
            {
                case 1:
                    int diasDesdeLunes = ((int)fecha.DayOfWeek + 6) % 7;
                    desde = fecha.AddDays(-diasDesdeLunes);
                    hasta = desde.AddDays(7);
                    break;
                case 2:
                    desde = new DateTime(fecha.Year, fecha.Month, 1);
                    hasta = desde.AddMonths(1);
                    break;
                case 3:
                    desde = new DateTime(fecha.Year, 1, 1);
                    hasta = desde.AddYears(1);
                    break;
                case 4:
                    if (dpFechaFin.SelectedDate is not DateTime fechaFin)
                    {
                        MessageBox.Show("Selecciona la fecha final del rango.", "Reportes", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return false;
                    }
                    if (fechaFin.Date < fecha)
                    {
                        MessageBox.Show("La fecha final no puede ser anterior a la fecha inicial.", "Rango inválido", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return false;
                    }
                    desde = fecha;
                    hasta = fechaFin.Date.AddDays(1);
                    break;
                default:
                    desde = fecha;
                    hasta = fecha.AddDays(1);
                    break;
            }
            return true;
        }

        private void ConsultarReporte()
        {
            if (!ObtenerRango(out DateTime desde, out DateTime hasta)) return;
            desdeActual = desde;
            hastaActual = hasta;
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                string consulta = tipoActual switch
                {
                    "Productos" =>
                        @"SELECT P.IdProducto AS IdReferencia, P.IdProducto AS Codigo,
                                 P.Nombre AS Producto, C.Nombre AS Categoria,
                                 P.PrecioCompra AS PrecioCompra, P.Precio AS PrecioVenta,
                                 COALESCE(P.Industria, '') AS Industria,
                                 COALESCE(P.Descripcion, '') AS Descripcion,
                                 P.Stock AS PaquetesEnStock, P.UnidadesSueltas, P.UnidadesPorPaquete,
                                 P.Stock * P.UnidadesPorPaquete + P.UnidadesSueltas AS UnidadesTotales,
                                 CASE WHEN P.Stock = 0 THEN 'Sin existencias'
                                      WHEN P.Stock <= 5 THEN 'Poco stock' ELSE 'Disponible' END AS EstadoStock,
                                 P.FechaRegistro AS FechaAgregado,
                                 CASE WHEN P.FechaRegistro >= @Desde AND P.FechaRegistro < @Hasta THEN 'Sí' ELSE 'No' END AS AgregadoEnPeriodo
                          FROM Productos P INNER JOIN Categorias C ON C.IdCategoria = P.IdCategoria
                          WHERE P.Estado = 1 ORDER BY P.Nombre;",
                    "Inventario" =>
                        @"SELECT M.IdMovimiento AS IdReferencia, M.IdMovimiento AS Movimiento,
                                 M.FechaMovimiento AS Fecha, P.Nombre AS Producto,
                                 M.TipoMovimiento AS Tipo, COALESCE(M.CantidadPaquetes,M.Cantidad) AS Paquetes,
                                 COALESCE(M.CantidadUnidades,0) AS UnidadesSueltas,
                                 CASE WHEN M.CantidadPaquetes IS NULL THEN M.Cantidad * P.UnidadesPorPaquete ELSE M.Cantidad END AS TotalUnidades,
                                 P.Stock AS PaquetesActuales, P.UnidadesSueltas AS UnidadesSueltasActuales,
                                 P.Stock * P.UnidadesPorPaquete + P.UnidadesSueltas AS UnidadesTotalesActuales,
                                 COALESCE(NULLIF(CONCAT(A.Nombre, ' (', A.Usuario, ')'), ' ()'), 'No registrado') AS Responsable,
                                 COALESCE(M.Observacion, '') AS Observacion
                          FROM MovimientosInventario M
                          INNER JOIN Productos P ON P.IdProducto = M.IdProducto
                          LEFT JOIN Administradores A ON A.IdAdministrador = M.IdAdministrador
                          WHERE M.FechaMovimiento >= @Desde AND M.FechaMovimiento < @Hasta
                          ORDER BY M.FechaMovimiento DESC, M.IdMovimiento DESC;",
                    "Proveedores" =>
                        @"SELECT CP.IdCompraProveedor AS IdReferencia, CP.IdCompraProveedor AS Compra,
                                 CP.FechaCompra AS Fecha, COALESCE(PR.Nombre, 'Sin proveedor') AS Proveedor, CP.Estado,
                                 COUNT(DISTINCT D.IdProducto) AS Productos,
                                 COALESCE(SUM(D.Cantidad), 0) AS Unidades, CP.Total,
                                 COALESCE(NULLIF(CONCAT(A.Nombre, ' (', A.Usuario, ')'), ' ()'), 'No registrado') AS RegistradoPor
                          FROM ComprasProveedor CP
                          LEFT JOIN Proveedores PR ON PR.IdProveedor = CP.IdProveedor
                          LEFT JOIN DetalleCompraProveedor D ON D.IdCompraProveedor = CP.IdCompraProveedor
                          LEFT JOIN Administradores A ON A.IdAdministrador = CP.IdAdministrador
                          WHERE CP.FechaCompra >= @Desde AND CP.FechaCompra < @Hasta
                          GROUP BY CP.IdCompraProveedor, CP.FechaCompra, PR.Nombre, CP.Estado, CP.Total, A.Nombre, A.Usuario
                          ORDER BY CP.FechaCompra DESC, CP.IdCompraProveedor DESC;",
                    _ =>
                        @"SELECT PE.IdPedido AS IdReferencia, PE.IdPedido AS Venta,
                                 PE.FechaPedido AS Fecha, COALESCE(NULLIF(PE.NombreCliente, ''),
                                      NULLIF(LTRIM(RTRIM(CONCAT(C.Nombre, ' ', C.Apellido))), ''), 'Cliente de paso') AS Comprador,
                                 PE.CarnetCliente AS Carnet,
                                 COUNT(DISTINCT D.IdProducto) AS Productos,
                                 SUM(COALESCE(D.CantidadPaquetes,D.Cantidad)) AS Paquetes,
                                 SUM(CASE WHEN D.CantidadPaquetes IS NULL THEN D.Cantidad * P.UnidadesPorPaquete
                                          ELSE D.CantidadPaquetes * P.UnidadesPorPaquete + COALESCE(D.CantidadUnidades,0) END) AS Unidades,
                                 PE.Total, COALESCE(NULLIF(CONCAT(A.Nombre, ' (', A.Usuario, ')'), ' ()'), 'No registrado') AS Vendedor,
                                 PE.Estado
                          FROM Pedidos PE
                          INNER JOIN DetallePedido D ON D.IdPedido = PE.IdPedido
                          INNER JOIN Productos P ON P.IdProducto = D.IdProducto
                          LEFT JOIN Clientes C ON C.IdCliente = PE.IdCliente
                          LEFT JOIN Administradores A ON A.IdAdministrador = PE.IdAdministrador
                          WHERE PE.FechaPedido >= @Desde AND PE.FechaPedido < @Hasta
                            AND PE.Estado IN ('Pagado', 'Enviado', 'Entregado')
                          GROUP BY PE.IdPedido, PE.FechaPedido, PE.NombreCliente, PE.CarnetCliente, PE.ApellidoCliente,
                                   C.Nombre, C.Apellido, PE.Total, A.Nombre, A.Usuario, PE.Estado
                          ORDER BY PE.FechaPedido DESC, PE.IdPedido DESC;"
                };

                using SqlDataAdapter adaptador = new(consulta, conexion);
                adaptador.SelectCommand!.Parameters.Add("@Desde", SqlDbType.DateTime2).Value = desde;
                adaptador.SelectCommand.Parameters.Add("@Hasta", SqlDbType.DateTime2).Value = hasta;
                DataTable datos = new();
                adaptador.Fill(datos);

                DataTable detalle = tipoActual switch
                {
                    "Ventas" => CargarDetalle(conexion,
                        @"SELECT PE.IdPedido AS IdReferencia, PE.IdPedido AS Venta,
                                 COALESCE(NULLIF(PE.NombreCliente, ''), NULLIF(LTRIM(RTRIM(CONCAT(C.Nombre, ' ', C.Apellido))), ''), 'Cliente de paso') AS Comprador,
                                 PE.CarnetCliente AS Carnet, P.Nombre AS Producto,
                                 COALESCE(D.CantidadPaquetes,D.Cantidad) AS Paquetes, COALESCE(D.CantidadUnidades,0) AS UnidadesSueltas,
                                 CASE WHEN D.CantidadPaquetes IS NULL THEN D.Cantidad * P.UnidadesPorPaquete
                                      ELSE D.CantidadPaquetes * P.UnidadesPorPaquete + COALESCE(D.CantidadUnidades,0) END AS UnidadesTotales,
                                 D.PrecioUnitario AS PrecioPorUnidad,
                                 D.Cantidad * D.PrecioUnitario AS Importe
                          FROM Pedidos PE INNER JOIN DetallePedido D ON D.IdPedido = PE.IdPedido
                          INNER JOIN Productos P ON P.IdProducto = D.IdProducto
                          LEFT JOIN Clientes C ON C.IdCliente = PE.IdCliente
                          WHERE PE.FechaPedido >= @Desde AND PE.FechaPedido < @Hasta
                            AND PE.Estado IN ('Pagado', 'Enviado', 'Entregado')
                          ORDER BY PE.IdPedido DESC, P.Nombre;", desde, hasta),
                    "Proveedores" => CargarDetalle(conexion,
                        @"SELECT CP.IdCompraProveedor AS IdReferencia, CP.IdCompraProveedor AS Compra,
                                 COALESCE(PR.Nombre, 'Sin proveedor') AS Proveedor, P.Nombre AS Producto, D.Cantidad,
                                 D.CostoUnitario, D.Cantidad * D.CostoUnitario AS Importe
                          FROM ComprasProveedor CP
                          INNER JOIN DetalleCompraProveedor D ON D.IdCompraProveedor = CP.IdCompraProveedor
                          INNER JOIN Productos P ON P.IdProducto = D.IdProducto
                          LEFT JOIN Proveedores PR ON PR.IdProveedor = CP.IdProveedor
                          WHERE CP.FechaCompra >= @Desde AND CP.FechaCompra < @Hasta
                          ORDER BY CP.IdCompraProveedor DESC, P.Nombre;", desde, hasta),
                    _ => new DataTable()
                };

                reporteActual = datos;
                detalleActual = detalle;
                grillaReporte.ItemsSource = reporteActual.DefaultView;
                grillaDetalleReporte.ItemsSource = null;
                OcultarColumnaReferencia(grillaReporte);
                OcultarColumnaReferencia(grillaDetalleReporte);
                bool tieneDetalle = tipoActual is "Ventas" or "Proveedores";
                grillaDetalleReporte.Visibility = tieneDetalle ? Visibility.Visible : Visibility.Collapsed;
                txtDetalleTitulo.Visibility = tieneDetalle ? Visibility.Visible : Visibility.Collapsed;
                ((Grid)Content).RowDefinitions[4].Height = tieneDetalle ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
                txtDetalleTitulo.Text = tipoActual switch
                {
                    "Proveedores" => "Selecciona una compra para ver los productos recibidos",
                    "Ventas" => "Selecciona una venta para ver los productos vendidos",
                    _ => string.Empty
                };
                ActualizarTituloDeReporte();
            }
            catch (Exception ex)
            {
                reporteActual = new DataTable();
                detalleActual = new DataTable();
                grillaReporte.ItemsSource = null;
                grillaDetalleReporte.ItemsSource = null;
                MessageBox.Show($"No se pudo cargar el reporte de {tipoActual}.\n\n{ex.Message}", "Reportes", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ActualizarTituloDeReporte()
        {
            // Reemplaza el encabezado del detalle según el tipo de reporte.
            if (tipoActual == "Productos")
                txtDetalleTitulo.Text = $"Stock actual y productos agregados del {desdeActual:dd/MM/yyyy} al {hastaActual.AddDays(-1):dd/MM/yyyy}";
            else if (tipoActual == "Inventario")
                txtDetalleTitulo.Text = $"Movimientos de inventario del {desdeActual:dd/MM/yyyy} al {hastaActual.AddDays(-1):dd/MM/yyyy}";
        }

        private static DataTable CargarDetalle(SqlConnection conexion, string consulta, DateTime desde, DateTime hasta)
        {
            using SqlDataAdapter adaptador = new(consulta, conexion);
                adaptador.SelectCommand!.Parameters.Add("@Desde", SqlDbType.DateTime2).Value = desde;
            adaptador.SelectCommand.Parameters.Add("@Hasta", SqlDbType.DateTime2).Value = hasta;
            DataTable datos = new();
            adaptador.Fill(datos);
            return datos;
        }

        private static void OcultarColumnaReferencia(DataGrid grilla)
        {
            foreach (DataGridColumn columna in grilla.Columns)
                if (columna.Header?.ToString() == "IdReferencia") columna.Visibility = Visibility.Collapsed;
        }

        private void GrillaReporte_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (tipoActual is not ("Ventas" or "Proveedores") || grillaReporte.SelectedItem is not DataRowView fila) return;
            int referencia = Convert.ToInt32(fila["IdReferencia"]);
            DataView vista = new(detalleActual) { RowFilter = "IdReferencia = " + referencia.ToString(CultureInfo.InvariantCulture) };
            grillaDetalleReporte.ItemsSource = vista;
            OcultarColumnaReferencia(grillaDetalleReporte);
            string persona = tipoActual == "Ventas" ? Convert.ToString(fila["Comprador"]) ?? "" : Convert.ToString(fila["Proveedor"]) ?? "";
            txtDetalleTitulo.Text = tipoActual == "Ventas"
                ? $"Productos vendidos a {persona} (venta #{referencia})"
                : $"Productos recibidos de {persona} (compra #{referencia})";
        }

        private bool ValidarExportacion()
        {
            if (reporteActual.Rows.Count == 0)
            {
                MessageBox.Show("No hay datos para exportar con el período y reporte seleccionados.", "Reportes", MessageBoxButton.OK, MessageBoxImage.Information);
                return false;
            }
            return true;
        }

        private void BtnDescargarPdf_Click(object sender, RoutedEventArgs e)
        {
            if (!ValidarExportacion()) return;
            string carpetaInicial = ObtenerCarpetaDescargas();
            SaveFileDialog dialogo = new()
            {
                Title = "Elige dónde guardar el reporte PDF",
                Filter = "Documento PDF (*.pdf)|*.pdf",
                InitialDirectory = carpetaInicial,
                FileName = $"Reporte_{tipoActual}_{desdeActual:yyyyMMdd}_{hastaActual.AddDays(-1):yyyyMMdd}.pdf",
                DefaultExt = ".pdf", AddExtension = true, OverwritePrompt = true
            };
            if (dialogo.ShowDialog() != true) return;
            try
            {
                ExportarPdf(dialogo.FileName);
                MessageBox.Show("El reporte PDF se guardó en:\n" + dialogo.FileName, "Reporte exportado", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo crear el archivo PDF.\n\n" + ex.Message, "Error al exportar", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static string ObtenerCarpetaDescargas()
        {
            string carpeta = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "Mi Tienda de Bebes", "Reportes descargados");
            Directory.CreateDirectory(carpeta);
            return carpeta;
        }

        private void ExportarPdf(string ruta)
        {
            byte[] documento = ReportePdfVisual.Crear(reporteActual, detalleActual, tipoActual, RangoTexto());
            File.WriteAllBytes(ruta, documento);
        }

        private string RangoTexto() => $"{desdeActual:dd/MM/yyyy} - {hastaActual.AddDays(-1):dd/MM/yyyy}";
    }
}
