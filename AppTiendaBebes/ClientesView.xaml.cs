using Microsoft.Data.SqlClient;
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace AppTiendaBebes
{
    public partial class ClientesView : UserControl
    {
        private int? clienteId;

        public ClientesView()
        {
            InitializeComponent();
            CargarClientes();
        }

        private void CargarClientes()
        {
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                using SqlDataAdapter adaptador = new SqlDataAdapter(
                    @"SELECT IdCliente, Nombre, Apellido, Telefono, Direccion
                      FROM Clientes WHERE Estado = 1 ORDER BY Nombre, Apellido;", conexion);
                DataTable datos = new DataTable();
                adaptador.Fill(datos);
                grillaClientes.ItemsSource = datos.DefaultView;
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudieron cargar los clientes. Ejecuta la actualización de la base de datos.\n\n" + ex.Message, "Error de clientes", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void GrillaClientes_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (grillaClientes.SelectedItem is not DataRowView fila) return;
            clienteId = Convert.ToInt32(fila["IdCliente"]);
            txtNombre.Text = fila["Nombre"].ToString();
            txtApellido.Text = fila["Apellido"].ToString();
            txtTelefono.Text = fila["Telefono"] == DBNull.Value ? "" : fila["Telefono"].ToString();
            txtDireccion.Text = fila["Direccion"] == DBNull.Value ? "" : fila["Direccion"].ToString();
        }

        private bool Validar()
        {
            if (string.IsNullOrWhiteSpace(txtNombre.Text) || string.IsNullOrWhiteSpace(txtApellido.Text))
            {
                MessageBox.Show("Ingresa el nombre y el apellido del cliente.", "Datos incompletos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            return true;
        }

        private void Ejecutar(string sql, bool requiereSeleccion)
        {
            if (requiereSeleccion && clienteId is null)
            {
                MessageBox.Show("Selecciona un cliente de la grilla.", "Selecciona un cliente", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (!Validar()) return;
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                conexion.Open();
                using SqlCommand comando = new SqlCommand(sql, conexion);
                comando.Parameters.Add("@Nombre", SqlDbType.VarChar, 100).Value = txtNombre.Text.Trim();
                comando.Parameters.Add("@Apellido", SqlDbType.VarChar, 100).Value = txtApellido.Text.Trim();
                comando.Parameters.Add("@Telefono", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(txtTelefono.Text) ? DBNull.Value : txtTelefono.Text.Trim();
                comando.Parameters.Add("@Direccion", SqlDbType.VarChar, 200).Value = string.IsNullOrWhiteSpace(txtDireccion.Text) ? DBNull.Value : txtDireccion.Text.Trim();
                if (clienteId.HasValue) comando.Parameters.Add("@Id", SqlDbType.Int).Value = clienteId.Value;
                comando.ExecuteNonQuery();
                CargarClientes();
                Limpiar();
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo guardar el cliente.\n\n" + ex.Message, "Error de clientes", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnMeter_Click(object sender, RoutedEventArgs e) => Ejecutar(
            "INSERT INTO Clientes (Nombre, Apellido, Telefono, Direccion, Estado) VALUES (@Nombre, @Apellido, @Telefono, @Direccion, 1);", false);

        private void BtnGuardar_Click(object sender, RoutedEventArgs e) => Ejecutar(
            "UPDATE Clientes SET Nombre=@Nombre, Apellido=@Apellido, Telefono=@Telefono, Direccion=@Direccion WHERE IdCliente=@Id;", true);

        private void BtnLimpiar_Click(object sender, RoutedEventArgs e) => Limpiar();
        private void Limpiar()
        {
            clienteId = null; grillaClientes.SelectedItem = null;
            txtNombre.Clear(); txtApellido.Clear(); txtTelefono.Clear(); txtDireccion.Clear();
        }
    }
}
