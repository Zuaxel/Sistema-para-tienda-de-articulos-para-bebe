using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace AppTiendaBebes
{
    internal static class ReportePdfVisual
    {
        private const double PageWidth = 842;
        private const double PageHeight = 595;
        private const double Margin = 36;
        private static readonly (double R, double G, double B) Blue = Hex("4C72B8");
        private static readonly (double R, double G, double B) Dark = Hex("3E3E3E");
        private static readonly (double R, double G, double B) Pale = Hex("E7F0E2");
        private static readonly (double R, double G, double B) Ink = Hex("344054");
        private static readonly (double R, double G, double B) Gray = Hex("667085");
        private static readonly (double R, double G, double B)[] Bars =
        {
            Hex("233F70"), Hex("385C2A"), Hex("A6A6A6"), Hex("C29700"),
            Hex("4777C8"), Hex("70A948"), Hex("C85B12"), Hex("444444")
        };

        private sealed class Page
        {
            public StringBuilder Ops { get; } = new();
            public double Y { get; set; } = 535;
        }

        public static byte[] Crear(DataTable resumen, DataTable detalle, string tipo, string rango)
        {
            List<Page> paginas = new();
            Page pagina = NuevaPagina(paginas, tipo, rango, 1);
            DibujarMetricas(pagina, resumen, detalle, tipo);
            pagina.Y -= 12;
            if (tipo is "Ventas" or "Productos" or "Proveedores")
            {
                DibujarGrafico(pagina, resumen, detalle, tipo);
                pagina.Y -= 14;
            }

            DibujarTabla(paginas, ref pagina, resumen, tipo, rango, "RESUMEN DE " + tipo.ToUpperInvariant(),
                ColumnasResumen(tipo));
            if (detalle.Rows.Count > 0 && tipo is "Ventas" or "Proveedores")
                DibujarTabla(paginas, ref pagina, detalle, tipo, rango,
                    tipo == "Ventas" ? "DETALLE DE PRODUCTOS VENDIDOS" : "DETALLE DE PRODUCTOS RECIBIDOS",
                    ColumnasDetalle(tipo));

            return CrearPdf(paginas);
        }

        private static Page NuevaPagina(List<Page> paginas, string tipo, string rango, int numero)
        {
            Page pagina = new(); paginas.Add(pagina);
            Rect(pagina.Ops, 0, 557, PageWidth, 38, Blue);
            Texto(pagina.Ops, "MI TIENDA DE BEBES", Margin, 570, 11, (1, 1, 1), true);
            Texto(pagina.Ops, "INFORME DE " + tipo.ToUpperInvariant(), Margin, 535, 22, Blue, true);
            Texto(pagina.Ops, "PERIODO: " + rango, Margin, 516, 9, Gray, false);
            Texto(pagina.Ops, "Emitido: " + DateTime.Now.ToString("dd/MM/yyyy HH:mm", CultureInfo.CurrentCulture), PageWidth - 210, 516, 9, Gray, false);
            Linea(pagina.Ops, Margin, 505, PageWidth - Margin, 505, Hex("D7DDE5"), 0.8);
            pagina.Y = 489;
            return pagina;
        }

        private static void DibujarMetricas(Page p, DataTable resumen, DataTable detalle, string tipo)
        {
            decimal total = Sumar(resumen, "Total");
            if (tipo == "Ventas") total = Sumar(resumen, "Total");
            else if (tipo == "Proveedores") total = Sumar(resumen, "Total");
            else if (tipo == "Productos") total = Sumar(resumen, "UnidadesTotales");
            else total = resumen.Rows.Count;

            string valorCentral = tipo is "Ventas" or "Proveedores" ? "Bs. " + total.ToString("N2", CultureInfo.CurrentCulture) : total.ToString("N0", CultureInfo.CurrentCulture);
            string etiquetaCentral = tipo switch
            {
                "Ventas" => "INGRESOS TOTALES",
                "Proveedores" => "GASTO TOTAL",
                "Productos" => "UNIDADES EN CATALOGO",
                _ => "MOVIMIENTOS REGISTRADOS"
            };
            int conteo = tipo == "Ventas" ? resumen.Rows.Count : tipo == "Proveedores" ? resumen.Rows.Count : detalle.Rows.Count > 0 ? detalle.Rows.Count : resumen.Rows.Count;
            string etiquetaConteo = tipo switch { "Ventas" => "VENTAS", "Inventario" => "MOVIMIENTOS", "Proveedores" => "COMPRAS", _ => "PRODUCTOS" };
            decimal unidades = tipo == "Ventas" ? Sumar(resumen, "Unidades") : tipo == "Productos" ? Sumar(resumen, "UnidadesTotales") : 0;

            DibujarTarjeta(p, Margin, p.Y - 57, 244, 51, etiquetaCentral, valorCentral, Blue);
            DibujarTarjeta(p, Margin + 256, p.Y - 57, 244, 51, etiquetaConteo + " REGISTRADOS", conteo.ToString("N0", CultureInfo.CurrentCulture), Hex("385C2A"));
            DibujarTarjeta(p, Margin + 512, p.Y - 57, 258, 51, tipo == "Ventas" ? "UNIDADES VENDIDAS" : "RANGO CONSULTADO", tipo == "Ventas" ? unidades.ToString("N0", CultureInfo.CurrentCulture) : "" , Hex("C29700"));
            p.Y -= 70;
        }

        private static void DibujarTarjeta(Page p, double x, double y, double w, double h, string titulo, string valor, (double R, double G, double B) acento)
        {
            Rect(p.Ops, x, y, w, h, Hex("F5F7FA"));
            Rect(p.Ops, x, y, 4, h, acento);
            Texto(p.Ops, titulo, x + 13, y + 33, 8, Gray, true);
            Texto(p.Ops, valor, x + 13, y + 12, 15, Ink, true);
        }

        private static void DibujarGrafico(Page p, DataTable resumen, DataTable detalle, string tipo)
        {
            List<(string Nombre, decimal Valor)> datos = new();
            if (tipo == "Ventas" && detalle.Columns.Contains("Producto") && detalle.Columns.Contains("Importe"))
            {
                datos = detalle.AsEnumerable().GroupBy(r => Convert.ToString(r["Producto"]) ?? "Producto")
                    .Select(g => (g.Key, g.Sum(r => ADecimal(r["Importe"]))))
                    .OrderByDescending(g => g.Item2).Take(7).ToList();
            }
            else if (tipo == "Productos" && resumen.Columns.Contains("Producto") && resumen.Columns.Contains("UnidadesTotales"))
            {
                datos = resumen.AsEnumerable().Select(r => (Convert.ToString(r["Producto"]) ?? "Producto", ADecimal(r["UnidadesTotales"])))
                    .OrderByDescending(g => g.Item2).Take(7).ToList();
            }
            else if (tipo == "Proveedores" && resumen.Columns.Contains("Proveedor") && resumen.Columns.Contains("Total"))
            {
                datos = resumen.AsEnumerable().Select(r => (Convert.ToString(r["Proveedor"]) ?? "Proveedor", ADecimal(r["Total"])))
                    .OrderByDescending(g => g.Item2).Take(7).ToList();
            }
            if (datos.Count == 0) return;

            Texto(p.Ops, tipo == "Ventas" ? "INGRESOS POR PRODUCTO" : tipo == "Productos" ? "UNIDADES POR PRODUCTO" : "COMPRAS POR PROVEEDOR", Margin, p.Y, 10, Dark, true);
            p.Y -= 13;
            double baseY = p.Y - 69, maxHeight = 58, chartX = Margin + 14, chartW = PageWidth - 2 * Margin - 28;
            Linea(p.Ops, chartX, baseY, chartX + chartW, baseY, Hex("C9D1DC"), 0.6);
            decimal max = Math.Max(1, datos.Max(d => d.Valor));
            double step = chartW / datos.Count;
            for (int i = 0; i < datos.Count; i++)
            {
                double barH = maxHeight * (double)(datos[i].Valor / max);
                double bw = Math.Min(40, step * 0.54), bx = chartX + step * i + (step - bw) / 2;
                Rect(p.Ops, bx, baseY, bw, barH, Bars[i % Bars.Length]);
                string label = Cortar(datos[i].Nombre, Math.Max(8, (int)(step / 4.2)));
                Texto(p.Ops, label, bx - 10, baseY - 11, 6.5, Gray, false);
            }
            p.Y = baseY - 28;
        }

        private static string[] ColumnasResumen(string tipo) => tipo switch
        {
            "Ventas" => new[] { "Venta", "Fecha", "Comprador", "Carnet", "Productos", "Paquetes", "Unidades", "Vendedor", "Total" },
            "Productos" => new[] { "Codigo", "Producto", "Categoria", "PrecioCompra", "PrecioVenta", "PaquetesEnStock", "UnidadesSueltas", "UnidadesPorPaquete", "UnidadesTotales", "EstadoStock", "FechaAgregado" },
            "Inventario" => new[] { "Movimiento", "Fecha", "Producto", "Tipo", "Paquetes", "UnidadesSueltas", "TotalUnidades", "PaquetesActuales", "UnidadesSueltasActuales", "Responsable", "Observacion" },
            _ => new[] { "Compra", "Fecha", "Proveedor", "Estado", "Productos", "Unidades", "Total", "RegistradoPor" }
        };

        private static string[] ColumnasDetalle(string tipo) => tipo == "Ventas"
            ? new[] { "Venta", "Comprador", "Carnet", "Producto", "Paquetes", "UnidadesSueltas", "UnidadesTotales", "PrecioPorUnidad", "Importe" }
            : new[] { "Compra", "Proveedor", "Producto", "Cantidad", "CostoUnitario", "Importe" };

        private static void DibujarTabla(List<Page> paginas, ref Page p, DataTable tabla, string tipo, string rango, string titulo, string[] columnas)
        {
            string[] existentes = columnas.Where(tabla.Columns.Contains).ToArray();
            if (existentes.Length == 0) return;
            if (p.Y < 110) p = NuevaPagina(paginas, tipo, rango, paginas.Count + 1);
            Texto(p.Ops, titulo, Margin, p.Y, 10, Dark, true); p.Y -= 24;
            double totalW = PageWidth - Margin * 2, x = Margin;
            double[] pesos = Pesos(existentes);
            double sumPeso = pesos.Sum();
            double[] widths = pesos.Select(v => totalW * v / sumPeso).ToArray();
            DibujarCabeceraTabla(p.Ops, ref x, p.Y, existentes, widths);
            p.Y -= 24;
            int indice = 0;
            foreach (DataRow row in tabla.Rows)
            {
                if (p.Y < 45)
                {
                    p = NuevaPagina(paginas, tipo, rango, paginas.Count + 1);
                    x = Margin; DibujarCabeceraTabla(p.Ops, ref x, p.Y, existentes, widths); p.Y -= 24;
                }
                if (indice % 2 == 1) Rect(p.Ops, Margin, p.Y - 5, totalW, 20, Hex("F2F4F7"));
                x = Margin;
                for (int c = 0; c < existentes.Length; c++)
                {
                    string texto = ValorCelda(row[existentes[c]]);
                    int maxChars = Math.Max(5, (int)(widths[c] / 4.4));
                    if (EsMoneda(existentes[c])) texto = "Bs. " + texto;
                    Texto(p.Ops, Cortar(texto, maxChars), x + 5, p.Y + 2, 7, Ink, false);
                    x += widths[c];
                }
                p.Y -= 20; indice++;
            }
            p.Y -= 12;
        }

        private static double[] Pesos(string[] columnas) => columnas.Select(c => c switch
        {
            "Producto" => 1.8, "Comprador" or "Proveedor" or "Responsable" or "RegistradoPor" or "Vendedor" => 1.35,
            "Observacion" => 1.55, "Fecha" => 1.2, "Carnet" => 1.1, "EstadoStock" => 1.05,
            "Importe" or "Total" or "PrecioCompra" or "PrecioVenta" or "PrecioPorUnidad" or "CostoUnitario" => 0.95,
            _ => 0.75
        }).ToArray();

        private static void DibujarCabeceraTabla(StringBuilder ops, ref double x, double y, string[] columnas, double[] widths)
        {
            double totalW = widths.Sum(); Rect(ops, Margin, y - 7, totalW, 24, Dark);
            for (int i = 0; i < columnas.Length; i++)
            {
                Texto(ops, Cortar(EtiquetaColumna(columnas[i]), Math.Max(5, (int)(widths[i] / 4.1))), x + 5, y + 2, 6.2, (1, 1, 1), true);
                x += widths[i];
            }
        }

        private static void Pie(Page p, int n)
        {
            Linea(p.Ops, Margin, 25, PageWidth - Margin, 25, Hex("D7DDE5"), 0.6);
            Texto(p.Ops, "MI TIENDA DE BEBES  |  REPORTE DE USO INTERNO", Margin, 13, 7, Gray, false);
            Texto(p.Ops, "Pagina " + n.ToString(CultureInfo.InvariantCulture), PageWidth - 90, 13, 7, Gray, false);
        }

        private static string ValorCelda(object valor)
        {
            if (valor == DBNull.Value) return "-";
            if (valor is DateTime fecha) return fecha.ToString("dd/MM/yy HH:mm", CultureInfo.CurrentCulture);
            if (valor is decimal || valor is double || valor is float) return Convert.ToDecimal(valor).ToString("N2", CultureInfo.CurrentCulture);
            return Convert.ToString(valor, CultureInfo.CurrentCulture) ?? "-";
        }
        private static string EtiquetaColumna(string columna) => columna switch
        {
            "UnidadesSueltas" or "UnidadesSueltasActuales" => "U. SUELTAS",
            "UnidadesTotales" => "U. TOTALES",
            "PaquetesEnStock" or "PaquetesActuales" => "PAQ. STOCK",
            "PrecioPorUnidad" => "PRECIO/UNID.",
            "PrecioCompra" => "COSTO",
            "PrecioVenta" => "PRECIO VENTA",
            "Productos" => "PROD.",
            "UnidadesPorPaquete" => "U./PAQ.",
            "EstadoStock" => "ESTADO",
            "FechaAgregado" => "FECHA ALTA",
            "RegistradoPor" => "RESPONSABLE",
            "Observacion" => "OBSERVACION",
            "Total" => "TOTAL",
            _ => columna.ToUpperInvariant()
        };
        private static bool EsMoneda(string columna) => columna is "Total" or "Importe" or "PrecioCompra" or "PrecioVenta" or "PrecioPorUnidad" or "CostoUnitario";
        private static decimal Sumar(DataTable tabla, string columna) => tabla.Columns.Contains(columna) ? tabla.AsEnumerable().Sum(r => ADecimal(r[columna])) : 0;
        private static decimal ADecimal(object valor) => valor == DBNull.Value ? 0 : Convert.ToDecimal(valor, CultureInfo.CurrentCulture);
        private static string Cortar(string texto, int max) => texto.Length <= max ? texto : texto[..Math.Max(1, max - 3)] + "...";
        private static (double R, double G, double B) Hex(string hex) => (
            Convert.ToInt32(hex.Substring(0, 2), 16) / 255.0,
            Convert.ToInt32(hex.Substring(2, 2), 16) / 255.0,
            Convert.ToInt32(hex.Substring(4, 2), 16) / 255.0);

        private static void Texto(StringBuilder ops, string texto, double x, double y, double size, (double R, double G, double B) color, bool bold)
        {
            string limpio = Escapar(Ascii(texto));
            ops.Append("BT /").Append(bold ? "F2" : "F1").Append(' ').Append(F(size)).Append(" Tf ")
                .Append(F(color.R)).Append(' ').Append(F(color.G)).Append(' ').Append(F(color.B)).Append(" rg ")
                .Append(F(x)).Append(' ').Append(F(y)).Append(" Td (").Append(limpio).Append(") Tj ET\n");
        }
        private static void Rect(StringBuilder ops, double x, double y, double w, double h, (double R, double G, double B) color) =>
            ops.Append(F(color.R)).Append(' ').Append(F(color.G)).Append(' ').Append(F(color.B)).Append(" rg ")
                .Append(F(x)).Append(' ').Append(F(y)).Append(' ').Append(F(w)).Append(' ').Append(F(h)).Append(" re f\n");
        private static void Linea(StringBuilder ops, double x1, double y1, double x2, double y2, (double R, double G, double B) color, double width) =>
            ops.Append(F(color.R)).Append(' ').Append(F(color.G)).Append(' ').Append(F(color.B)).Append(" RG ").Append(F(width)).Append(" w ")
                .Append(F(x1)).Append(' ').Append(F(y1)).Append(" m ").Append(F(x2)).Append(' ').Append(F(y2)).Append(" l S\n");
        private static string F(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
        private static string Ascii(string value)
        {
            string normalized = value.Normalize(NormalizationForm.FormD); StringBuilder result = new();
            foreach (char c in normalized)
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && c <= 127) result.Append(c);
            return result.ToString().Normalize(NormalizationForm.FormC);
        }
        private static string Escapar(string value) => value.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

        private static byte[] CrearPdf(List<Page> paginas)
        {
            for (int i = 0; i < paginas.Count; i++) Pie(paginas[i], i + 1);
            List<byte[]> objetos = new()
            {
                Encoding.ASCII.GetBytes("<< /Type /Catalog /Pages 2 0 R >>"), Array.Empty<byte>(),
                Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"),
                Encoding.ASCII.GetBytes("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>")
            };
            List<int> pageIds = new();
            foreach (Page p in paginas)
            {
                int pageId = objetos.Count + 1; pageIds.Add(pageId);
                objetos.Add(Encoding.ASCII.GetBytes($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {F(PageWidth)} {F(PageHeight)}] /Resources << /Font << /F1 3 0 R /F2 4 0 R >> >> /Contents {pageId + 1} 0 R >>"));
                byte[] content = Encoding.ASCII.GetBytes(p.Ops.ToString());
                using MemoryStream stream = new();
                stream.Write(Encoding.ASCII.GetBytes($"<< /Length {content.Length} >>\nstream\n")); stream.Write(content); stream.Write(Encoding.ASCII.GetBytes("endstream"));
                objetos.Add(stream.ToArray());
            }
            objetos[1] = Encoding.ASCII.GetBytes($"<< /Type /Pages /Kids [{string.Join(" ", pageIds.Select(i => i + " 0 R"))}] /Count {pageIds.Count} >>");
            using MemoryStream pdf = new(); pdf.Write(Encoding.ASCII.GetBytes("%PDF-1.4\n%----\n"));
            List<long> offsets = new() { 0 };
            for (int i = 0; i < objetos.Count; i++)
            {
                offsets.Add(pdf.Position); pdf.Write(Encoding.ASCII.GetBytes($"{i + 1} 0 obj\n")); pdf.Write(objetos[i]); pdf.Write(Encoding.ASCII.GetBytes("\nendobj\n"));
            }
            long xref = pdf.Position; pdf.Write(Encoding.ASCII.GetBytes($"xref\n0 {objetos.Count + 1}\n0000000000 65535 f \n"));
            for (int i = 1; i < offsets.Count; i++) pdf.Write(Encoding.ASCII.GetBytes(offsets[i].ToString("0000000000", CultureInfo.InvariantCulture) + " 00000 n \n"));
            pdf.Write(Encoding.ASCII.GetBytes($"trailer\n<< /Size {objetos.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF"));
            return pdf.ToArray();
        }
    }
}
