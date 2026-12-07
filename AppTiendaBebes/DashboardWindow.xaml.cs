
using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace AppTiendaBebes
{
    public partial class DashboardWindow : Window
    {
        private readonly string rolUsuario;
        private readonly string usuarioActual;
        private readonly int administradorIdActual;
        private bool menuColapsado;
        private InventarioView? vistaInventario;
        private VentasView? vistaVentas;
        private DataTable datosGraficaResumen = new();
        private static readonly Brush[] ColoresGrafica =
        {
            new SolidColorBrush(Color.FromRgb(38, 123, 170)), new SolidColorBrush(Color.FromRgb(111, 169, 77)),
            new SolidColorBrush(Color.FromRgb(196, 151, 0)), new SolidColorBrush(Color.FromRgb(202, 93, 24)),
            new SolidColorBrush(Color.FromRgb(111, 99, 173)), new SolidColorBrush(Color.FromRgb(49, 143, 126)),
            new SolidColorBrush(Color.FromRgb(191, 91, 125)), new SolidColorBrush(Color.FromRgb(69, 96, 114))
        };

        public DashboardWindow(string nombre, string rol, string usuario = "", int administradorId = 0)
        {
            InitializeComponent();

            rolUsuario = rol;
            usuarioActual = usuario;
            administradorIdActual = administradorId;

            txtUsuarioActivo.Text = nombre + " (" + rol + ")";

            // Solo el jefe puede ver Administración.
            btnAdministracion.Visibility =
                rolUsuario == "Jefe"
                ? Visibility.Visible
                : Visibility.Collapsed;

            SeleccionarBoton(btnInicio);
            dpFechaResumen.SelectedDate = DateTime.Today;
            cmbPeriodoResumen.SelectedIndex = 0;
            cmbMetricaResumen.SelectedIndex = 0;
        }

        private void SeleccionarBoton(Button seleccionado)
        {
            Button[] botones =
            {
                btnInicio, btnProductos, btnInventario, btnVentas,
                btnProveedores, btnReportes, btnAdministracion
            };

            foreach (Button boton in botones)
            {
                boton.Tag = null;
                boton.Background = System.Windows.Media.Brushes.White;
                boton.Foreground = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#354B5A")!;
            }

            seleccionado.Tag = "Selected";
            txtModuloActivoColapsado.Text = Convert.ToString(seleccionado.Content) ?? string.Empty;
            seleccionado.Background = (System.Windows.Media.Brush)new System.Windows.Media.BrushConverter().ConvertFromString("#267BAA")!;
            seleccionado.Foreground = System.Windows.Media.Brushes.White;
        }

        private void BtnAlternarMenu_Click(object sender, RoutedEventArgs e)
        {
            menuColapsado = !menuColapsado;
            panelMenuCompleto.Visibility = menuColapsado ? Visibility.Collapsed : Visibility.Visible;
            panelMenuCompacto.Visibility = menuColapsado ? Visibility.Visible : Visibility.Collapsed;
            columnaMenu.Width = new GridLength(menuColapsado ? 64 : 235);
        }

        private void MostrarModulo(string titulo, string descripcion)
        {
            txtTitulo.Text = titulo;
            txtDescripcion.Text = descripcion;
            contenidoModulo.Content = null;
            contenidoModulo.Visibility = Visibility.Collapsed;
            panelInicio.Visibility = Visibility.Visible;
        }

        private void MostrarVista(string titulo, string descripcion, UserControl vista)
        {
            MostrarModulo(titulo, descripcion);
            contenidoModulo.Content = vista;
            contenidoModulo.Visibility = Visibility.Visible;
            panelInicio.Visibility = Visibility.Collapsed;
        }

        private void BtnInicio_Click(object sender, RoutedEventArgs e)
        {
            SeleccionarBoton(btnInicio);
            MostrarModulo("Inicio", "Resumen general de la tienda");
            if (cmbPeriodoResumen.SelectedItem is ComboBoxItem opcion)
                CargarResumen(opcion.Content?.ToString() ?? "Diario");
        }

        private void BtnProductos_Click(object sender, RoutedEventArgs e)
        {
            SeleccionarBoton(btnProductos);
            MostrarVista("Productos", "Catálogo y gestión de productos", new ProductosView(administradorIdActual));
        }

        private void BtnInventario_Click(object sender, RoutedEventArgs e)
        {
            SeleccionarBoton(btnInventario);
            if (vistaInventario is null)
                vistaInventario = CrearVistaInventario();
            else
                vistaInventario.ActualizarInventario();
            MostrarVista("Inventario", "Existencias actuales de productos", vistaInventario);
        }

        private void BtnVentas_Click(object sender, RoutedEventArgs e)
        {
            SeleccionarBoton(btnVentas);
            vistaVentas ??= new VentasView(administradorIdActual);
            MostrarVista("Ventas", "Registro de ventas y consulta de productos", vistaVentas);
        }

        private InventarioView CrearVistaInventario()
        {
            InventarioView vista = new();
            vista.SolicitarAgregarVenta += AgregarProductoInventarioAVentas;
            return vista;
        }

        private void AgregarProductoInventarioAVentas(int idProducto, int paquetes, int unidades)
        {
            vistaVentas ??= new VentasView(administradorIdActual);
            if (!vistaVentas.AgregarProductoDesdeInventario(idProducto, paquetes, unidades))
                return;

            SeleccionarBoton(btnVentas);
            MostrarVista("Ventas", "Registro de ventas y consulta de productos", vistaVentas);
        }

        private void BtnProveedores_Click(object sender, RoutedEventArgs e)
        {
            SeleccionarBoton(btnProveedores);
            MostrarVista("Proveedores", "Tabla maestra de proveedores", new ProveedoresView());
        }

        private void BtnReportes_Click(object sender, RoutedEventArgs e)
        {
            SeleccionarBoton(btnReportes);
            MostrarVista("Reportes", "Productos, inventario, ventas y proveedores por período", new ReportesView());
        }

        private void BtnAdministracion_Click(object sender, RoutedEventArgs e)
        {
            if (rolUsuario == "Jefe")
            {
                SeleccionarBoton(btnAdministracion);
                MostrarVista("Administración", "Gestión de empleados y permisos", new AdministracionView(usuarioActual, administradorIdActual));
            }
        }

        private void CmbPeriodoResumen_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbPeriodoResumen.SelectedItem is not ComboBoxItem opcion)
                return;

            CargarResumen(opcion.Content?.ToString() ?? "Diario");
        }

        private void DpFechaResumen_SelectedDateChanged(object? sender, SelectionChangedEventArgs e)
        {
            if (cmbPeriodoResumen.SelectedItem is ComboBoxItem opcion)
                CargarResumen(opcion.Content?.ToString() ?? "Diario");
        }

        private void CmbMetricaResumen_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbPeriodoResumen.SelectedItem is ComboBoxItem opcion)
                CargarResumen(opcion.Content?.ToString() ?? "Diario");
        }

        private void CanvasGraficaResumen_SizeChanged(object sender, SizeChangedEventArgs e) => DibujarGraficaResumen();

        private void CargarResumen(string periodo)
        {
            DateTime referencia = dpFechaResumen.SelectedDate?.Date ?? DateTime.Today;
            DateTime desde = referencia;
            DateTime hasta = desde.AddDays(1);

            switch (periodo)
            {
                case "Semanal":
                    int diasDesdeLunes = ((int)referencia.DayOfWeek + 6) % 7;
                    desde = referencia.AddDays(-diasDesdeLunes);
                    hasta = desde.AddDays(7);
                    break;
                case "Mensual":
                    desde = new DateTime(referencia.Year, referencia.Month, 1);
                    hasta = desde.AddMonths(1);
                    break;
                case "Anual":
                    desde = new DateTime(referencia.Year, 1, 1);
                    hasta = desde.AddYears(1);
                    break;
            }

            txtRangoResumen.Text = $"Del {desde:dd/MM/yyyy} al {hasta.AddDays(-1):dd/MM/yyyy}";
            if (txtTituloGraficaResumen is not null)
                txtTituloGraficaResumen.Text = (cmbMetricaResumen.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Unidades vendidas por producto";

            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                conexion.Open();
                using SqlCommand comando = new SqlCommand(
                    @"SELECT COUNT(*) AS Cantidad, COALESCE(SUM(Total), 0) AS Ventas
                      FROM Pedidos
                      WHERE FechaPedido >= @Desde AND FechaPedido < @Hasta
                        AND Estado IN ('Pagado', 'Enviado', 'Entregado');",
                    conexion
                );
                comando.Parameters.Add("@Desde", SqlDbType.DateTime2).Value = desde;
                comando.Parameters.Add("@Hasta", SqlDbType.DateTime2).Value = hasta;

                using SqlDataReader lector = comando.ExecuteReader();
                if (lector.Read())
                {
                    txtPedidosPeriodo.Text = Convert.ToInt32(lector["Cantidad"]).ToString("N0", CultureInfo.CurrentCulture);
                    txtVentasPeriodo.Text = Convert.ToDecimal(lector["Ventas"]).ToString("C2", CultureInfo.CurrentCulture);
                }

                lector.Close();
                using (SqlCommand bajoStock = new("SELECT COUNT(*) FROM Productos WHERE Estado=1 AND Stock<=5;", conexion))
                    txtProductosStockBajo.Text = Convert.ToInt32(bajoStock.ExecuteScalar()).ToString("N0", CultureInfo.CurrentCulture);
                CargarGraficaResumen(conexion, desde, hasta);

            }
            catch (Exception ex)
            {
                txtVentasPeriodo.Text = "—";
                txtPedidosPeriodo.Text = "—";
                txtProductosStockBajo.Text = "—";
                datosGraficaResumen = new DataTable();
                grillaResumenProductos.ItemsSource = null;
                txtTotalGraficaResumen.Text = "No se pudo consultar el gráfico.";
                DibujarGraficaResumen();
                MessageBox.Show("No se pudo cargar el resumen.\n\n" + ex.Message, "Error del resumen", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void CargarGraficaResumen(SqlConnection conexion, DateTime desde, DateTime hasta)
        {
            string metrica = (cmbMetricaResumen.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Producto más vendido Unitario";
            bool paquetes = metrica.EndsWith("Paquete", StringComparison.Ordinal);
            bool ingresos = metrica.StartsWith("Ingresos", StringComparison.Ordinal);
            bool participacion = metrica.StartsWith("Participación", StringComparison.Ordinal);
            bool porTiempo = ingresos;
            string grupo, nombre, valor, precio, orden, limite;
            if (porTiempo)
            {
                bool anual = (cmbPeriodoResumen.SelectedItem as ComboBoxItem)?.Content?.ToString() == "Anual";
                grupo = anual
                    ? "CONVERT(char(7), PE.FechaPedido, 120)"
                    : "CONVERT(char(10), PE.FechaPedido, 23)";
                nombre = grupo;
                string cantidad = paquetes
                    ? "CASE WHEN D.CantidadPaquetes IS NULL THEN D.Cantidad ELSE D.CantidadPaquetes END"
                    : "CASE WHEN D.CantidadPaquetes IS NULL THEN 0 ELSE COALESCE(D.CantidadUnidades,0) END";
                valor = $"SUM(({cantidad}) * P.UnidadesPorPaquete * D.PrecioUnitario)";
                if (!paquetes) valor = $"SUM(({cantidad}) * D.PrecioUnitario)";
                precio = "NULL"; orden = "Producto"; limite = "";
            }
            else
            {
                nombre = "P.Nombre"; grupo = "P.IdProducto, P.Nombre";
                valor = paquetes
                    ? "SUM(CASE WHEN D.CantidadPaquetes IS NULL THEN D.Cantidad ELSE D.CantidadPaquetes END)"
                    : "SUM(CASE WHEN D.CantidadPaquetes IS NULL THEN D.Cantidad * P.UnidadesPorPaquete ELSE COALESCE(D.CantidadUnidades,0) END)";
                precio = paquetes ? "MAX(P.Precio)" : "MAX(P.Precio / NULLIF(P.UnidadesPorPaquete,0))";
                if (participacion)
                    valor = paquetes
                        ? "SUM((CASE WHEN D.CantidadPaquetes IS NULL THEN D.Cantidad ELSE D.CantidadPaquetes END) * P.UnidadesPorPaquete * D.PrecioUnitario)"
                        : "SUM((CASE WHEN D.CantidadPaquetes IS NULL THEN 0 ELSE COALESCE(D.CantidadUnidades,0) END) * D.PrecioUnitario)";
                orden = "Valor DESC, Producto"; limite = participacion ? "" : "TOP (8)";
            }
            using SqlCommand comando = new($@"
                SELECT {limite} {nombre} AS Producto, {valor} AS Valor, {precio} AS Precio
                FROM Pedidos PE
                INNER JOIN DetallePedido D ON D.IdPedido = PE.IdPedido
                INNER JOIN Productos P ON P.IdProducto = D.IdProducto
                WHERE PE.FechaPedido >= @Desde AND PE.FechaPedido < @Hasta
                  AND PE.Estado IN ('Pagado','Enviado','Entregado')
                GROUP BY {grupo}
                ORDER BY {orden};", conexion);
            comando.Parameters.Add("@Desde", SqlDbType.DateTime2).Value = desde;
            comando.Parameters.Add("@Hasta", SqlDbType.DateTime2).Value = hasta;
            using SqlDataAdapter adaptador = new(comando);
            datosGraficaResumen = new DataTable();
            adaptador.Fill(datosGraficaResumen);
            datosGraficaResumen.Columns.Add("ValorTexto", typeof(string));
            datosGraficaResumen.Columns.Add("PrecioTexto", typeof(string));
            datosGraficaResumen.Columns.Add("Porcentaje", typeof(decimal));

            decimal suma = 0;
            foreach (DataRow fila in datosGraficaResumen.Rows)
                suma += fila["Valor"] == DBNull.Value ? 0 : Convert.ToDecimal(fila["Valor"]);
            foreach (DataRow fila in datosGraficaResumen.Rows)
            {
                decimal v = fila["Valor"] == DBNull.Value ? 0 : Convert.ToDecimal(fila["Valor"]);
                decimal participacionFila = suma == 0 ? 0 : v * 100m / suma;
                fila["ValorTexto"] = (ingresos || participacion) ? v.ToString("C2", CultureInfo.CurrentCulture)
                    : v.ToString("N0", CultureInfo.CurrentCulture) + (paquetes ? " paq." : " u.");
                fila["PrecioTexto"] = fila["Precio"] == DBNull.Value ? "—" : Convert.ToDecimal(fila["Precio"]).ToString("C2", CultureInfo.CurrentCulture);
                fila["Porcentaje"] = participacionFila;
            }
            grillaResumenProductos.ItemsSource = datosGraficaResumen.DefaultView;
            txtTotalGraficaResumen.Text = datosGraficaResumen.Rows.Count == 0 ? "No hay ventas en el período seleccionado."
                : participacion ? $"Ingresos de esta modalidad: {suma.ToString("C2", CultureInfo.CurrentCulture)}"
                : ingresos ? $"Ingresos de esta modalidad: {suma.ToString("C2", CultureInfo.CurrentCulture)}"
                : $"Cantidad vendida en esta modalidad: {suma.ToString("N0", CultureInfo.CurrentCulture)} {(paquetes ? "paquetes" : "unidades")}";
            DibujarGraficaResumen();
        }

        private void DibujarGraficaResumen()
        {
            if (canvasGraficaResumen is null) return;
            canvasGraficaResumen.Children.Clear();
            double ancho = canvasGraficaResumen.ActualWidth, alto = canvasGraficaResumen.ActualHeight;
            if (ancho < 120 || alto < 100) return;
            if (datosGraficaResumen.Rows.Count == 0)
            {
                AgregarTextoGrafica("No hay datos para graficar", 20, alto / 2 - 10, ancho - 40, 13, "#81909B", TextAlignment.Center);
                return;
            }
            string metrica = (cmbMetricaResumen.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "";
            bool pie = metrica.StartsWith("Participación", StringComparison.Ordinal);
            if (pie)
            {
                double total = 0;
                foreach (DataRow f in datosGraficaResumen.Rows) total += Convert.ToDouble(f["Valor"]);
                if (total <= 0) return;
                double radius = Math.Min(ancho * 0.34, alto * 0.42), cx = ancho * 0.46, cy = alto * 0.50;
                double angle = -Math.PI / 2;
                for (int i = 0; i < datosGraficaResumen.Rows.Count; i++)
                {
                    double portion = Convert.ToDouble(datosGraficaResumen.Rows[i]["Valor"]) / total;
                    double next = angle + portion * Math.PI * 2;
                    if (portion >= 0.999999)
                    {
                        Ellipse full = new() { Width = 2 * radius, Height = 2 * radius, Fill = ColoresGrafica[i % ColoresGrafica.Length], ToolTip = $"{datosGraficaResumen.Rows[i]["Producto"]}: {Convert.ToDecimal(datosGraficaResumen.Rows[i]["Porcentaje"]):N1}%" };
                        Canvas.SetLeft(full, cx - radius); Canvas.SetTop(full, cy - radius); canvasGraficaResumen.Children.Add(full);
                    }
                    else
                    {
                        PointCollection puntos = new() { new Point(cx, cy), new Point(cx + radius * Math.Cos(angle), cy + radius * Math.Sin(angle)) };
                        int pasos = Math.Max(3, (int)Math.Ceiling((next - angle) * 32));
                        for (int j = 1; j <= pasos; j++)
                        {
                            double a = angle + (next - angle) * j / pasos;
                            puntos.Add(new Point(cx + radius * Math.Cos(a), cy + radius * Math.Sin(a)));
                        }
                        Polygon trozo = new() { Points = puntos, Fill = ColoresGrafica[i % ColoresGrafica.Length], Stroke = Brushes.White, StrokeThickness = 1.5,
                            ToolTip = $"{datosGraficaResumen.Rows[i]["Producto"]}: {Convert.ToDecimal(datosGraficaResumen.Rows[i]["Porcentaje"]):N1}% ({Convert.ToDecimal(datosGraficaResumen.Rows[i]["Valor"]):C2})" };
                        canvasGraficaResumen.Children.Add(trozo);
                    }
                    string etiqueta = Convert.ToString(datosGraficaResumen.Rows[i]["Producto"]) ?? "";
                    string porcentaje = Convert.ToDecimal(datosGraficaResumen.Rows[i]["Porcentaje"]).ToString("N1") + "%";
                    AgregarTextoGrafica($"{etiqueta}  {porcentaje}", ancho * 0.70, 18 + i * Math.Min(27, (alto - 36) / datosGraficaResumen.Rows.Count), ancho * 0.28, 11, "#354B5A", TextAlignment.Left);
                    angle = next;
                }
                return;
            }
            bool esIngreso = metrica.StartsWith("Ingresos", StringComparison.Ordinal);
            double margenIzq = 58, margenDer = 12, margenArriba = 18, margenAbajo = 55;
            double trazoAncho = ancho - margenIzq - margenDer, trazoAlto = alto - margenArriba - margenAbajo;
            double max = 0;
            foreach (DataRow f in datosGraficaResumen.Rows) max = Math.Max(max, Convert.ToDouble(f["Valor"]));
            if (max <= 0) max = 1;
            double escala = max * 1.15;
            for (int i = 0; i <= 4; i++)
            {
                double y = margenArriba + trazoAlto * i / 4;
                canvasGraficaResumen.Children.Add(new Line { X1 = margenIzq, X2 = ancho - margenDer, Y1 = y, Y2 = y, Stroke = new SolidColorBrush(Color.FromRgb(222,231,236)), StrokeThickness = 1 });
                double eje = escala * (4 - i) / 4;
                AgregarTextoGrafica(esIngreso ? eje.ToString("C0", CultureInfo.CurrentCulture) : eje.ToString("N0"), 0, y - 9, margenIzq - 7, 10, "#81909B", TextAlignment.Right);
            }
            double paso = trazoAncho / datosGraficaResumen.Rows.Count, barWidth = Math.Min(58, paso * .60);
            for (int i = 0; i < datosGraficaResumen.Rows.Count; i++)
            {
                DataRow fila = datosGraficaResumen.Rows[i]; double valor = Convert.ToDouble(fila["Valor"]);
                double barH = Math.Max(2, trazoAlto * valor / escala), x = margenIzq + paso * i + (paso - barWidth) / 2, y = margenArriba + trazoAlto - barH;
                Border bar = new() { Width = barWidth, Height = barH, CornerRadius = new CornerRadius(5,5,0,0), Background = ColoresGrafica[i % ColoresGrafica.Length], ToolTip = $"{fila["Producto"]}: {Convert.ToDecimal(fila["Valor"]):C2}" };
                Canvas.SetLeft(bar,x); Canvas.SetTop(bar,y); canvasGraficaResumen.Children.Add(bar);
                string label = Convert.ToString(fila["Producto"]) ?? "";
                AgregarTextoGrafica(label.Length > 13 ? label[..12] + "…" : label, margenIzq + paso * i, margenArriba + trazoAlto + 7, paso, 10, "#52758A", TextAlignment.Center, label);
                if (esIngreso) AgregarTextoGrafica(Convert.ToDecimal(valor).ToString("C0", CultureInfo.CurrentCulture), x - 16, Math.Max(0,y-18),barWidth+32,9,"#354B5A",TextAlignment.Center);
            }
        }

        private void AgregarTextoGrafica(string texto, double left, double top, double width, double fontSize, string color, TextAlignment alineacion, string? textoCompleto = null)
        {
            TextBlock bloque = new() { Text = texto, Width = Math.Max(1, width), FontSize = fontSize, Foreground = (Brush)new BrushConverter().ConvertFromString(color)!, TextAlignment = alineacion, TextTrimming = TextTrimming.CharacterEllipsis, ToolTip = textoCompleto ?? texto };
            Canvas.SetLeft(bloque, left); Canvas.SetTop(bloque, top); canvasGraficaResumen.Children.Add(bloque);
        }

        private void BtnCerrarSesion_Click(object sender, RoutedEventArgs e)
        {
            MainWindow ventanaLogin = new MainWindow();
            ventanaLogin.Show();
            Close();
        }
    }
}
