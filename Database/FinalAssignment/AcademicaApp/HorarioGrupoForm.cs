using Microsoft.Data.SqlClient;
using System.Data;

namespace AcademicaApp;

public class HorarioGrupoForm : Form
{
   private readonly DataGridView gridGrupos = NuevoGrid(20, 20, 720, 200);
   private readonly DataGridView gridHorario = NuevoGrid(20, 255, 440, 190);

   private readonly ComboBox cboDia = new() { DropDownStyle = ComboBoxStyle.DropDownList };
   private readonly DateTimePicker dtpInicio = new()
   {
      Format = DateTimePickerFormat.Time,
      ShowUpDown = true,
      Value = DateTime.Today.AddHours(8)
   };
   private readonly DateTimePicker dtpFin = new()
   {
      Format = DateTimePickerFormat.Time,
      ShowUpDown = true,
      Value = DateTime.Today.AddHours(10)
   };

   // Key of the selected group
   private string? periodo, asign, numGrupo;

   public HorarioGrupoForm()
   {
      Text = "Horario de grupos";
      StartPosition = FormStartPosition.CenterParent;
      ClientSize = new Size(760, 470);

      Controls.Add(gridGrupos);
      Controls.Add(new Label { Text = "Horarios del grupo seleccionado", Left = 20, Top = 232, Width = 300 });
      Controls.Add(gridHorario);

      AddRow("Dia", cboDia, 255);
      AddRow("Hora inicio", dtpInicio, 290);
      AddRow("Hora fin", dtpFin, 325);
      AddButton("Agregar horario", 365, Agregar);
      AddButton("Eliminar seleccionado", 410, Eliminar);

      Load += (_, _) => { CargarDias(); CargarGrupos(); };
      gridGrupos.SelectionChanged += (_, _) => SeleccionarGrupo();
   }

   private static DataGridView NuevoGrid(int left, int top, int width, int height) => new()
   {
      Left = left,
      Top = top,
      Width = width,
      Height = height,
      ReadOnly = true,
      AllowUserToAddRows = false,
      MultiSelect = false,
      RowHeadersVisible = false,
      SelectionMode = DataGridViewSelectionMode.FullRowSelect,
      AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
   };

   private void AddRow(string label, Control c, int top)
   {
      Controls.Add(new Label { Text = label, Left = 480, Top = top + 3, Width = 90 });
      c.Left = 575; c.Top = top; c.Width = 165;
      Controls.Add(c);
   }

   private void AddButton(string text, int top, Action onClick)
   {
      var b = new Button { Text = text, Left = 480, Top = top, Width = 260, Height = 36 };
      b.Click += (_, _) => onClick();
      Controls.Add(b);
   }

   private void CargarDias()
   {
      try
      {
         using var conn = Db.Open();
         using var da = new SqlDataAdapter(
             "SELECT Dia AS Id, Descripcion AS Texto FROM diasemana ORDER BY Dia", conn);
         var dt = new DataTable();
         da.Fill(dt);
         cboDia.DisplayMember = "Texto";
         cboDia.ValueMember = "Id";
         cboDia.DataSource = dt;
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al cargar dias: " + ex.Message);
      }
   }

   private void CargarGrupos()
   {
      string? p = periodo, a = asign, n = numGrupo;   // to restore the selection afterwards
      try
      {
         using var conn = Db.Open();
         using var da = new SqlDataAdapter(
             "SELECT RTRIM(g.CodigoPeriodo) AS Periodo, RTRIM(g.CodigoAsign) AS Asignatura, " +
             "       a.Nombre AS Nombre, RTRIM(g.NumGrupo) AS Grupo, g.Horario " +
             "FROM grupo g " +
             "JOIN asignatura a ON a.CodigoAsign = g.CodigoAsign " +
             "ORDER BY g.CodigoPeriodo DESC, g.CodigoAsign, g.NumGrupo", conn);
         var dt = new DataTable();
         da.Fill(dt);
         gridGrupos.DataSource = dt;
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al cargar grupos: " + ex.Message);
         return;
      }

      // Re-select the group that was selected before reloading
      foreach (DataGridViewRow r in gridGrupos.Rows)
      {
         if ((string?)r.Cells["Periodo"].Value == p &&
             (string?)r.Cells["Asignatura"].Value == a &&
             (string?)r.Cells["Grupo"].Value == n)
         {
            r.Selected = true;
            gridGrupos.CurrentCell = r.Cells[0];
            break;
         }
      }
      SeleccionarGrupo();
   }

   private void SeleccionarGrupo()
   {
      if (gridGrupos.SelectedRows.Count == 0) { periodo = asign = numGrupo = null; return; }
      var r = gridGrupos.SelectedRows[0];
      periodo = (string?)r.Cells["Periodo"].Value;
      asign = (string?)r.Cells["Asignatura"].Value;
      numGrupo = (string?)r.Cells["Grupo"].Value;
      CargarHorario();
   }

   private void CargarHorario()
   {
      try
      {
         using var conn = Db.Open();
         using var cmd = new SqlCommand(
             "SELECT h.Dia, d.Descripcion AS NombreDia, h.HoraInicio, h.HoraFin " +
             "FROM horariogrupo h JOIN diasemana d ON d.Dia = h.Dia " +
             "WHERE h.CodigoPeriodo=@per AND h.CodigoAsign=@asi AND h.NumGrupo=@num " +
             "ORDER BY h.Dia, h.HoraInicio", conn);
         AddKeyParams(cmd);
         using var da = new SqlDataAdapter(cmd);
         var dt = new DataTable();
         da.Fill(dt);
         gridHorario.DataSource = dt;

         gridHorario.Columns["Dia"]!.Visible = false;
         gridHorario.Columns["NombreDia"]!.HeaderText = "Dia";
         gridHorario.Columns["HoraInicio"]!.DefaultCellStyle.Format = @"hh\:mm";
         gridHorario.Columns["HoraFin"]!.DefaultCellStyle.Format = @"hh\:mm";
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al cargar el horario: " + ex.Message);
      }
   }

   private void AddKeyParams(SqlCommand cmd)
   {
      cmd.Parameters.Add("@per", SqlDbType.Char, 10).Value = periodo!;
      cmd.Parameters.Add("@asi", SqlDbType.Char, 8).Value = asign!;
      cmd.Parameters.Add("@num", SqlDbType.Char, 4).Value = numGrupo!;
   }

   private void Agregar()
   {
      if (periodo == null) { MessageBox.Show("Seleccione un grupo."); return; }
      if (cboDia.SelectedValue == null) { MessageBox.Show("Seleccione el dia."); return; }

      TimeSpan ini = dtpInicio.Value.TimeOfDay, fin = dtpFin.Value.TimeOfDay;
      if (fin <= ini)
      {
         MessageBox.Show("La hora fin debe ser mayor que la hora inicio.");
         return;
      }

      try
      {
         using var conn = Db.Open();

         // Do not allow overlapping blocks on the same day for this group
         using (var chk = new SqlCommand(
             "SELECT COUNT(*) FROM horariogrupo " +
             "WHERE CodigoPeriodo=@per AND CodigoAsign=@asi AND NumGrupo=@num " +
             "  AND Dia=@dia AND HoraInicio < @fin AND HoraFin > @ini", conn))
         {
            AddKeyParams(chk);
            chk.Parameters.Add("@dia", SqlDbType.TinyInt).Value = cboDia.SelectedValue!;
            chk.Parameters.Add("@ini", SqlDbType.Time).Value = ini;
            chk.Parameters.Add("@fin", SqlDbType.Time).Value = fin;
            if ((int)chk.ExecuteScalar()! > 0)
            {
               MessageBox.Show("Ese horario se solapa con otro del mismo dia.");
               return;
            }
         }

         using var cmd = new SqlCommand(
             "INSERT INTO horariogrupo (CodigoPeriodo, CodigoAsign, NumGrupo, Dia, HoraInicio, HoraFin) " +
             "VALUES (@per, @asi, @num, @dia, @ini, @fin)", conn);
         AddKeyParams(cmd);
         cmd.Parameters.Add("@dia", SqlDbType.TinyInt).Value = cboDia.SelectedValue!;
         cmd.Parameters.Add("@ini", SqlDbType.Time).Value = ini;
         cmd.Parameters.Add("@fin", SqlDbType.Time).Value = fin;
         cmd.ExecuteNonQuery();
      }
      catch (SqlException ex) when (ex.Number is 2627 or 2601)
      {
         MessageBox.Show("Ya existe un horario con ese dia y hora de inicio.");
         return;
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al agregar: " + ex.Message);
         return;
      }

      CargarGrupos();   // reloads the groups so the new condensed Horario is visible
   }

   private void Eliminar()
   {
      if (periodo == null || gridHorario.SelectedRows.Count == 0)
      {
         MessageBox.Show("Seleccione un horario de la lista.");
         return;
      }
      var r = gridHorario.SelectedRows[0];
      var dia = r.Cells["Dia"].Value;
      var ini = r.Cells["HoraInicio"].Value;

      if (MessageBox.Show("Eliminar el horario seleccionado?", "Confirmar",
              MessageBoxButtons.YesNo) != DialogResult.Yes) return;

      try
      {
         using var conn = Db.Open();
         using var cmd = new SqlCommand(
             "DELETE FROM horariogrupo " +
             "WHERE CodigoPeriodo=@per AND CodigoAsign=@asi AND NumGrupo=@num " +
             "  AND Dia=@dia AND HoraInicio=@ini", conn);
         AddKeyParams(cmd);
         cmd.Parameters.Add("@dia", SqlDbType.TinyInt).Value = dia!;
         cmd.Parameters.Add("@ini", SqlDbType.Time).Value = ini!;
         cmd.ExecuteNonQuery();
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al eliminar: " + ex.Message);
         return;
      }

      CargarGrupos();
   }
}
