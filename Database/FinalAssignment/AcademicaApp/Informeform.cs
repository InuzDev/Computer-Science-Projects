using Microsoft.Data.SqlClient;
using System.Data;

namespace AcademicaApp;

public class InformeForm : Form
{
   private readonly ComboBox cboEstudiante = new() { DropDownStyle = ComboBoxStyle.DropDownList };
   private readonly ComboBox cboPeriodo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
   private readonly Label lblTitulo = new()
   {
      Left = 20,
      Top = 62,
      Width = 720,
      Height = 26,
      Text = "INFORME DE INSCRIPCION",
      Font = new Font("Segoe UI", 13, FontStyle.Bold)
   };
   private readonly Label lblPeriodo = new() { Left = 20, Top = 96, Width = 720 };
   private readonly Label lblEstudiante = new() { Left = 20, Top = 120, Width = 720 };
   private readonly Label lblCarrera = new() { Left = 20, Top = 144, Width = 720 };
   private readonly DataGridView grid = new()
   {
      Left = 20,
      Top = 178,
      Width = 720,
      Height = 270,
      ReadOnly = true,
      AllowUserToAddRows = false,
      RowHeadersVisible = false,
      AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
   };
   private readonly Label lblTotales = new()
   {
      Left = 20,
      Top = 460,
      Width = 720,
      Height = 26,
      Font = new Font("Segoe UI", 10, FontStyle.Bold)
   };

   public InformeForm()
   {
      Text = "Informe de inscripcion";
      StartPosition = FormStartPosition.CenterParent;
      ClientSize = new Size(760, 505);

      Controls.Add(new Label { Text = "Estudiante", Left = 20, Top = 18, Width = 80 });
      cboEstudiante.SetBounds(105, 14, 330, 28);
      Controls.Add(cboEstudiante);
      Controls.Add(new Label { Text = "Periodo", Left = 450, Top = 18, Width = 60 });
      cboPeriodo.SetBounds(515, 14, 130, 28);
      Controls.Add(cboPeriodo);

      var btn = new Button { Text = "Generar", Left = 655, Top = 12, Width = 85, Height = 32 };
      btn.Click += (_, _) => Generar();
      Controls.Add(btn);

      Controls.Add(lblTitulo);
      Controls.Add(lblPeriodo);
      Controls.Add(lblEstudiante);
      Controls.Add(lblCarrera);
      Controls.Add(grid);
      grid.Anchor = AnchorStyles.Top
                  | AnchorStyles.Left
                  | AnchorStyles.Right;
      Controls.Add(lblTotales);

      Load += (_, _) =>
      {
         LlenarCombo(cboEstudiante,
               "SELECT RTRIM(IdEstudiante) AS Id, " +
               "       RTRIM(IdEstudiante) + ' - ' + ISNULL(Nombre, '') + ' ' + ISNULL(Apellido, '') AS Texto " +
               "FROM estudiante ORDER BY Apellido, Nombre");
         LlenarCombo(cboPeriodo,
               "SELECT RTRIM(CodigoPeriodo) AS Id, RTRIM(CodigoPeriodo) AS Texto " +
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

   // "Juan Alberto" + "Luna Perez" -> "Juan A. Luna P."
   private static string FormatearNombre(string? nombre, string? apellido)
   {
      var n = (nombre ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
      var a = (apellido ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
      var partes = new List<string>();

      if (n.Length > 0) partes.Add(n[0]);
      if (n.Length > 1) partes.Add(char.ToUpper(n[1][0]) + ".");
      if (a.Length > 0) partes.Add(a[0]);
      if (a.Length > 1) partes.Add(char.ToUpper(a[1][0]) + ".");

      return string.Join(" ", partes);
   }

   private void Generar()
   {
      if (cboEstudiante.SelectedValue is not string est || cboPeriodo.SelectedValue is not string per)
      {
         MessageBox.Show("Seleccione un estudiante y un periodo.");
         return;
      }

      const string sql =
          // Table 0: header
          "SELECT e.IdEstudiante, e.Nombre, e.Apellido, c.NombreCarrera, " +
          "       p.CodigoPeriodo, p.descripcion " +
          "FROM estudiante e " +
          "CROSS JOIN periodo p " +
          "LEFT JOIN carrera c ON c.IdCarrera = e.IdCarrera " +
          "WHERE e.IdEstudiante = @est AND p.CodigoPeriodo = @per; " +
          // Table 1: enrolled groups
          "SELECT RTRIM(gi.CodigoAsign) AS Id, RTRIM(gi.NumGrupo) AS Numero, " +
          "       a.Nombre AS Asignatura, a.Creditos, g.Horario " +
          "FROM grupoinscrito gi " +
          "JOIN grupo g ON g.CodigoPeriodo = gi.CodigoPeriodo AND g.CodigoAsign = gi.CodigoAsign " +
          "            AND g.NumGrupo = gi.NumGrupo " +
          "JOIN asignatura a ON a.CodigoAsign = gi.CodigoAsign " +
          "WHERE gi.IdEstudiante = @est AND gi.CodigoPeriodo = @per " +
          "ORDER BY gi.CodigoAsign, gi.NumGrupo; " +
          // Table 2: totals
          "SELECT COUNT(*) AS TotalGrupos, ISNULL(SUM(a.Creditos), 0) AS TotalCreditos " +
          "FROM grupoinscrito gi " +
          "JOIN asignatura a ON a.CodigoAsign = gi.CodigoAsign " +
          "WHERE gi.IdEstudiante = @est AND gi.CodigoPeriodo = @per;";

      try
      {
         using var conn = Db.Open();
         using var cmd = new SqlCommand(sql, conn);
         cmd.Parameters.Add("@est", SqlDbType.Char, 8).Value = est;
         cmd.Parameters.Add("@per", SqlDbType.Char, 10).Value = per;

         using var da = new SqlDataAdapter(cmd);
         var ds = new DataSet();
         da.Fill(ds);

         if (ds.Tables[0].Rows.Count == 0)
         {
            MessageBox.Show("No se encontro el estudiante o el periodo.");
            return;
         }

         var h = ds.Tables[0].Rows[0];
         string desc = h["descripcion"] is DBNull ? "" : " - " + h["descripcion"];
         lblPeriodo.Text = $"Periodo academico: {h["CodigoPeriodo"].ToString()!.Trim()}{desc}";
         lblEstudiante.Text = $"Estudiante: {h["IdEstudiante"].ToString()!.Trim()}  " +
                              FormatearNombre(h["Nombre"] as string, h["Apellido"] as string);
         lblCarrera.Text = "Carrera: " + (h["NombreCarrera"] is DBNull ? "(sin carrera)" : h["NombreCarrera"]);

         grid.DataSource = ds.Tables[1];
         grid.Columns["Id"]!.HeaderText = "Id";
         grid.Columns["Numero"]!.HeaderText = "Numero";
         grid.Columns["Id"]!.FillWeight = 70;
         grid.Columns["Numero"]!.FillWeight = 60;
         grid.Columns["Asignatura"]!.FillWeight = 200;
         grid.Columns["Creditos"]!.FillWeight = 60;
         grid.Columns["Horario"]!.FillWeight = 110;

         var t = ds.Tables[2].Rows[0];
         lblTotales.Text = $"Total de grupos inscritos: {t["TotalGrupos"]}      Total de creditos: {t["TotalCreditos"]}";
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al generar el informe: " + ex.Message);
      }
   }
}
