using Microsoft.Data.Sqlite;
using System.Data;
using System.Text;

namespace AppTiendaBebes
{
    // Tipos usados por los formularios; SQLite aplica afinidad flexible de tipos.
    public enum SqlDbType
    {
        Int,
        Bit,
        VarChar,
        NVarChar,
        Decimal,
        Date,
        DateTime2,
        VarBinary
    }

    public static class SqliteParameterExtensions
    {
        public static SqliteParameter Add(this SqliteParameterCollection parameters, string name, SqlDbType type)
        {
            var parameter = new SqliteParameter(name, Map(type));
            parameters.Add(parameter);
            return parameter;
        }

        public static SqliteParameter Add(this SqliteParameterCollection parameters, string name, SqlDbType type, int size)
        {
            var parameter = new SqliteParameter(name, Map(type)) { Size = size };
            parameters.Add(parameter);
            return parameter;
        }

        private static SqliteType Map(SqlDbType type) => type switch
        {
            SqlDbType.Int or SqlDbType.Bit => SqliteType.Integer,
            SqlDbType.VarBinary => SqliteType.Blob,
            SqlDbType.Decimal => SqliteType.Real,
            SqlDbType.Date or SqlDbType.DateTime2 => SqliteType.Text,
            _ => SqliteType.Text
        };
    }

    public sealed class SqlDataAdapter : IDisposable
    {
        public SqlCommand SelectCommand { get; }

        public SqlDataAdapter(string commandText, SqlConnection connection)
        {
            SelectCommand = new SqlCommand(commandText, connection);
        }

        public SqlDataAdapter(SqlCommand command)
        {
            SelectCommand = command;
        }

        public int Fill(DataTable table)
        {
            ArgumentNullException.ThrowIfNull(table);
            bool abrirAlFinal = SelectCommand.Connection?.State != ConnectionState.Open;
            try
            {
                if (abrirAlFinal)
                    SelectCommand.Connection!.Open();
                using SqlDataReader reader = SelectCommand.ExecuteReader();
                var nombres = new string[reader.FieldCount];
                for (int i = 0; i < reader.FieldCount; i++)
                {
                    string nombre = string.IsNullOrWhiteSpace(reader.GetName(i)) ? $"Columna{i + 1}" : reader.GetName(i);
                    string baseNombre = nombre;
                    int sufijo = 2;
                    while (table.Columns.Contains(nombre)) nombre = $"{baseNombre}_{sufijo++}";
                    nombres[i] = nombre;
                    if (!table.Columns.Contains(nombre))
                    {
                        Type tipo = reader.GetFieldType(i) ?? typeof(object);
                        if (tipo == typeof(DBNull) || tipo.IsByRef || tipo.IsPointer) tipo = typeof(object);
                        table.Columns.Add(new DataColumn(nombre, tipo) { AllowDBNull = true });
                    }
                }

                int filas = 0;
                table.BeginLoadData();
                try
                {
                    object[] valores = new object[reader.FieldCount];
                    while (reader.Read())
                    {
                        reader.GetValues(valores);
                        var fila = new object[reader.FieldCount];
                        for (int i = 0; i < valores.Length; i++)
                            fila[i] = valores[i] is string texto ? RepararTexto(texto) : valores[i];
                        table.Rows.Add(fila);
                        filas++;
                    }
                }
                finally { table.EndLoadData(); }
                return filas;
            }
            finally
            {
                if (abrirAlFinal && SelectCommand.Connection?.State == ConnectionState.Open)
                    SelectCommand.Connection.Close();
            }
        }

        private static string RepararTexto(string texto)
        {
            string actual = texto;
            for (int intento = 0; intento < 3 && (actual.Contains("Ã") || actual.Contains("Â") || actual.Contains("â€") || actual.Contains("ðŸ")); intento++)
            {
                if (actual.Any(caracter => caracter > 255)) break;
                string corregido = Encoding.UTF8.GetString(Encoding.Latin1.GetBytes(actual));
                if (corregido.Contains('�') || corregido.Length == 0) break;
                int marcasActual = actual.Count(caracter => caracter == 'Ã' || caracter == 'Â' || caracter == 'ð');
                int marcasCorregido = corregido.Count(caracter => caracter == 'Ã' || caracter == 'Â' || caracter == 'ð');
                if (marcasCorregido >= marcasActual) break;
                actual = corregido;
            }
            return actual;
        }

        public void Dispose() { }
    }
}
