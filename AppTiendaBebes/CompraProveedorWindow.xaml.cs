using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace AppTiendaBebes
{
    public partial class CompraProveedorWindow : UserControl
    {
        private sealed record LineaCompra(int IdProducto, string Producto, int Paquetes, int Unidades,
            int TotalUnidades, int UnidadesPorPaquete, int StockActual, int UnidadesSueltasActuales,
            decimal CostoUnitario, decimal Subtotal);

        private readonly int administradorId;
        private readonly DataTable carrito = new();
        private int? idProveedorSeleccionado;
        private string nombreProveedorSeleccionado = "Sin proveedor";

        public event Action<bool>? Finalizado;

        public CompraProveedorWindow(int administradorId)
        {
            InitializeComponent();
            this.administradorId = administradorId;
            carrito.Columns.Add("IdProducto", typeof(int));
            carrito.Columns.Add("Producto", typeof(string));
            carrito.Columns.Add("Paquetes", typeof(int));
            carrito.Columns.Add("Unidades", typeof(int));
            carrito.Columns.Add("TotalUnidades", typeof(int));
            carrito.Columns.Add("UnidadesPorPaquete", typeof(int));
            carrito.Columns.Add("CostoUnitario", typeof(decimal));
            carrito.Columns.Add("Subtotal", typeof(decimal));
            grillaCompra.ItemsSource = carrito.DefaultView;
            CargarProveedores();
            CargarProductos();
        }

        private void CargarProveedores()
        {
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                using SqlDataAdapter adaptador = new(
                    "SELECT IdProveedor, Nombre, Telefono, Direccion FROM Proveedores WHERE Estado=1 ORDER BY Nombre;", conexion);
                DataTable proveedores = new();
                adaptador.Fill(proveedores);
                grillaProveedores.ItemsSource = proveedores.DefaultView;
                if (proveedores.Rows.Count == 0)
                    txtInfoProducto.Text = "No hay proveedores activos. La compra puede registrarse como Sin proveedor.";
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudieron cargar los proveedores.\n\n" + ex.Message,
                    "Compra a proveedor", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnUsarProveedor_Click(object sender, RoutedEventArgs e) => AplicarProveedorSeleccionado();

        private void GrillaProveedores_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e) => AplicarProveedorSeleccionado();

        private void AplicarProveedorSeleccionado()
        {
            if (grillaProveedores.SelectedItem is not DataRowView proveedor)
            {
                MessageBox.Show("Selecciona un proveedor de la lista.", "Compra a proveedor", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            idProveedorSeleccionado = Convert.ToInt32(proveedor["IdProveedor"]);
            nombreProveedorSeleccionado = Convert.ToString(proveedor["Nombre"]) ?? "Proveedor";
            txtProveedorSeleccionado.Text = nombreProveedorSeleccionado;
        }

        private void BtnSinProveedor_Click(object sender, RoutedEventArgs e)
        {
            idProveedorSeleccionado = null;
            nombreProveedorSeleccionado = "Sin proveedor";
            txtProveedorSeleccionado.Text = nombreProveedorSeleccionado;
        }

        private void CargarProductos()
        {
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                using SqlDataAdapter adaptador = new(
                    @"SELECT IdProducto, Nombre, PrecioCompra, Stock, UnidadesSueltas, UnidadesPorPaquete
                      FROM Productos WHERE Estado=1 ORDER BY Nombre;", conexion);
                DataTable productos = new();
                adaptador.Fill(productos);
                cmbProducto.ItemsSource = productos.DefaultView;
                if (productos.Rows.Count == 0)
                    txtInfoProducto.Text = "No hay productos activos para agregar a la compra.";
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudieron cargar los productos.\n\n" + ex.Message,
                    "Compra a proveedor", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CmbProducto_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbProducto.SelectedItem is not DataRowView producto) return;
            int unidadesPorPaquete = Convert.ToInt32(producto["UnidadesPorPaquete"]);
            txtInfoProducto.Text = $"Costo registrado: {Convert.ToDecimal(producto["PrecioCompra"]):N2} por paquete de {unidadesPorPaquete} unidad(es). " +
                                   $"Existencia actual: {producto["Stock"]} paquete(s) y {producto["UnidadesSueltas"]} unidad(es) sueltas.";
        }

        private void BtnAgregar_Click(object sender, RoutedEventArgs e)
        {
            if (cmbProducto.SelectedItem is not DataRowView producto)
            {
                MessageBox.Show("Selecciona un producto.", "Compra a proveedor", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!int.TryParse(txtPaquetes.Text, out int paquetes) || paquetes < 0 ||
                !int.TryParse(txtUnidades.Text, out int unidades) || unidades < 0 || (paquetes == 0 && unidades == 0))
            {
                MessageBox.Show("Ingresa al menos un paquete o una unidad, con cantidades no negativas.",
                    "Compra a proveedor", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (AgregarLinea(producto, paquetes, unidades))
            {
                txtPaquetes.Text = "0";
                txtUnidades.Text = "1";
            }
        }

        private bool AgregarLinea(DataRowView producto, int paquetes, int unidades)
        {
            int idProducto = Convert.ToInt32(producto["IdProducto"]);
            int unidadesPorPaquete = Convert.ToInt32(producto["UnidadesPorPaquete"]);
            long sumaSolicitada = (long)paquetes * unidadesPorPaquete + unidades;
            int indice = BuscarLinea(idProducto);
            long total = sumaSolicitada + (indice >= 0 ? Convert.ToInt32(carrito.Rows[indice]["TotalUnidades"]) : 0);
            if (sumaSolicitada <= 0 || total > int.MaxValue)
            {
                MessageBox.Show("La cantidad ingresada es demasiado grande.", "Compra a proveedor", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            if (indice >= 0 && Convert.ToInt32(carrito.Rows[indice]["UnidadesPorPaquete"]) != unidadesPorPaquete)
            {
                MessageBox.Show("La presentación del producto cambió. Quita la línea y vuelve a agregarla.",
                    "Compra a proveedor", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            int cantidadTotal = (int)total;
            decimal costoUnitario = decimal.Round(Convert.ToDecimal(producto["PrecioCompra"]) / unidadesPorPaquete, 2);
            int paquetesFinal = cantidadTotal / unidadesPorPaquete;
            int unidadesFinal = cantidadTotal % unidadesPorPaquete;
            decimal subtotal = decimal.Round(cantidadTotal * costoUnitario, 2);
            if (indice >= 0)
            {
                DataRow fila = carrito.Rows[indice];
                fila["Paquetes"] = paquetesFinal;
                fila["Unidades"] = unidadesFinal;
                fila["TotalUnidades"] = cantidadTotal;
                fila["CostoUnitario"] = costoUnitario;
                fila["Subtotal"] = subtotal;
            }
            else
            {
                carrito.Rows.Add(idProducto, Convert.ToString(producto["Nombre"]), paquetesFinal,
                    unidadesFinal, cantidadTotal, unidadesPorPaquete, costoUnitario, subtotal);
            }
            ActualizarTotal();
            return true;
        }

        private int BuscarLinea(int idProducto)
        {
            for (int i = 0; i < carrito.Rows.Count; i++)
                if (Convert.ToInt32(carrito.Rows[i]["IdProducto"]) == idProducto) return i;
            return -1;
        }

        private void BtnAjustar_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button boton || boton.DataContext is not DataRowView fila ||
                !int.TryParse(Convert.ToString(boton.Tag), out int cambio)) return;
            int cantidad = Convert.ToInt32(fila["TotalUnidades"]) + cambio;
            if (cantidad <= 0)
            {
                carrito.Rows.Remove(fila.Row);
                ActualizarTotal();
                return;
            }
            int upp = Convert.ToInt32(fila["UnidadesPorPaquete"]);
            fila["Paquetes"] = cantidad / upp;
            fila["Unidades"] = cantidad % upp;
            fila["TotalUnidades"] = cantidad;
            fila["Subtotal"] = decimal.Round(cantidad * Convert.ToDecimal(fila["CostoUnitario"]), 2);
            grillaCompra.Items.Refresh();
            ActualizarTotal();
        }

        private void BtnQuitar_Click(object sender, RoutedEventArgs e)
        {
            if (grillaCompra.SelectedItem is not DataRowView fila)
            {
                MessageBox.Show("Selecciona un producto de la lista para quitarlo.", "Compra a proveedor", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            carrito.Rows.Remove(fila.Row);
            ActualizarTotal();
        }

        private void ActualizarTotal()
        {
            decimal total = 0;
            foreach (DataRow fila in carrito.Rows) total += Convert.ToDecimal(fila["Subtotal"]);
            txtTotal.Text = $"Total de compra: {total.ToString("N2", CultureInfo.CurrentCulture)}";
        }

        private void BtnConfirmar_Click(object sender, RoutedEventArgs e)
        {
            if (carrito.Rows.Count == 0)
            {
                MessageBox.Show("Agrega al menos un producto a la lista.", "Compra a proveedor", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (administradorId <= 0)
            {
                MessageBox.Show("No se pudo identificar al empleado de esta sesión.", "Compra a proveedor", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            int idCompra;
            decimal totalCompra;
            List<LineaCompra> lineas = new();
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                conexion.Open();
                using SqlTransaction transaccion = conexion.BeginTransaction();
                try
                {
                    totalCompra = 0;
                    foreach (DataRow fila in carrito.Rows)
                    {
                        int idProducto = Convert.ToInt32(fila["IdProducto"]);
                        using SqlCommand consultar = new(
                            @"SELECT Nombre, PrecioCompra, Stock, UnidadesSueltas, UnidadesPorPaquete
                              FROM Productos WHERE IdProducto=@Id AND Estado=1;", conexion, transaccion);
                        consultar.Parameters.Add("@Id", SqlDbType.Int).Value = idProducto;
                        using SqlDataReader lector = consultar.ExecuteReader();
                        if (!lector.Read()) throw new InvalidOperationException($"El producto {fila["Producto"]} ya no está activo.");
                        string nombre = lector.GetString(0);
                        decimal precioPaquete = lector.GetDecimal(1);
                        int stockActual = lector.GetInt32(2);
                        int sueltasActuales = lector.GetInt32(3);
                        int upp = lector.GetInt32(4);
                        lector.Close();

                        if (upp != Convert.ToInt32(fila["UnidadesPorPaquete"]))
                            throw new InvalidOperationException($"Cambió la cantidad de unidades por paquete de {nombre}. Cierra esta ventana, actualiza e inténtalo nuevamente.");

                        int cantidad = Convert.ToInt32(fila["TotalUnidades"]);
                        int existenciaFinal;
                        try { existenciaFinal = checked(stockActual * upp + sueltasActuales + cantidad); }
                        catch (OverflowException) { throw new InvalidOperationException($"La cantidad total de {nombre} excede el límite permitido."); }

                        decimal costoUnitario = decimal.Round(precioPaquete / upp, 2);
                        decimal subtotal = decimal.Round(cantidad * costoUnitario, 2);
                        fila["Producto"] = nombre;
                        fila["CostoUnitario"] = costoUnitario;
                        fila["Subtotal"] = subtotal;
                        totalCompra += subtotal;
                        lineas.Add(new LineaCompra(idProducto, nombre, cantidad / upp, cantidad % upp,
                            cantidad, upp, stockActual, sueltasActuales, costoUnitario, subtotal));
                    }

                    using (SqlCommand crearCompra = new(
                        @"INSERT INTO ComprasProveedor (IdProveedor, IdAdministrador, FechaCompra, Estado, Total)
                          VALUES (@Proveedor, @Administrador, datetime('now','localtime'), 'Recibida', @Total) RETURNING IdCompraProveedor;", conexion, transaccion))
                    {
                        crearCompra.Parameters.Add("@Proveedor", SqlDbType.Int).Value = idProveedorSeleccionado.HasValue ? idProveedorSeleccionado.Value : DBNull.Value;
                        crearCompra.Parameters.Add("@Administrador", SqlDbType.Int).Value = administradorId;
                        SqlParameter total = crearCompra.Parameters.Add("@Total", SqlDbType.Decimal);
                        total.Precision = 12; total.Scale = 2; total.Value = totalCompra;
                        idCompra = Convert.ToInt32(crearCompra.ExecuteScalar());
                    }

                    foreach (LineaCompra linea in lineas)
                    {
                        int existenciaFinal = checked(linea.StockActual * linea.UnidadesPorPaquete + linea.UnidadesSueltasActuales + linea.TotalUnidades);
                        using SqlCommand actualizarStock = new(
                            @"UPDATE Productos SET Stock=@Paquetes, UnidadesSueltas=@Unidades
                              WHERE IdProducto=@Id AND Estado=1;", conexion, transaccion);
                        actualizarStock.Parameters.Add("@Paquetes", SqlDbType.Int).Value = existenciaFinal / linea.UnidadesPorPaquete;
                        actualizarStock.Parameters.Add("@Unidades", SqlDbType.Int).Value = existenciaFinal % linea.UnidadesPorPaquete;
                        actualizarStock.Parameters.Add("@Id", SqlDbType.Int).Value = linea.IdProducto;
                        if (actualizarStock.ExecuteNonQuery() != 1)
                            throw new InvalidOperationException($"No se pudo actualizar el inventario de {linea.Producto}.");

                        using SqlCommand detalle = new(
                            @"INSERT INTO DetalleCompraProveedor (IdCompraProveedor, IdProducto, Cantidad, CostoUnitario)
                              VALUES (@Compra, @Producto, @Cantidad, @Costo);", conexion, transaccion);
                        detalle.Parameters.Add("@Compra", SqlDbType.Int).Value = idCompra;
                        detalle.Parameters.Add("@Producto", SqlDbType.Int).Value = linea.IdProducto;
                        detalle.Parameters.Add("@Cantidad", SqlDbType.Int).Value = linea.TotalUnidades;
                        SqlParameter costo = detalle.Parameters.Add("@Costo", SqlDbType.Decimal);
                        costo.Precision = 10; costo.Scale = 2; costo.Value = linea.CostoUnitario;
                        detalle.ExecuteNonQuery();

                        using SqlCommand movimiento = new(
                            @"INSERT INTO MovimientosInventario
                                (IdProducto, IdAdministrador, TipoMovimiento, Cantidad, CantidadPaquetes, CantidadUnidades, Observacion)
                              VALUES (@Producto, @Administrador, 'Entrada', @Cantidad, @Paquetes, @Unidades, @Observacion);", conexion, transaccion);
                        movimiento.Parameters.Add("@Producto", SqlDbType.Int).Value = linea.IdProducto;
                        movimiento.Parameters.Add("@Administrador", SqlDbType.Int).Value = administradorId;
                        movimiento.Parameters.Add("@Cantidad", SqlDbType.Int).Value = linea.TotalUnidades;
                        movimiento.Parameters.Add("@Paquetes", SqlDbType.Int).Value = linea.Paquetes;
                        movimiento.Parameters.Add("@Unidades", SqlDbType.Int).Value = linea.Unidades;
                        movimiento.Parameters.Add("@Observacion", SqlDbType.VarChar, 250).Value = $"Compra {idCompra} a {nombreProveedorSeleccionado}";
                        movimiento.ExecuteNonQuery();
                    }

                    RegistroAuditoria.Registrar(conexion, transaccion, administradorId, "Registró compra a proveedor",
                        "ComprasProveedor", $"Compra {idCompra}; proveedor: {nombreProveedorSeleccionado}; {lineas.Count} producto(s); total {totalCompra:N2}.");
                    transaccion.Commit();
                }
                catch
                {
                    transaccion.Rollback();
                    throw;
                }

                MessageBox.Show($"Compra {idCompra} registrada. Se actualizó el stock de {lineas.Count} producto(s).",
                    "Compra registrada", MessageBoxButton.OK, MessageBoxImage.Information);
                Finalizado?.Invoke(true);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo registrar la compra. Si elegiste “Sin proveedor”, ejecuta primero la migración 'compras con proveedor opcional.sql'.\n\n" + ex.Message,
                    "Error al registrar compra", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
