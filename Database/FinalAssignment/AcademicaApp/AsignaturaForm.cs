using Microsoft.Data.SqlClient;
using System.Data;

namespace AcademicaApp;

public class AsignaturaForm : Form
{
   private readonly DataGridView grid = new()
   {
      Left = 20,
      Top = 20,
      Width = 640,
      Height = 220,
      ReadOnly = true,
      AllowUserToAddRows = false,
      MultiSelect = false,
      RowHeadersVisible = false,
      SelectionMode = DataGridViewSelectionMode.FullRowSelect,
      AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
   };

   private readonly TextBox txtCodigo = new() { MaxLength = 8 };
   private readonly TextBox txtNombre = new() { MaxLength = 40 };
   private readonly NumericUpDown numCreditos = new() { Maximum = 20 };
   private readonly NumericUpDown numTeorica = new() { Maximum = 20 };
   private readonly NumericUpDown numPractica = new() { Maximum = 20 };
   private bool editando = false;

   public AsignaturaForm()
   {
      Text = "Asignaturas";
      StartPosition = FormStartPosition.CenterParent;
      ClientSize = new Size(680, 420);

      Controls.Add(grid);
      grid.Anchor = AnchorStyles.Top
                  | AnchorStyles.Left
                  | AnchorStyles.Right;
      AddRow("Codigo", txtCodigo, 260);
      AddRow("Nombre", txtNombre, 290);
      AddRow("Creditos", numCreditos, 320);
      AddRow("Horas teoricas", numTeorica, 350);
      AddRow("Horas practicas", numPractica, 380);

      AddButton("Nuevo", 420, 260, Nuevo);
      AddButton("Guardar", 420, 310, Guardar);
      AddButton("Eliminar", 420, 360, Eliminar);

      Load += (_, _) => { Cargar(); Nuevo(); };
      grid.SelectionChanged += (_, _) => CargarSeleccion();
   }

   private void AddRow(string label, Control c, int top)
   {
      Controls.Add(new Label { Text = label, Left = 20, Top = top + 3, Width = 110 });
      c.Left = 140; c.Top = top; c.Width = 240;
      Controls.Add(c);
   }

   private void AddButton(string text, int left, int top, Action onClick)
   {
      var b = new Button { Text = text, Left = left, Top = top, Width = 120, Height = 36 };
      b.Click += (_, _) => onClick();
      Controls.Add(b);
   }

   private void Cargar()
   {
      try
      {
         using var conn = Db.Open();
         using var da = new SqlDataAdapter(
             "SELECT CodigoAsign, Nombre, Creditos, HorasTeorica, HorasPractica " +
             "FROM asignatura ORDER BY CodigoAsign", conn);
         var dt = new DataTable();
         da.Fill(dt);
         grid.DataSource = dt;
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al cargar: " + ex.Message);
      }
   }

   private void CargarSeleccion()
   {
      if (grid.SelectedRows.Count == 0) return;
      var r = grid.SelectedRows[0];

      txtCodigo.Text = r.Cells["CodigoAsign"].Value?.ToString()?.Trim() ?? "";
      txtNombre.Text = r.Cells["Nombre"].Value?.ToString() ?? "";
      numCreditos.Value = r.Cells["Creditos"].Value is int c ? c : 0;
      numTeorica.Value = r.Cells["HorasTeorica"].Value is int t ? t : 0;
      numPractica.Value = r.Cells["HorasPractica"].Value is int p ? p : 0;

      txtCodigo.ReadOnly = true;   // the key can't change when editing
      editando = true;
   }

   private void Nuevo()
   {
      grid.ClearSelection();
      txtCodigo.Clear();
      txtNombre.Clear();
      numCreditos.Value = numTeorica.Value = numPractica.Value = 0;
      txtCodigo.ReadOnly = false;
      editando = false;
      txtCodigo.Focus();
   }

   private void Guardar()
   {
      if (txtCodigo.Text.Trim() == "" || txtNombre.Text.Trim() == "")
      {
         MessageBox.Show("El codigo y el nombre son obligatorios.");
         return;
      }

      string sql = editando
          ? "UPDATE asignatura SET Nombre=@nom, Creditos=@cre, HorasTeorica=@teo, HorasPractica=@pra " +
            "WHERE CodigoAsign=@cod"
          : "INSERT INTO asignatura (CodigoAsign, Nombre, Creditos, HorasTeorica, HorasPractica) " +
            "VALUES (@cod, @nom, @cre, @teo, @pra)";

      try
      {
         using var conn = Db.Open();
         using var cmd = new SqlCommand(sql, conn);
         cmd.Parameters.Add("@cod", SqlDbType.Char, 8).Value = txtCodigo.Text.Trim();
         cmd.Parameters.Add("@nom", SqlDbType.VarChar, 40).Value = txtNombre.Text.Trim();
         cmd.Parameters.Add("@cre", SqlDbType.Int).Value = (int)numCreditos.Value;
         cmd.Parameters.Add("@teo", SqlDbType.Int).Value = (int)numTeorica.Value;
         cmd.Parameters.Add("@pra", SqlDbType.Int).Value = (int)numPractica.Value;
         cmd.ExecuteNonQuery();
      }
      catch (SqlException ex) when (ex.Number is 2627 or 2601)
      {
         MessageBox.Show("Ya existe una asignatura con ese codigo.");
         return;
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al guardar: " + ex.Message);
         return;
      }

      Cargar();
      Nuevo();
   }

   private void Eliminar()
   {
      if (!editando) { MessageBox.Show("Seleccione una asignatura de la lista."); return; }
      if (MessageBox.Show($"Eliminar {txtCodigo.Text}?", "Confirmar",
              MessageBoxButtons.YesNo) != DialogResult.Yes) return;

      try
      {
         using var conn = Db.Open();
         using var cmd = new SqlCommand("DELETE FROM asignatura WHERE CodigoAsign=@cod", conn);
         cmd.Parameters.Add("@cod", SqlDbType.Char, 8).Value = txtCodigo.Text.Trim();
         cmd.ExecuteNonQuery();
      }
      catch (SqlException ex) when (ex.Number == 547)
      {
         MessageBox.Show("No se puede eliminar: la asignatura tiene grupos asociados.");
         return;
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al eliminar: " + ex.Message);
         return;
      }

      Cargar();
      Nuevo();
   }
}
