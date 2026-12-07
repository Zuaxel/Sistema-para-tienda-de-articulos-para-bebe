
using Microsoft.Data.SqlClient;
using System;
using System.Windows;

namespace AppTiendaBebes
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void BtnIniciarSesion_Click(object sender, RoutedEventArgs e)
        {
            string usuario = txtUsuario.Text.Trim();
            string contrasena = txtContrasena.Password;

            if (usuario == "" || contrasena == "")
            {
                txtMensajeLogin.Text = "Ingresa tu usuario y contraseña.";
                return;
            }

            try
            {
                bool credencialesValidas = false;
                int administradorId = 0;
                string nombreUsuario = "";
                string rolUsuario = "";

                using (SqlConnection conexion = Conexion.ObtenerConexion())
                {
                    conexion.Open();

                    string consulta = @"
                        SELECT IdAdministrador, Nombre, Contrasena, Rol
                        FROM Administradores
                        WHERE Usuario = @Usuario AND Estado = 1";

                    using (SqlCommand comando = new SqlCommand(consulta, conexion))
                    {
                        comando.Parameters.AddWithValue("@Usuario", usuario);

                        using (SqlDataReader lector = comando.ExecuteReader())
                        {
                            if (lector.Read())
                            {
                                nombreUsuario = lector["Nombre"].ToString()!;
                                administradorId = Convert.ToInt32(lector["IdAdministrador"]);
                                string contrasenaGuardada = lector["Contrasena"].ToString()!;
                                rolUsuario = lector["Rol"].ToString()!;
                                credencialesValidas = contrasena == contrasenaGuardada;
                            }
                        }
                    }
                }

                if (!credencialesValidas)
                {
                    txtMensajeLogin.Text = "Usuario o contraseña incorrectos.";
                    return;
                }

                txtMensajeLogin.Text = "";
                MessageBox.Show(
                    this,
                    $"¡Bienvenido, {nombreUsuario}!",
                    "Inicio de sesión",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );

                DashboardWindow ventanaPrincipal =
                    new DashboardWindow(nombreUsuario, rolUsuario, usuario, administradorId);
                ventanaPrincipal.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Ocurrió un error al iniciar sesión:\n" + ex.Message,
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
            }
        }
    }
}
