using Microsoft.Data.SqlClient;
using System;
using System.Data;

namespace AppTiendaBebes
{
    internal static class RegistroAuditoria
    {
        public static void Registrar(SqlConnection conexion, SqlTransaction transaccion, int actorId,
            string accion, string tabla, string detalle)
        {
            using SqlCommand comando = new(
                @"INSERT INTO Auditoria (IdAdministrador, Accion, TablaAfectada, Detalle)
                  VALUES (@Actor, @Accion, @Tabla, @Detalle);", conexion, transaccion);
            comando.Parameters.Add("@Actor", SqlDbType.Int).Value = actorId > 0 ? actorId : DBNull.Value;
            comando.Parameters.Add("@Accion", SqlDbType.VarChar, 100).Value = accion;
            comando.Parameters.Add("@Tabla", SqlDbType.VarChar, 100).Value = tabla;
            comando.Parameters.Add("@Detalle", SqlDbType.VarChar, 500).Value = detalle.Length > 500 ? detalle[..500] : detalle;
            comando.ExecuteNonQuery();
        }
    }
}
