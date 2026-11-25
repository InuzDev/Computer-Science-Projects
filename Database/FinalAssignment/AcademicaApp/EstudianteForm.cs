using Microsoft.Data.SqlClient;
using System.Data;

namespace AcademicaApp;

public class EstudianteForm : Form
{
   private readonly DataGridView grid = new()
   {
      Left = 20,
      Top = 20,
      Width = 660,
      Height = 220,
      ReadOnly = true,
      AllowUserToAddRows = false,
      MultiSelect = false,
      RowHeadersVisible = false,
      SelectionMode = DataGridViewSelectionMode.FullRowSelect,
      AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
   };

   private readonly TextBox txtId = new() { MaxLength = 8 };
   private readonly TextBox txtNombre = new() { MaxLength = 30 };
   private readonly TextBox txtApellido = new() { MaxLength = 30 };
   private readonly ComboBox cboCarrera = new() { DropDownStyle = ComboBoxStyle.DropDownList };
   private readonly ComboBox cboCatPago = new() { DropDownStyle = ComboBoxStyle.DropDownList };
   private readonly ComboBox cboNacionalidad = new() { DropDownStyle = ComboBoxStyle.DropDownList };
   private readonly TextBox txtDireccion = new() { MaxLength = 256, Multiline = true, Height = 60 };
   private bool editando = false;

   public EstudianteForm()
   {
      Text = "Estudiantes";
      StartPosition = FormStartPosition.CenterParent;
      ClientSize = new Size(700, 540);

      Controls.Add(grid);
      grid.Anchor = AnchorStyles.Top
                  | AnchorStyles.Left
                  | AnchorStyles.Right;
      AddRow("Id estudiante", txtId, 260);
      AddRow("Nombre", txtNombre, 290);
      AddRow("Apellido", txtApellido, 320);
      AddRow("Carrera", cboCarrera, 350);
      AddRow("Categoria de pago", cboCatPago, 380);
      AddRow("Nacionalidad", cboNacionalidad, 410);
      AddRow("Direccion", txtDireccion, 440);

      AddButton("Nuevo", 420, 260, Nuevo);
      AddButton("Guardar", 420, 310, Guardar);
      AddButton("Eliminar", 420, 360, Eliminar);

      Load += (_, _) =>
      {
         CargarCombo(cboCarrera,
               "SELECT RTRIM(IdCarrera) AS Id, NombreCarrera AS Texto FROM carrera ORDER BY NombreCarrera");
         CargarCombo(cboCatPago,
               "SELECT RTRIM(IdCatPago) AS Id, Descripcion AS Texto FROM categoriapago ORDER BY Descripcion");
         CargarCombo(cboNacionalidad,
               "SELECT RTRIM(IdNacionalidad) AS Id, NombreNacionalidad AS Texto FROM nacionalidad ORDER BY NombreNacionalidad");
         Cargar();
         Nuevo();
      };
      grid.SelectionChanged += (_, _) => CargarSeleccion();
   }

   private void AddRow(string label, Control c, int top)
   {
      Controls.Add(new Label { Text = label, Left = 20, Top = top + 3, Width = 115 });
      c.Left = 140; c.Top = top; c.Width = 240;
      Controls.Add(c);
   }

   private void AddButton(string text, int left, int top, Action onClick)
   {
      var b = new Button { Text = text, Left = left, Top = top, Width = 120, Height = 36 };
      b.Click += (_, _) => onClick();
      Controls.Add(b);
   }

   private void CargarCombo(ComboBox cbo, string sql)
   {
      try
      {
         using var conn = Db.Open();
         using var da = new SqlDataAdapter(sql, conn);
         var dt = new DataTable();
         da.Fill(dt);
         cbo.DisplayMember = "Texto";
         cbo.ValueMember = "Id";
         cbo.DataSource = dt;
         cbo.SelectedIndex = -1;
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al cargar listas: " + ex.Message);
      }
   }

   private void Cargar()
   {
      try
      {
         using var conn = Db.Open();
         using var da = new SqlDataAdapter(
             "SELECT e.IdEstudiante, e.Nombre, e.Apellido, " +
             "       c.NombreCarrera AS Carrera, e.Direccion, " +
             "       e.IdCarrera, e.IdCatPago, e.IdNacionalidad " +
             "FROM estudiante e " +
             "LEFT JOIN carrera c ON c.IdCarrera = e.IdCarrera " +
             "ORDER BY e.IdEstudiante", conn);
         var dt = new DataTable();
         da.Fill(dt);
         grid.DataSource = dt;

         // Ids are kept for editing but hidden from the user
         grid.Columns["IdCarrera"]!.Visible = false;
         grid.Columns["IdCatPago"]!.Visible = false;
         grid.Columns["IdNacionalidad"]!.Visible = false;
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

      txtId.Text = r.Cells["IdEstudiante"].Value?.ToString()?.Trim() ?? "";
      txtNombre.Text = r.Cells["Nombre"].Value?.ToString() ?? "";
      txtApellido.Text = r.Cells["Apellido"].Value?.ToString() ?? "";
      txtDireccion.Text = r.Cells["Direccion"].Value?.ToString() ?? "";
      cboCarrera.SelectedValue = r.Cells["IdCarrera"].Value?.ToString()?.Trim() ?? "";
      cboCatPago.SelectedValue = r.Cells["IdCatPago"].Value?.ToString()?.Trim() ?? "";
      cboNacionalidad.SelectedValue = r.Cells["IdNacionalidad"].Value?.ToString()?.Trim() ?? "";

      txtId.ReadOnly = true;   // primary key can't change when editing
      editando = true;
   }

   private void Nuevo()
   {
      grid.ClearSelection();
      txtId.Clear();
      txtNombre.Clear();
      txtApellido.Clear();
      txtDireccion.Clear();
      cboCarrera.SelectedIndex = -1;
      cboCatPago.SelectedIndex = -1;
      cboNacionalidad.SelectedIndex = -1;
      txtId.ReadOnly = false;
      editando = false;
      txtId.Focus();
   }

   private void Guardar()
   {
      if (txtId.Text.Trim() == "" || txtNombre.Text.Trim() == "" || txtApellido.Text.Trim() == "")
      {
         MessageBox.Show("El id, el nombre y el apellido son obligatorios.");
         return;
      }
      if (cboCarrera.SelectedValue == null || cboCatPago.SelectedValue == null ||
          cboNacionalidad.SelectedValue == null)
      {
         MessageBox.Show("Seleccione la carrera, la categoria de pago y la nacionalidad.");
         return;
      }

      string sql = editando
          ? "UPDATE estudiante SET Nombre=@nom, Apellido=@ape, IdCarrera=@car, " +
            "IdCatPago=@pag, IdNacionalidad=@nac, Direccion=@dir WHERE IdEstudiante=@id"
          : "INSERT INTO estudiante (IdEstudiante, Nombre, Apellido, IdCarrera, IdCatPago, IdNacionalidad, Direccion) " +
            "VALUES (@id, @nom, @ape, @car, @pag, @nac, @dir)";

      try
      {
         using var conn = Db.Open();
         using var cmd = new SqlCommand(sql, conn);
         cmd.Parameters.Add("@id", SqlDbType.Char, 8).Value = txtId.Text.Trim();
         cmd.Parameters.Add("@nom", SqlDbType.VarChar, 30).Value = txtNombre.Text.Trim();
         cmd.Parameters.Add("@ape", SqlDbType.VarChar, 30).Value = txtApellido.Text.Trim();
         cmd.Parameters.Add("@car", SqlDbType.Char, 5).Value = cboCarrera.SelectedValue!;
         cmd.Parameters.Add("@pag", SqlDbType.Char, 3).Value = cboCatPago.SelectedValue!;
         cmd.Parameters.Add("@nac", SqlDbType.Char, 3).Value = cboNacionalidad.SelectedValue!;
         cmd.Parameters.Add("@dir", SqlDbType.VarChar, 256).Value =
             string.IsNullOrWhiteSpace(txtDireccion.Text) ? DBNull.Value : txtDireccion.Text.Trim();
         cmd.ExecuteNonQuery();
      }
      catch (SqlException ex) when (ex.Number is 2627 or 2601)
      {
         MessageBox.Show("Ya existe un estudiante con ese id.");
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
      if (!editando) { MessageBox.Show("Seleccione un estudiante de la lista."); return; }
      if (MessageBox.Show($"Eliminar al estudiante {txtId.Text}?", "Confirmar",
              MessageBoxButtons.YesNo) != DialogResult.Yes) return;

      try
      {
         using var conn = Db.Open();
         using var cmd = new SqlCommand("DELETE FROM estudiante WHERE IdEstudiante=@id", conn);
         cmd.Parameters.Add("@id", SqlDbType.Char, 8).Value = txtId.Text.Trim();
         cmd.ExecuteNonQuery();
      }
      catch (SqlException ex) when (ex.Number == 547)
      {
         MessageBox.Show("No se puede eliminar: el estudiante tiene inscripciones.");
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
