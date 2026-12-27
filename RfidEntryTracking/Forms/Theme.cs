using System;
using System.Drawing;
using System.Windows.Forms;

namespace RfidEntryTracking
{
    // One look for every screen, taken from the login window: navy + blue accent.
    // Colors only (no font or size changes), so the layouts stay exactly as designed.
    internal static class Theme
    {
        public static readonly Color Navy = Color.FromArgb(24, 32, 48);
        public static readonly Color Accent = Color.FromArgb(37, 99, 235);
        public static readonly Color AccentHover = Color.FromArgb(29, 78, 216);
        public static readonly Color Background = Color.FromArgb(243, 245, 249);
        public static readonly Color DisabledButton = Color.FromArgb(160, 168, 184);
        private static readonly Color GridLine = Color.FromArgb(225, 229, 236);
        private static readonly Color RowAlternate = Color.FromArgb(247, 249, 252);

        // The icon embedded in the exe (app.ico), shared by every window and the taskbar.
        private static readonly Icon AppIcon = LoadIcon();

        private static Icon LoadIcon()
        {
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch (Exception) { return null; }
        }

        public static void ApplyIcon(Form form)
        {
            if (AppIcon != null) { form.Icon = AppIcon; }
        }

        // Call once, after the form and any controls built in code exist.
        public static void Apply(Form form)
        {
            ApplyIcon(form);
            form.BackColor = Background;
            Style(form.Controls);
        }

        private static void Style(Control.ControlCollection controls)
        {
            foreach (Control control in controls)
            {
                var button = control as Button;
                var grid = control as DataGridView;
                if (button != null) { StyleButton(button); }
                else if (grid != null) { StyleGrid(grid); }

                Style(control.Controls);
            }
        }

        private static void StyleButton(Button button)
        {
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = AccentHover;
            button.ForeColor = Color.White;
            button.UseVisualStyleBackColor = false;
            button.Cursor = Cursors.Hand;

            EventHandler refresh = (s, e) => button.BackColor = button.Enabled ? Accent : DisabledButton;
            button.EnabledChanged += refresh;
            refresh(button, EventArgs.Empty);
        }

        private static void StyleGrid(DataGridView grid)
        {
            grid.EnableHeadersVisualStyles = false;
            grid.BorderStyle = BorderStyle.None;
            grid.BackgroundColor = Color.White;
            grid.GridColor = GridLine;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Navy;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Navy;
            grid.AlternatingRowsDefaultCellStyle.BackColor = RowAlternate;
            grid.DefaultCellStyle.SelectionBackColor = Accent;
            grid.DefaultCellStyle.SelectionForeColor = Color.White;
        }
    }
}
