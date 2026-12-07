using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AppTiendaBebes
{
    internal sealed class ImagePreviewWindow : Window
    {
        private readonly IReadOnlyList<BitmapImage> imagenes;
        private readonly Image imagenPrincipal;
        private readonly TextBlock contador;
        private int indice;

        public ImagePreviewWindow(string nombreProducto, IReadOnlyList<BitmapImage> imagenes, int indiceInicial)
        {
            this.imagenes = imagenes;
            indice = indiceInicial;
            Title = $"Fotos del producto: {nombreProducto}";
            Width = 950;
            Height = 720;
            MinWidth = 620;
            MinHeight = 460;
            Background = new SolidColorBrush(Color.FromRgb(35, 52, 66));
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ResizeMode = ResizeMode.CanResize;
            PreviewKeyDown += AlPresionarTecla;

            Grid contenedor = new() { Margin = new Thickness(20) };
            contenedor.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contenedor.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            contenedor.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            contenedor.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            contenedor.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            contenedor.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock titulo = new()
            {
                Text = nombreProducto,
                FontSize = 20,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, 0, 0, 16),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            Grid.SetRow(titulo, 0);
            Grid.SetColumnSpan(titulo, 3);
            contenedor.Children.Add(titulo);

            imagenPrincipal = new Image { Stretch = Stretch.Uniform, Margin = new Thickness(12, 0, 12, 0) };
            Grid.SetRow(imagenPrincipal, 1);
            Grid.SetColumn(imagenPrincipal, 1);
            contenedor.Children.Add(imagenPrincipal);

            Button anterior = CrearBoton("❮", "Imagen anterior");
            anterior.Click += (_, _) => Mover(-1);
            Grid.SetRow(anterior, 1);
            Grid.SetColumn(anterior, 0);
            contenedor.Children.Add(anterior);

            Button siguiente = CrearBoton("❯", "Imagen siguiente");
            siguiente.Click += (_, _) => Mover(1);
            Grid.SetRow(siguiente, 1);
            Grid.SetColumn(siguiente, 2);
            contenedor.Children.Add(siguiente);

            contador = new TextBlock
            {
                FontSize = 14,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 14, 0, 0)
            };
            Grid.SetRow(contador, 2);
            Grid.SetColumnSpan(contador, 3);
            contenedor.Children.Add(contador);

            Content = contenedor;
            MostrarImagen();
        }

        private static Button CrearBoton(string contenido, string ayuda) => new()
        {
            Content = contenido,
            Width = 48,
            Height = 54,
            MinHeight = 0,
            Padding = new Thickness(0),
            FontSize = 22,
            Background = new SolidColorBrush(Color.FromRgb(38, 123, 170)),
            Foreground = Brushes.White,
            BorderBrush = new SolidColorBrush(Color.FromRgb(142, 201, 232)),
            ToolTip = ayuda,
            VerticalAlignment = VerticalAlignment.Center
        };

        private void Mover(int cambio)
        {
            if (imagenes.Count == 0) return;
            indice = (indice + cambio + imagenes.Count) % imagenes.Count;
            MostrarImagen();
        }

        private void MostrarImagen()
        {
            if (imagenes.Count == 0) return;
            imagenPrincipal.Source = imagenes[indice];
            contador.Text = $"Imagen {indice + 1} de {imagenes.Count}   ·   Usa las flechas ← y → del teclado";
        }

        private void AlPresionarTecla(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Left) { Mover(-1); e.Handled = true; }
            else if (e.Key == Key.Right) { Mover(1); e.Handled = true; }
            else if (e.Key == Key.Escape) { Close(); e.Handled = true; }
        }
    }
}
