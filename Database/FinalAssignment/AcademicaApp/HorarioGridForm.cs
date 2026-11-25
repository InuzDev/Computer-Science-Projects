using Microsoft.Data.SqlClient;
using System.Data;

namespace AcademicaApp;

public class HorarioGridForm : Form
{
   private readonly ComboBox cboEstudiante = new() { DropDownStyle = ComboBoxStyle.DropDownList };
   private readonly ComboBox cboPeriodo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
   private readonly Label lblEstudiante = new() { Left = 20, Top = 56, Width = 840, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
   private readonly Label lblCarrera = new() { Left = 20, Top = 80, Width = 840 };
   private readonly Label lblPeriodo = new() { Left = 20, Top = 102, Width = 840 };
   private readonly DataGridView grid = new()
   {
      Left = 20,
      Top = 132,
      Width = 840,
      Height = 440,
      ReadOnly = true,
      AllowUserToAddRows = false,
      RowHeadersVisible = false,
      AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
      AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
   };

   public HorarioGridForm()
   {
      Text = "Horario cuadriculado";
      StartPosition = FormStartPosition.CenterParent;
      ClientSize = new Size(880, 590);

      Controls.Add(new Label { Text = "Estudiante", Left = 20, Top = 18, Width = 80 });
      cboEstudiante.SetBounds(105, 14, 360, 28);
      Controls.Add(cboEstudiante);
      Controls.Add(new Label { Text = "Periodo", Left = 485, Top = 18, Width = 60 });
      cboPeriodo.SetBounds(550, 14, 200, 28);
      Controls.Add(cboPeriodo);

      var btn = new Button { Text = "Mostrar", Left = 765, Top = 12, Width = 95, Height = 32 };
      btn.Click += (_, _) => Mostrar();
      Controls.Add(btn);

      Controls.Add(lblEstudiante);
      Controls.Add(lblCarrera);
      Controls.Add(lblPeriodo);
      Controls.Add(grid);
      grid.Anchor = AnchorStyles.Top
                  | AnchorStyles.Bottom
                  | AnchorStyles.Left
                  | AnchorStyles.Right;


      Load += (_, _) =>
      {
         LlenarCombo(cboEstudiante,
               "SELECT RTRIM(IdEstudiante) AS Id, " +
               "       RTRIM(IdEstudiante) + ' - ' + ISNULL(Nombre, '') + ' ' + ISNULL(Apellido, '') AS Texto " +
               "FROM estudiante ORDER BY Apellido, Nombre");
         LlenarCombo(cboPeriodo,
               "SELECT RTRIM(CodigoPeriodo) AS Id, " +
               "       RTRIM(CodigoPeriodo) + ISNULL(' - ' + descripcion, '') AS Texto " +
               "FROM periodo ORDER BY CodigoPeriodo DESC");
      };
   }

   private void LlenarCombo(ComboBox cbo, string sql)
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
         cbo.SelectedIndex = dt.Rows.Count > 0 ? 0 : -1;
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al cargar listas: " + ex.Message);
      }
   }

   private void Mostrar()
   {
      if (cboEstudiante.SelectedValue is not string est || cboPeriodo.SelectedValue is not string per)
      {
         MessageBox.Show("Seleccione un estudiante y un periodo.");
         return;
      }

      try
      {
         using var conn = Db.Open();
         using var cmd = new SqlCommand("dbo.usp_HorarioEstudiante", conn)
         {
            CommandType = CommandType.StoredProcedure
         };
         cmd.Parameters.Add("@Id", SqlDbType.Char, 8).Value = est;
         cmd.Parameters.Add("@CodigoPeriodo", SqlDbType.Char, 10).Value = per;

         // The procedure returns two result sets: Tables[0] = header, Tables[1] = grid
         using var da = new SqlDataAdapter(cmd);
         var ds = new DataSet();
         da.Fill(ds);

         if (ds.Tables[0].Rows.Count == 0)
         {
            MessageBox.Show("No se encontro el estudiante o el periodo.");
            return;
         }

         var h = ds.Tables[0].Rows[0];
         lblEstudiante.Text = h["Estudiante"].ToString();
         lblCarrera.Text = "Carrera: " + h["Carrera"];
         lblPeriodo.Text = h["Periodo"].ToString();

         grid.DataSource = ds.Tables[1];
         grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
         grid.Columns[0].FillWeight = 60;   // hour column is narrower
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al ejecutar el procedimiento: " + ex.Message);
      }
   }
}
