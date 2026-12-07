using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AppTiendaBebes
{
    public partial class InventarioView : UserControl
    {
        public event Action<int, int, int>? SolicitarAgregarVenta;
        private DataRowView? filaConImagenesCargadas;

        public InventarioView()
        {
            InitializeComponent();
            CargarInventario();
        }

        public void ActualizarInventario() => CargarInventario();

        private void CargarInventario()
        {
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                using SqlDataAdapter adaptador = new(
                    @"SELECT P.IdProducto, P.Nombre AS Producto, C.Nombre AS Categoria,
                             P.Descripcion, P.Industria, P.PrecioCompra,
                             P.Stock, P.UnidadesSueltas, P.UnidadesPorPaquete,
                             P.Stock * P.UnidadesPorPaquete + P.UnidadesSueltas AS UnidadesTotales, P.Precio AS PrecioVenta,
                             COALESCE(I.CantidadImagenes, 0) AS CantidadImagenes,
                             CASE WHEN P.Stock = 0 THEN 'Sin existencias'
                                  WHEN P.Stock <= 5 THEN 'Poco stock'
                                  ELSE 'Disponible' END AS Estado
                      FROM Productos P
                      INNER JOIN Categorias C ON C.IdCategoria = P.IdCategoria
                      LEFT JOIN (SELECT IdProducto, COUNT(*) AS CantidadImagenes
                                 FROM ImagenesProducto GROUP BY IdProducto) I ON I.IdProducto = P.IdProducto
                      WHERE P.Estado = 1
                      ORDER BY P.Stock ASC, P.Nombre;", conexion);
                DataTable inventario = new();
                adaptador.Fill(inventario);
                inventario.Columns.Add("Imagenes", typeof(List<BitmapImage>));
                inventario.Columns.Add("ResumenImagenes", typeof(string));
                foreach (DataRow fila in inventario.Rows)
                {
                    fila["Imagenes"] = new List<BitmapImage>();
                    int cantidad = Convert.ToInt32(fila["CantidadImagenes"]);
                    fila["ResumenImagenes"] = cantidad == 0 ? "Sin imágenes" : $"{cantidad} foto(s)";
                }
                grillaInventario.ItemsSource = inventario.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo cargar el inventario.\n\n" + ex.Message,
                    "Error de inventario", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GrillaInventario_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (grillaInventario.SelectedItem is not DataRowView fila)
            {
                panelDetalle.Visibility = Visibility.Collapsed;
                return;
            }

            CargarImagenesSeleccionadas(fila);

            txtDetalleNombre.Text = $"{fila["Producto"]}  (ID {fila["IdProducto"]})";
            txtDetalleCategoria.Text = $"Categoría: {fila["Categoria"]}   |   Estado: {fila["Estado"]}";
            txtDetalleDescripcion.Text = $"Descripción: {fila["Descripcion"]}";
            txtDetalleIndustria.Text = $"Industria: {fila["Industria"]}";
            txtDetallePrecios.Text = $"Compra: {Convert.ToDecimal(fila["PrecioCompra"]):N2}   |   Venta: {Convert.ToDecimal(fila["PrecioVenta"]):N2}";
            txtDetalleStock.Text = $"Paquetes: {fila["Stock"]}   |   Unidades sueltas: {fila["UnidadesSueltas"]}   |   Por paquete: {fila["UnidadesPorPaquete"]}   |   Total: {fila["UnidadesTotales"]}";
            var imagenes = (List<BitmapImage>)fila["Imagenes"];
            listaImagenesDetalle.ItemsSource = imagenes;
            txtPaquetesInventario.Text = "0";
            txtUnidadesInventario.Text = "1";
            txtSinImagenes.Visibility = imagenes.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            panelDetalle.Visibility = Visibility.Visible;
        }

        private void CargarImagenesSeleccionadas(DataRowView fila)
        {
            int idProducto = Convert.ToInt32(fila["IdProducto"]);
            if (filaConImagenesCargadas is not null &&
                Convert.ToInt32(filaConImagenesCargadas["IdProducto"]) == idProducto)
                return;

            if (filaConImagenesCargadas is not null)
                filaConImagenesCargadas["Imagenes"] = new List<BitmapImage>();
            filaConImagenesCargadas = null;

            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                using SqlCommand comando = new(
                    "SELECT DatosImagen FROM ImagenesProducto WHERE IdProducto=@IdProducto ORDER BY IdImagen;", conexion);
                comando.Parameters.Add("@IdProducto", SqlDbType.Int).Value = idProducto;
                conexion.Open();

                List<BitmapImage> imagenes = new();
                using SqlDataReader lector = comando.ExecuteReader();
                while (lector.Read())
                {
                    if (lector.IsDBNull(0)) continue;
                    byte[] datos = (byte[])lector[0];
                    BitmapImage bitmap = new();
                    using MemoryStream flujo = new(datos);
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.StreamSource = flujo;
                    bitmap.EndInit();
                    bitmap.Freeze();
                    imagenes.Add(bitmap);
                }

                fila["Imagenes"] = imagenes;
                filaConImagenesCargadas = fila;
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudieron cargar las imágenes de este producto.\n\n" + ex.Message,
                    "Inventario", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnPrevisualizarImagen_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button boton || boton.DataContext is not BitmapImage imagen)
                return;

            DependencyObject? elemento = boton;
            DataGridRow? filaVisual = null;
            while (elemento is not null && filaVisual is null)
            {
                if (elemento is DataGridRow filaEncontrada) filaVisual = filaEncontrada;
                else elemento = VisualTreeHelper.GetParent(elemento);
            }
            DataRowView? fila = filaVisual?.Item as DataRowView ?? grillaInventario.SelectedItem as DataRowView;
            if (fila is null) return;

            grillaInventario.SelectedItem = fila;

            var imagenes = (List<BitmapImage>)fila["Imagenes"];
            int indice = imagenes.IndexOf(imagen);
            if (indice < 0 || imagenes.Count == 0) return;
            ImagePreviewWindow ventana = new(Convert.ToString(fila["Producto"]) ?? "Producto", imagenes, indice)
            {
                Owner = Window.GetWindow(this)
            };
            ventana.ShowDialog();
        }

        private void BtnAgregarAVentas_Click(object sender, RoutedEventArgs e)
        {
            if (grillaInventario.SelectedItem is not DataRowView fila)
            {
                MessageBox.Show("Selecciona un producto del inventario.", "Agregar a ventas", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtPaquetesInventario.Text, out int paquetes) || paquetes < 0 ||
                !int.TryParse(txtUnidadesInventario.Text, out int unidades) || unidades < 0 ||
                (paquetes == 0 && unidades == 0))
            {
                MessageBox.Show("Ingresa una cantidad válida de paquetes o unidades.", "Agregar a ventas", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SolicitarAgregarVenta?.Invoke(Convert.ToInt32(fila["IdProducto"]), paquetes, unidades);
        }
    }
}
