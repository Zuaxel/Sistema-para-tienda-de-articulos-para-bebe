using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace AppTiendaBebes
{
    public partial class ProveedoresView : UserControl
    {
        private int? proveedorId;

        public ProveedoresView()
        {
            InitializeComponent();
            CargarProveedores();
        }

        private void CargarProveedores()
        {
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                using SqlDataAdapter adaptador = new SqlDataAdapter(
                    @"SELECT IdProveedor, Nombre, Telefono, Direccion,
                             CASE WHEN Estado=1 THEN 'Activo' ELSE 'Inactivo' END AS Estado
                      FROM Proveedores ORDER BY Nombre;", conexion);
                DataTable datos = new DataTable(); adaptador.Fill(datos);
                grillaProveedores.ItemsSource = datos.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudieron cargar los proveedores.\n\n" + ex.Message, "Error de proveedores", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GrillaProveedores_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (grillaProveedores.SelectedItem is not DataRowView fila) return;
            proveedorId = Convert.ToInt32(fila["IdProveedor"]);
            txtNombre.Text = fila["Nombre"].ToString();
            txtTelefono.Text = fila["Telefono"] == DBNull.Value ? "" : fila["Telefono"].ToString();
            txtDireccion.Text = fila["Direccion"] == DBNull.Value ? "" : fila["Direccion"].ToString();
        }

        private bool Validar()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text))
            {
                MessageBox.Show("Ingresa el nombre del proveedor.", "Dato incompleto", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private void Ejecutar(string sql, bool requiereSeleccion)
        {
            if (requiereSeleccion && proveedorId is null)
            {
                MessageBox.Show("Selecciona un proveedor de la grilla.", "Selecciona un proveedor", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!Validar()) return;
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion(); conexion.Open();
                using SqlCommand comando = new SqlCommand(sql, conexion);
                comando.Parameters.Add("@Nombre", SqlDbType.VarChar, 150).Value = txtNombre.Text.Trim();
                comando.Parameters.Add("@Telefono", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(txtTelefono.Text) ? DBNull.Value : txtTelefono.Text.Trim();
                comando.Parameters.Add("@Direccion", SqlDbType.VarChar, 200).Value = string.IsNullOrWhiteSpace(txtDireccion.Text) ? DBNull.Value : txtDireccion.Text.Trim();
                if (proveedorId.HasValue) comando.Parameters.Add("@Id", SqlDbType.Int).Value = proveedorId.Value;
                comando.ExecuteNonQuery(); CargarProveedores(); Limpiar();
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo guardar el proveedor.\n\n" + ex.Message, "Error de proveedores", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnMeter_Click(object sender, RoutedEventArgs e) => Ejecutar(
            "INSERT INTO Proveedores (Nombre, Telefono, Direccion, Estado) VALUES (@Nombre, @Telefono, @Direccion, 1);", false);

        private void BtnGuardar_Click(object sender, RoutedEventArgs e) => Ejecutar(
            "UPDATE Proveedores SET Nombre=@Nombre, Telefono=@Telefono, Direccion=@Direccion WHERE IdProveedor=@Id;", true);

        private void BtnSacar_Click(object sender, RoutedEventArgs e) => Ejecutar(
            "UPDATE Proveedores SET Estado=0 WHERE IdProveedor=@Id;", true);

        private void BtnActivar_Click(object sender, RoutedEventArgs e)
        {
            if (proveedorId is null) { MessageBox.Show("Selecciona un proveedor.", "Proveedores", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion(); conexion.Open();
                using SqlCommand comando = new SqlCommand("UPDATE Proveedores SET Estado=1 WHERE IdProveedor=@Id;", conexion);
                comando.Parameters.Add("@Id", SqlDbType.Int).Value = proveedorId.Value;
                comando.ExecuteNonQuery(); CargarProveedores(); Limpiar();
            }
            catch (Exception ex) { MessageBox.Show("No se pudo activar el proveedor.\n\n" + ex.Message, "Proveedores", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void BtnLimpiar_Click(object sender, RoutedEventArgs e) => Limpiar();
        private void Limpiar()
        {
            proveedorId = null; grillaProveedores.SelectedItem = null;
            txtNombre.Clear(); txtTelefono.Clear(); txtDireccion.Clear();
        }
    }
}
