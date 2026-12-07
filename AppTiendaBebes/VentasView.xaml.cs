using Microsoft.Data.Sqlite;
using Microsoft.Win32;
using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace AppTiendaBebes
{
    public partial class VentasView : UserControl
    {
        private readonly int administradorId;
        private int? productoSeleccionadoId;
        private int stockSeleccionado;
        private int unidadesSueltasSeleccionadas;
        private int unidadesPorPaqueteSeleccionadas = 1;
        private readonly DataTable carrito = new();

        public VentasView(int administradorId)
        {
            InitializeComponent(); this.administradorId = administradorId;
            carrito.Columns.Add("IdProducto", typeof(int)); carrito.Columns.Add("Nombre", typeof(string));
            carrito.Columns.Add("Cantidad", typeof(int)); carrito.Columns.Add("Unidades", typeof(int));
            carrito.Columns.Add("TotalUnidades", typeof(int)); carrito.Columns.Add("PrecioUnitario", typeof(decimal)); carrito.Columns.Add("Subtotal", typeof(decimal));
            carrito.Columns.Add("StockDisponible", typeof(int)); carrito.Columns.Add("UnidadesPorPaquete", typeof(int));
            grillaCarrito.ItemsSource = carrito.DefaultView; CargarProductos();
        }

        private void CargarProductos()
        {
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                using SqlDataAdapter adaptador = new("SELECT IdProducto, Nombre, Precio, Stock, UnidadesPorPaquete, UnidadesSueltas FROM Productos WHERE Estado=1 ORDER BY Nombre;", conexion);
                DataTable productos = new(); adaptador.Fill(productos); grillaProductosVenta.ItemsSource = productos.DefaultView;
                productoSeleccionadoId = null; stockSeleccionado = unidadesSueltasSeleccionadas = 0;
                txtProductoSeleccionado.Text = productos.Rows.Count == 0 ? "No hay productos activos registrados" : "Selecciona un producto de la lista";
            }
            catch (Exception ex) { MessageBox.Show("No se pudo cargar la lista. Ejecuta el script 'agregar ventas por paquete unidad.sql'.\n\n" + ex.Message, "Ventas", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void BtnActualizarCatalogo_Click(object sender, RoutedEventArgs e) => CargarProductos();

        public bool AgregarProductoDesdeInventario(int idProducto, int paquetes, int unidades)
        {
            CargarProductos();
            if (grillaProductosVenta.ItemsSource is not DataView productos)
                return false;
            foreach (DataRowView fila in productos)
            {
                if (Convert.ToInt32(fila["IdProducto"]) != idProducto) continue;
                grillaProductosVenta.SelectedItem = fila;
                grillaProductosVenta.ScrollIntoView(fila);
                return AgregarProductoAlCarrito(fila, paquetes, unidades);
            }

            MessageBox.Show("El producto ya no está activo o no aparece en la lista de ventas.", "Agregar a ventas", MessageBoxButton.OK, MessageBoxImage.Warning);
            return false;
        }

        private void GrillaProductosVenta_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (grillaProductosVenta.SelectedItem is not DataRowView fila) return;
            productoSeleccionadoId = Convert.ToInt32(fila["IdProducto"]); stockSeleccionado = Convert.ToInt32(fila["Stock"]);
            unidadesSueltasSeleccionadas = Convert.ToInt32(fila["UnidadesSueltas"]); unidadesPorPaqueteSeleccionadas = Convert.ToInt32(fila["UnidadesPorPaquete"]);
            decimal precio = Convert.ToDecimal(fila["Precio"]);
            txtProductoSeleccionado.Text = $"{fila["Nombre"]} | {precio:N2} por paquete ({unidadesPorPaqueteSeleccionadas} unidades) | Disponible: {stockSeleccionado} paquetes y {unidadesSueltasSeleccionadas} unidades sueltas";
            txtPaquetesVenta.Text = "0"; txtUnidadesVenta.Text = "1";
        }

        private void BtnAgregarAlCarrito_Click(object sender, RoutedEventArgs e)
        {
            if (productoSeleccionadoId is null || grillaProductosVenta.SelectedItem is not DataRowView producto)
            { MessageBox.Show("Selecciona un producto de la lista.", "Venta", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!int.TryParse(txtPaquetesVenta.Text, out int paquetes) || paquetes < 0 || !int.TryParse(txtUnidadesVenta.Text, out int unidades) || unidades < 0 || (paquetes == 0 && unidades == 0))
            { MessageBox.Show("Ingresa una cantidad válida: paquetes y/o unidades. Debe haber al menos uno de los dos.", "Venta", MessageBoxButton.OK, MessageBoxImage.Warning); return; }

            AgregarProductoAlCarrito(producto, paquetes, unidades);
        }

        private bool AgregarProductoAlCarrito(DataRowView producto, int paquetes, int unidades)
        {
            if (paquetes < 0 || unidades < 0 || (paquetes == 0 && unidades == 0))
            {
                MessageBox.Show("Ingresa al menos un paquete o una unidad, con cantidades no negativas.", "Venta", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            int idProducto = Convert.ToInt32(producto["IdProducto"]);
            int upp = Convert.ToInt32(producto["UnidadesPorPaquete"]);
            int disponible = Convert.ToInt32(producto["Stock"]) * upp + Convert.ToInt32(producto["UnidadesSueltas"]);
            int solicitado;
            try { solicitado = checked(paquetes * upp + unidades); }
            catch (OverflowException)
            {
                MessageBox.Show("La cantidad ingresada es demasiado grande.", "Venta", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            int indice = -1;
            for (int i = 0; i < carrito.Rows.Count; i++) if ((int)carrito.Rows[i]["IdProducto"] == idProducto) { indice = i; break; }
            int existente = indice >= 0 ? Convert.ToInt32(carrito.Rows[indice]["TotalUnidades"]) : 0;
            if (existente > disponible || solicitado > disponible - existente)
            { MessageBox.Show($"Stock insuficiente. Hay {producto["Stock"]} paquetes y {producto["UnidadesSueltas"]} unidades sueltas ({disponible} unidades en total).", "Venta", MessageBoxButton.OK, MessageBoxImage.Warning); return false; }

            int total = solicitado + existente;
            int paquetesFinal = total / upp, unidadesFinal = total % upp;
            decimal precioUnidad = Convert.ToDecimal(producto["Precio"]) / upp;
            if (indice >= 0)
            {
                carrito.Rows[indice]["Cantidad"] = paquetesFinal; carrito.Rows[indice]["Unidades"] = unidadesFinal;
                carrito.Rows[indice]["TotalUnidades"] = total; carrito.Rows[indice]["Subtotal"] = decimal.Round(total * precioUnidad, 2);
                carrito.Rows[indice]["StockDisponible"] = disponible;
            }
            else carrito.Rows.Add(idProducto, producto["Nombre"].ToString(), paquetesFinal, unidadesFinal, total,
                precioUnidad, decimal.Round(total * precioUnidad, 2), disponible, upp);
            ActualizarTotal();
            return true;
        }

        private void BtnAjustarUnidadCarrito_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button boton || boton.DataContext is not DataRowView fila || !int.TryParse(Convert.ToString(boton.Tag), out int cambio))
                return;

            int nuevaCantidad = Convert.ToInt32(fila["TotalUnidades"]) + cambio;
            if (nuevaCantidad < 0) return;
            if (nuevaCantidad > Convert.ToInt32(fila["StockDisponible"]))
            {
                MessageBox.Show("No puedes superar el stock disponible de este producto.", "Ajustar venta", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (nuevaCantidad == 0)
            {
                carrito.Rows.Remove(fila.Row);
                ActualizarTotal();
                return;
            }

            int upp = Convert.ToInt32(fila["UnidadesPorPaquete"]);
            fila["Cantidad"] = nuevaCantidad / upp;
            fila["Unidades"] = nuevaCantidad % upp;
            fila["TotalUnidades"] = nuevaCantidad;
            fila["Subtotal"] = decimal.Round(nuevaCantidad * Convert.ToDecimal(fila["PrecioUnitario"]), 2);
            grillaCarrito.Items.Refresh();
            ActualizarTotal();
        }

        private void BtnQuitarDelCarrito_Click(object sender, RoutedEventArgs e)
        {
            if (grillaCarrito.SelectedItem is not DataRowView fila) { MessageBox.Show("Selecciona un producto del carrito.", "Venta", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            carrito.Rows.Remove(fila.Row); ActualizarTotal();
        }

        private void ActualizarTotal()
        {
            decimal total = 0; foreach (DataRow item in carrito.Rows) total += Convert.ToDecimal(item["Subtotal"]);
            txtTotalVenta.Text = $"Total: {total:N2}";
        }

        private void BtnRegistrarVenta_Click(object sender, RoutedEventArgs e)
        {
            string comprador = txtNombreComprador.Text.Trim(), carnet = txtCarnetComprador.Text.Trim();
            if (comprador.Length == 0 || carnet.Length == 0) { MessageBox.Show("Ingresa el nombre del comprador y su carnet de identidad.", "Venta", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (carrito.Rows.Count == 0) { MessageBox.Show("Agrega al menos un producto.", "Venta", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (administradorId <= 0) { MessageBox.Show("No se pudo identificar al empleado de esta sesión.", "Venta", MessageBoxButton.OK, MessageBoxImage.Error); return; }

            int idPedido = 0;
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion(); conexion.Open(); using SqlTransaction tx = conexion.BeginTransaction();
                try
                {
                    decimal totalPedido = 0;
                    foreach (DataRow item in carrito.Rows)
                    {
                        using SqlCommand q = new("SELECT Precio, Stock, UnidadesSueltas, UnidadesPorPaquete FROM Productos WHERE IdProducto=@Id AND Estado=1;", conexion, tx);
                        q.Parameters.Add("@Id", SqlDbType.Int).Value = item["IdProducto"];
                        using SqlDataReader rd = q.ExecuteReader(); if (!rd.Read()) throw new InvalidOperationException($"{item["Nombre"]} ya no está activo.");
                        decimal precioPaquete = rd.GetDecimal(0); int paquetesStock = rd.GetInt32(1), sueltasStock = rd.GetInt32(2), upp = rd.GetInt32(3); rd.Close();
                        int solicitado = Convert.ToInt32(item["TotalUnidades"]), disponible = paquetesStock * upp + sueltasStock;
                        if (solicitado > disponible) throw new InvalidOperationException($"Stock insuficiente para {item["Nombre"]}. Disponible: {disponible} unidades.");
                        item["PrecioUnitario"] = precioPaquete / upp; item["Subtotal"] = decimal.Round(solicitado * precioPaquete / upp, 2);
                        totalPedido += Convert.ToDecimal(item["Subtotal"]);
                    }

                    using (SqlCommand create = new(@"INSERT INTO Pedidos (IdCliente, NombreCliente, CarnetCliente, IdAdministrador, FechaPedido, Estado, Total)
                        VALUES (NULL,@Comprador,@Carnet,@Admin,datetime('now','localtime'),'Pagado',@Total) RETURNING IdPedido;", conexion, tx))
                    {
                        create.Parameters.Add("@Comprador", SqlDbType.VarChar, 100).Value = comprador; create.Parameters.Add("@Carnet", SqlDbType.VarChar, 30).Value = carnet;
                        create.Parameters.Add("@Admin", SqlDbType.Int).Value = administradorId;
                        SqlParameter p = create.Parameters.Add("@Total", SqlDbType.Decimal); p.Precision = 12; p.Scale = 2; p.Value = totalPedido;
                        idPedido = Convert.ToInt32(create.ExecuteScalar());
                    }

                    foreach (DataRow item in carrito.Rows)
                    {
                        int id = Convert.ToInt32(item["IdProducto"]), qty = Convert.ToInt32(item["TotalUnidades"]);
                        // Mantiene paquetes cerrados y unidades sueltas según la existencia restante.
                        using SqlCommand deduct = new(@"UPDATE Productos SET
                            UnidadesSueltas=(Stock*UnidadesPorPaquete+UnidadesSueltas-@Venta)%UnidadesPorPaquete,
                            Stock=(Stock*UnidadesPorPaquete+UnidadesSueltas-@Venta)/UnidadesPorPaquete
                            WHERE IdProducto=@Id AND Estado=1 AND Stock*UnidadesPorPaquete+UnidadesSueltas>=@Venta;", conexion, tx);
                        deduct.Parameters.Add("@Venta", SqlDbType.Int).Value = qty; deduct.Parameters.Add("@Id", SqlDbType.Int).Value = id;
                        if (deduct.ExecuteNonQuery() != 1) throw new InvalidOperationException($"El stock de {item["Nombre"]} cambió. Actualiza la lista e intenta otra vez.");

                        using SqlCommand detail = new("INSERT INTO DetallePedido (IdPedido,IdProducto,Cantidad,CantidadPaquetes,CantidadUnidades,PrecioUnitario) VALUES (@Pedido,@Producto,@Total,@Paquetes,@Unidades,@Precio);", conexion, tx);
                        detail.Parameters.Add("@Pedido", SqlDbType.Int).Value = idPedido; detail.Parameters.Add("@Producto", SqlDbType.Int).Value = id;
                        detail.Parameters.Add("@Total", SqlDbType.Int).Value = qty; detail.Parameters.Add("@Paquetes", SqlDbType.Int).Value = item["Cantidad"];
                        detail.Parameters.Add("@Unidades", SqlDbType.Int).Value = item["Unidades"];
                        SqlParameter price = detail.Parameters.Add("@Precio", SqlDbType.Decimal); price.Precision = 10; price.Scale = 2; price.Value = item["PrecioUnitario"]; detail.ExecuteNonQuery();

                        using SqlCommand movement = new(@"INSERT INTO MovimientosInventario (IdProducto,IdAdministrador,TipoMovimiento,Cantidad,CantidadPaquetes,CantidadUnidades,Observacion)
                            VALUES (@Producto,@Admin,'Salida',@Total,@Paquetes,@Unidades,@Obs);", conexion, tx);
                        movement.Parameters.Add("@Producto", SqlDbType.Int).Value = id; movement.Parameters.Add("@Admin", SqlDbType.Int).Value = administradorId;
                        movement.Parameters.Add("@Total", SqlDbType.Int).Value = qty; movement.Parameters.Add("@Paquetes", SqlDbType.Int).Value = item["Cantidad"];
                        movement.Parameters.Add("@Unidades", SqlDbType.Int).Value = item["Unidades"];
                        movement.Parameters.Add("@Obs", SqlDbType.VarChar, 250).Value = $"Venta {idPedido}: {item["Cantidad"]} paquete(s) y {item["Unidades"]} unidad(es) sueltas"; movement.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
                catch { tx.Rollback(); throw; }
                carrito.Clear(); ActualizarTotal(); txtNombreComprador.Clear(); txtCarnetComprador.Clear(); CargarProductos();
                MessageBox.Show($"Venta registrada correctamente. Número de venta: {idPedido}.", "Venta completada", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show("No se pudo registrar la venta. Ejecuta 'agregar ventas por paquete unidad.sql' y vuelve a intentarlo.\n\n" + ex.Message, "Error al vender", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void BtnDescargarReporte_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new() { Title = "Guardar reporte de ventas", Filter = "Archivo CSV (*.csv)|*.csv",
                InitialDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Mi Tienda de Bebes", "Reportes descargados"),
                FileName = $"Reporte_ventas_{DateTime.Now:yyyyMMdd_HHmm}.csv", DefaultExt = ".csv", AddExtension = true, OverwritePrompt = true };
            try { Directory.CreateDirectory(dlg.InitialDirectory); } catch { }
            if (dlg.ShowDialog() != true) return;
            try
            {
                using SqlConnection c = Conexion.ObtenerConexion();
                using SqlDataAdapter da = new(@"SELECT PE.FechaPedido AS FechaHora, PE.NombreCliente AS Comprador, PE.CarnetCliente AS Carnet,
                    A.Nombre AS Vendedor, A.Usuario, P.Nombre AS Producto,
                    COALESCE(D.CantidadPaquetes,D.Cantidad) AS Paquetes,
                    COALESCE(D.CantidadUnidades,0) AS UnidadesSueltas,
                    CASE WHEN D.CantidadPaquetes IS NULL THEN D.Cantidad*P.UnidadesPorPaquete
                         ELSE D.CantidadPaquetes*P.UnidadesPorPaquete+COALESCE(D.CantidadUnidades,0) END AS TotalUnidades,
                    D.PrecioUnitario AS PrecioPorUnidad,
                    D.Cantidad*D.PrecioUnitario AS Importe, PE.Total AS TotalVenta, PE.Estado
                    FROM Pedidos PE INNER JOIN DetallePedido D ON D.IdPedido=PE.IdPedido
                    INNER JOIN Productos P ON P.IdProducto=D.IdProducto LEFT JOIN Administradores A ON A.IdAdministrador=PE.IdAdministrador
                    WHERE PE.Estado IN ('Pagado','Enviado','Entregado') ORDER BY PE.FechaPedido DESC, PE.IdPedido DESC, P.Nombre;", c);
                DataTable data = new(); da.Fill(data); StringBuilder csv = new();
                csv.AppendLine("Fecha y hora;Comprador;Carnet;Vendedor;Usuario;Producto;Paquetes;Unidades sueltas;Total unidades;Precio por unidad;Importe de línea;Total venta;Estado");
                foreach (DataRow row in data.Rows) csv.AppendLine(string.Join(";", row.ItemArray.Select(v => "\"" + Convert.ToString(v)?.Replace("\"", "\"\"") + "\"")));
                File.WriteAllText(dlg.FileName, "\uFEFF" + csv, Encoding.UTF8);
                MessageBox.Show($"Reporte descargado en:\n{dlg.FileName}\n\nDetalle de ventas incluido: {data.Rows.Count} línea(s).", "Reporte de ventas", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show("No se pudo descargar el reporte. Ejecuta el script 'agregar ventas por paquete unidad.sql'.\n\n" + ex.Message, "Reporte de ventas", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
    }
}
