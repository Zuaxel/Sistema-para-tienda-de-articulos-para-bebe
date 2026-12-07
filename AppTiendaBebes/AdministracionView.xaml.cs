using Microsoft.Data.SqlClient;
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
    public partial class AdministracionView : UserControl
    {
        private readonly string usuarioActual;
        private readonly int actorId;
        private int? administradorId;

        public AdministracionView(string usuarioActual, int administradorIdActual)
        {
            InitializeComponent();
            this.usuarioActual = usuarioActual;
            actorId = administradorIdActual;
            cmbRol.SelectedIndex = 0;
            dpFechaIngreso.SelectedDate = DateTime.Today;
            CargarEmpleados();
        }

        private void CargarEmpleados()
        {
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                string filtro = chkMostrarInactivos?.IsChecked == true ? "WHERE Rol <> 'Sistema'" : "WHERE Estado=1 AND Rol <> 'Sistema'";
                using SqlDataAdapter adaptador = new($@"SELECT IdAdministrador, Nombre, Usuario, Contrasena, Rol, Estado,
                    NumeroCelular, FechaNacimiento, CarnetIdentidad, Ubicacion, FechaIngreso,
                    CASE WHEN Estado=1 THEN 'Activo' ELSE 'Inactivo' END AS EstadoTexto
                    FROM Administradores {filtro} ORDER BY Estado DESC, Nombre;", conexion);
                DataTable datos = new(); adaptador.Fill(datos); grillaEmpleados.ItemsSource = datos.DefaultView;
            }
            catch (Exception ex) { MessageBox.Show("No se pudieron cargar los empleados. Ejecuta la actualización de datos personales.\n\n" + ex.Message, "Administración", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void ChkMostrarInactivos_Changed(object sender, RoutedEventArgs e) => CargarEmpleados();

        private void GrillaEmpleados_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (grillaEmpleados.SelectedItem is not DataRowView fila) return;
            administradorId = Convert.ToInt32(fila["IdAdministrador"]);
            txtNombre.Text = fila["Nombre"].ToString(); txtUsuario.Text = fila["Usuario"].ToString();
            txtContrasena.Text = fila["Contrasena"].ToString(); cmbRol.SelectedIndex = fila["Rol"].ToString() == "Jefe" ? 1 : 0;
            txtCelular.Text = Texto(fila["NumeroCelular"]);
            dpFechaNacimiento.SelectedDate = fila["FechaNacimiento"] == DBNull.Value ? null : Convert.ToDateTime(fila["FechaNacimiento"]);
            txtCarnet.Text = Texto(fila["CarnetIdentidad"]); txtUbicacion.Text = Texto(fila["Ubicacion"]);
            dpFechaIngreso.SelectedDate = fila["FechaIngreso"] == DBNull.Value ? null : Convert.ToDateTime(fila["FechaIngreso"]);
        }

        private static string Texto(object value) => value == DBNull.Value ? "" : Convert.ToString(value) ?? "";
        private string RolElegido() => (cmbRol.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Empleado";

        private bool Validar(out DateTime fechaNacimiento)
        {
            fechaNacimiento = DateTime.MinValue;
            if (string.IsNullOrWhiteSpace(txtNombre.Text) || string.IsNullOrWhiteSpace(txtUsuario.Text) || string.IsNullOrWhiteSpace(txtContrasena.Text) ||
                string.IsNullOrWhiteSpace(txtCelular.Text) || string.IsNullOrWhiteSpace(txtCarnet.Text) || string.IsNullOrWhiteSpace(txtUbicacion.Text) ||
                dpFechaNacimiento.SelectedDate is null || dpFechaNacimiento.SelectedDate.Value.Date >= DateTime.Today || dpFechaIngreso.SelectedDate is null)
            {
                MessageBox.Show("Completa nombre, usuario, contraseña, celular, carnet, ubicación y ambas fechas. La fecha de nacimiento debe ser anterior a hoy.", "Datos incompletos", MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }
            fechaNacimiento = dpFechaNacimiento.SelectedDate.Value.Date;
            return true;
        }

        private void Ejecutar(bool requiereSeleccion, bool nuevo)
        {
            if (requiereSeleccion && administradorId is null) { MessageBox.Show("Selecciona un empleado de la grilla.", "Administración", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!Validar(out DateTime fechaNacimiento)) return;
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion(); conexion.Open();
                using SqlTransaction tx = conexion.BeginTransaction();
                int objetivo;
                if (nuevo)
                {
                    using SqlCommand insert = new(@"INSERT INTO Administradores
                        (Nombre, Usuario, Contrasena, Estado, Rol, NumeroCelular, FechaNacimiento, CarnetIdentidad, Ubicacion, FechaIngreso)
                        OUTPUT INSERTED.IdAdministrador VALUES (@Nombre,@Usuario,@Contrasena,1,@Rol,@Celular,@Nacimiento,@Carnet,@Ubicacion,@Fecha);", conexion, tx);
                    AgregarParametros(insert, fechaNacimiento); objetivo = Convert.ToInt32(insert.ExecuteScalar());
                }
                else
                {
                    objetivo = administradorId!.Value;
                    using SqlCommand update = new(@"UPDATE Administradores SET Nombre=@Nombre, Usuario=@Usuario, Contrasena=@Contrasena, Rol=@Rol,
                        NumeroCelular=@Celular, FechaNacimiento=@Nacimiento, CarnetIdentidad=@Carnet, Ubicacion=@Ubicacion, FechaIngreso=@Fecha WHERE IdAdministrador=@Id;", conexion, tx);
                    AgregarParametros(update, fechaNacimiento); update.Parameters.Add("@Id", SqlDbType.Int).Value = objetivo; update.ExecuteNonQuery();
                }
                string detalle = $"ID {objetivo}; nombre {txtNombre.Text.Trim()}; usuario {txtUsuario.Text.Trim()}; rol {RolElegido()}; celular {txtCelular.Text.Trim()}; fecha nacimiento {fechaNacimiento:yyyy-MM-dd}; carnet {txtCarnet.Text.Trim()}; ubicación {txtUbicacion.Text.Trim()}; fecha ingreso {dpFechaIngreso.SelectedDate:yyyy-MM-dd}.";
                RegistroAuditoria.Registrar(conexion, tx, actorId, nuevo ? "Agregó empleado" : "Modificó empleado", "Administradores", detalle);
                tx.Commit(); CargarEmpleados(); Limpiar();
            }
            catch (Exception ex) { MessageBox.Show("No se pudo guardar el empleado. Verifica que el usuario no esté repetido y que ejecutaste la migración de Administración.\n\n" + ex.Message, "Administración", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void AgregarParametros(SqlCommand cmd, DateTime fechaNacimiento)
        {
            cmd.Parameters.Add("@Nombre", SqlDbType.VarChar, 100).Value = txtNombre.Text.Trim();
            cmd.Parameters.Add("@Usuario", SqlDbType.VarChar, 50).Value = txtUsuario.Text.Trim();
            cmd.Parameters.Add("@Contrasena", SqlDbType.VarChar, 255).Value = txtContrasena.Text;
            cmd.Parameters.Add("@Rol", SqlDbType.VarChar, 20).Value = RolElegido();
            cmd.Parameters.Add("@Celular", SqlDbType.VarChar, 20).Value = txtCelular.Text.Trim();
            cmd.Parameters.Add("@Nacimiento", SqlDbType.Date).Value = fechaNacimiento;
            cmd.Parameters.Add("@Carnet", SqlDbType.VarChar, 30).Value = txtCarnet.Text.Trim();
            cmd.Parameters.Add("@Ubicacion", SqlDbType.VarChar, 200).Value = txtUbicacion.Text.Trim();
            cmd.Parameters.Add("@Fecha", SqlDbType.Date).Value = dpFechaIngreso.SelectedDate!.Value.Date;
        }

        private void BtnMeter_Click(object sender, RoutedEventArgs e) => Ejecutar(false, true);
        private void BtnGuardar_Click(object sender, RoutedEventArgs e)
        {
            if (administradorId is null) { MessageBox.Show("Selecciona un empleado.", "Administración", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (grillaEmpleados.SelectedItem is DataRowView fila && fila["Usuario"].ToString()!.Equals(usuarioActual, StringComparison.OrdinalIgnoreCase) && RolElegido() != "Jefe")
            { MessageBox.Show("No puedes cambiar tu propia cuenta a Empleado durante esta sesión.", "Administración", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (grillaEmpleados.SelectedItem is DataRowView jefe && jefe["Rol"].ToString() == "Jefe" && RolElegido() != "Jefe" && ContarJefesActivos() <= 1)
            { MessageBox.Show("No se puede dejar el sistema sin un jefe activo.", "Administración", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            Ejecutar(true, false);
        }

        private void CambiarEstado(bool activar, string? accionPersonalizada = null)
        {
            if (administradorId is null || grillaEmpleados.SelectedItem is not DataRowView fila) { MessageBox.Show("Selecciona un empleado.", "Administración", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            if (!activar && fila["Usuario"].ToString()!.Equals(usuarioActual, StringComparison.OrdinalIgnoreCase)) { MessageBox.Show("No puedes desactivar la cuenta con la que tienes la sesión iniciada.", "Administración", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion(); conexion.Open();
                if (!activar && fila["Rol"].ToString() == "Jefe" && ContarJefesActivos(conexion) <= 1) { MessageBox.Show("No se puede desactivar al único jefe activo.", "Administración", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
                using SqlTransaction tx = conexion.BeginTransaction();
                using SqlCommand cmd = new("UPDATE Administradores SET Estado=@Estado WHERE IdAdministrador=@Id;", conexion, tx);
                cmd.Parameters.Add("@Estado", SqlDbType.Bit).Value = activar; cmd.Parameters.Add("@Id", SqlDbType.Int).Value = administradorId.Value; cmd.ExecuteNonQuery();
                RegistroAuditoria.Registrar(conexion, tx, actorId, accionPersonalizada ?? (activar ? "Activó empleado" : "Quitó empleado"), "Administradores",
                    $"ID {administradorId.Value}; {fila["Nombre"]}; usuario {fila["Usuario"]}; {(activar ? "activado" : "desactivado")}.");
                tx.Commit(); CargarEmpleados(); Limpiar();
            }
            catch (Exception ex) { MessageBox.Show("No se pudo cambiar el estado del empleado.\n\n" + ex.Message, "Administración", MessageBoxButton.OK, MessageBoxImage.Error); }
        }
        private void BtnSacar_Click(object sender, RoutedEventArgs e) => CambiarEstado(false);
        private void BtnActivar_Click(object sender, RoutedEventArgs e) => CambiarEstado(true);

        private void BtnEliminar_Click(object sender, RoutedEventArgs e)
        {
            if (administradorId is null || grillaEmpleados.SelectedItem is not DataRowView fila)
            {
                MessageBox.Show("Selecciona un jefe o empleado de la grilla.", "Eliminar usuario", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int idObjetivo = administradorId.Value;
            string usuarioObjetivo = fila["Usuario"].ToString() ?? string.Empty;
            string nombreObjetivo = fila["Nombre"].ToString() ?? "Usuario";
            string rolObjetivo = fila["Rol"].ToString() ?? "Empleado";
            int estadoObjetivo = Convert.ToInt32(fila["Estado"]);
            if (usuarioObjetivo.Equals(usuarioActual, StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("No puedes eliminar la cuenta con la que tienes la sesión iniciada.", "Eliminar usuario", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using SqlConnection conexion = Conexion.ObtenerConexion();
                conexion.Open();
                if (rolObjetivo == "Jefe" && estadoObjetivo == 1 && ContarJefesActivos(conexion) <= 1)
                {
                    MessageBox.Show("No se puede eliminar al único jefe activo del sistema.", "Eliminar usuario", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int referencias;
                using (SqlCommand consulta = new(@"SELECT
                    (SELECT COUNT(*) FROM ComprasProveedor WHERE IdAdministrador=@Id) +
                    (SELECT COUNT(*) FROM Pedidos WHERE IdAdministrador=@Id) +
                    (SELECT COUNT(*) FROM MovimientosInventario WHERE IdAdministrador=@Id) +
                    (SELECT COUNT(*) FROM Auditoria WHERE IdAdministrador=@Id);", conexion))
                {
                    consulta.Parameters.Add("@Id", SqlDbType.Int).Value = idObjetivo;
                    referencias = Convert.ToInt32(consulta.ExecuteScalar());
                }

                string avisoHistorial = referencias > 0
                    ? "\n\nSus ventas, compras, movimientos y auditorías se conservarán y aparecerán con el responsable ‘Cuenta eliminada’."
                    : string.Empty;
                if (MessageBox.Show($"¿Eliminar definitivamente a {nombreObjetivo} ({rolObjetivo}, usuario {usuarioObjetivo}) de la aplicación?{avisoHistorial}",
                    "Confirmar eliminación", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                    return;

                using SqlTransaction transaccion = conexion.BeginTransaction();
                if (referencias > 0)
                {
                    int idCuentaEliminada;
                    using (SqlCommand crear = new(@"IF NOT EXISTS (SELECT 1 FROM Administradores WHERE Usuario='__CUENTA_ELIMINADA__')
                        BEGIN
                            INSERT INTO Administradores (Nombre, Usuario, Contrasena, Estado, Rol)
                            VALUES ('Cuenta eliminada','__CUENTA_ELIMINADA__',@Clave,0,'Empleado');
                        END;", conexion, transaccion))
                    {
                        crear.Parameters.Add("@Clave", SqlDbType.VarChar, 100).Value = Guid.NewGuid().ToString("N");
                        crear.ExecuteNonQuery();
                    }
                    using (SqlCommand consultar = new("SELECT IdAdministrador FROM Administradores WHERE Usuario='__CUENTA_ELIMINADA__';", conexion, transaccion))
                        idCuentaEliminada = Convert.ToInt32(consultar.ExecuteScalar());

                    foreach (string tabla in new[] { "Pedidos", "ComprasProveedor", "MovimientosInventario", "Auditoria" })
                    {
                        using SqlCommand conservar = new($"UPDATE {tabla} SET IdAdministrador=@Historial WHERE IdAdministrador=@Eliminado;", conexion, transaccion);
                        conservar.Parameters.Add("@Historial", SqlDbType.Int).Value = idCuentaEliminada;
                        conservar.Parameters.Add("@Eliminado", SqlDbType.Int).Value = idObjetivo;
                        conservar.ExecuteNonQuery();
                    }
                }

                RegistroAuditoria.Registrar(conexion, transaccion, actorId, "Eliminó usuario", "Administradores",
                    $"ID {idObjetivo}; nombre {nombreObjetivo}; usuario {usuarioObjetivo}; rol {rolObjetivo}; cuenta eliminada permanentemente.");
                using SqlCommand eliminar = new("DELETE FROM Administradores WHERE IdAdministrador=@Id;", conexion, transaccion);
                eliminar.Parameters.Add("@Id", SqlDbType.Int).Value = idObjetivo;
                if (eliminar.ExecuteNonQuery() != 1)
                    throw new InvalidOperationException("El usuario ya no existe o no se pudo eliminar.");
                transaccion.Commit();

                CargarEmpleados();
                Limpiar();
                MessageBox.Show("La cuenta se eliminó de la aplicación. Los registros históricos se conservaron.",
                    "Administración", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("No se pudo eliminar el usuario. No se aplicaron cambios.\n\n" + ex.Message, "Eliminar usuario", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private int ContarJefesActivos() { using SqlConnection c = Conexion.ObtenerConexion(); c.Open(); return ContarJefesActivos(c); }
        private static int ContarJefesActivos(SqlConnection c) { using SqlCommand q = new("SELECT COUNT(*) FROM Administradores WHERE Estado=1 AND Rol='Jefe';", c); return Convert.ToInt32(q.ExecuteScalar()); }

        private void BtnDescargarReporte_Click(object sender, RoutedEventArgs e)
        {
            SaveFileDialog dlg = new() { Title = "Guardar reporte de movimientos de empleados", Filter = "Archivo CSV (*.csv)|*.csv",
                InitialDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Mi Tienda de Bebes", "Reportes descargados"),
                FileName = $"Movimientos_administracion_{DateTime.Now:yyyyMMdd_HHmm}.csv", DefaultExt = ".csv", AddExtension = true, OverwritePrompt = true };
            try { Directory.CreateDirectory(dlg.InitialDirectory); } catch { }
            if (dlg.ShowDialog() != true) return;
            try
            {
                using SqlConnection c = Conexion.ObtenerConexion(); using SqlDataAdapter da = new(@"SELECT AU.FechaAccion, COALESCE(NULLIF(CONCAT(A.Nombre, ' (', A.Usuario, ')'), ' ()'),'Usuario no disponible') AS Responsable, AU.Accion, AU.Detalle
                    FROM Auditoria AU LEFT JOIN Administradores A ON A.IdAdministrador=AU.IdAdministrador
                    WHERE AU.TablaAfectada='Administradores' ORDER BY AU.FechaAccion DESC, AU.IdAuditoria DESC;", c);
                DataTable data = new(); da.Fill(data); StringBuilder csv = new(); csv.AppendLine("Fecha y hora;Responsable;Acción;Detalle");
                foreach (DataRow row in data.Rows) csv.AppendLine(string.Join(";", row.ItemArray.Select(v => "\"" + Convert.ToString(v)?.Replace("\"", "\"\"") + "\"")));
                File.WriteAllText(dlg.FileName, "\uFEFF" + csv, Encoding.UTF8);
                MessageBox.Show($"Reporte guardado en:\n{dlg.FileName}\n\nMovimientos incluidos: {data.Rows.Count}", "Administración", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show("No se pudo descargar el reporte.\n\n" + ex.Message, "Administración", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void BtnLimpiar_Click(object sender, RoutedEventArgs e) => Limpiar();
        private void Limpiar()
        {
            administradorId = null; grillaEmpleados.SelectedItem = null; txtNombre.Clear(); txtUsuario.Clear(); txtContrasena.Clear();
            txtCelular.Clear(); dpFechaNacimiento.SelectedDate = null; txtCarnet.Clear(); txtUbicacion.Clear(); dpFechaIngreso.SelectedDate = DateTime.Today; cmbRol.SelectedIndex = 0;
        }
    }
}
