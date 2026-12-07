
using Microsoft.Data.SqlClient;
using System;

namespace AppTiendaBebes
{
    public static class InicializarAdministrador
    {
        public static bool CrearPrimeraCuenta(
            string nombre,
            string usuario,
            string contrasena)
        {
            if (string.IsNullOrWhiteSpace(nombre) ||
                string.IsNullOrWhiteSpace(usuario) ||
                string.IsNullOrWhiteSpace(contrasena))
            {
                throw new ArgumentException(
                    "Completa todos los campos."
                );
            }

            using SqlConnection conexion = Conexion.ObtenerConexion();
            conexion.Open();

            using SqlCommand comprobar = new SqlCommand(
                "SELECT COUNT(*) FROM Administradores",
                conexion
            );

            int cantidad = Convert.ToInt32(comprobar.ExecuteScalar());

            if (cantidad > 0)
                return false;

            using SqlCommand comando = new SqlCommand(
                @"INSERT INTO Administradores
                  (Nombre, Usuario, Contrasena, Estado, Rol)
                  VALUES
                  (@Nombre, @Usuario, @Contrasena, 1, 'Jefe')",
                conexion
            );

            comando.Parameters.AddWithValue("@Nombre", nombre);
            comando.Parameters.AddWithValue("@Usuario", usuario);
            comando.Parameters.AddWithValue("@Contrasena", contrasena);
            comando.ExecuteNonQuery();

            return true;
        }
    }
}
