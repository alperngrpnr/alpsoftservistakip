using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using alpsoftservistakip.Helpers;

namespace alpsoftservistakip
{
    public partial class UpdateNotesWindow : Window
    {
        public UpdateNotesWindow(string version, string title, List<UpdateNoteItem> notes)
        {
            InitializeComponent();
            txtVersionBadge.Text = $"v{version}";
            if (!string.IsNullOrWhiteSpace(title))
                txtTitle.Text = title;
            icNotes.ItemsSource = notes ?? new List<UpdateNoteItem>();
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            try { DialogResult = true; } catch { Close(); }
        }
    }
}
