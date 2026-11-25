namespace AcademicaApp;

public static class UiTheme
{
   public static void StyleGrid(DataGridView grid)
   {
      grid.BackgroundColor = Color.White;
      grid.BorderStyle = BorderStyle.FixedSingle;
      grid.GridColor = Color.FromArgb(225, 230, 237);

      grid.Font = new Font("Segoe UI", 10);

      grid.EnableHeadersVisualStyles = false;
      grid.RowHeadersVisible = false;

      // Column headers
      grid.ColumnHeadersDefaultCellStyle.BackColor =
          Color.FromArgb(23, 38, 59);

      grid.ColumnHeadersDefaultCellStyle.ForeColor =
          Color.White;

      grid.ColumnHeadersDefaultCellStyle.SelectionBackColor =
          Color.FromArgb(23, 38, 59);

      grid.ColumnHeadersHeightSizeMode =
          DataGridViewColumnHeadersHeightSizeMode.AutoSize;

      // Cells
      grid.DefaultCellStyle.BackColor = Color.White;
      grid.DefaultCellStyle.ForeColor = Color.FromArgb(30, 41, 59);

      grid.DefaultCellStyle.SelectionBackColor =
          Color.FromArgb(48, 75, 112);

      grid.DefaultCellStyle.SelectionForeColor = Color.White;

      grid.DefaultCellStyle.WrapMode =
          DataGridViewTriState.True;

      grid.DefaultCellStyle.Padding = new Padding(4);

      // Alternating rows
      grid.AlternatingRowsDefaultCellStyle.BackColor =
          Color.FromArgb(243, 246, 250);

      // Sizing
      grid.AutoSizeColumnsMode =
          DataGridViewAutoSizeColumnsMode.Fill;

      grid.AutoSizeRowsMode =
          DataGridViewAutoSizeRowsMode.AllCells;

      grid.ScrollBars = ScrollBars.Both;
      grid.AllowUserToResizeColumns = true;
      grid.ShowCellToolTips = true;
   }

   public static void Apply(Control parent)
   {
      if (parent is DataGridView grid)
      {
         StyleGrid(grid);
         return;
      }

      foreach (Control control in parent.Controls)
      {
         Apply(control);
      }
   }
}
