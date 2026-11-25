using Microsoft.Data.SqlClient;
using System.Data;

namespace AcademicaApp;

public class InscripcionForm : Form
{
   private readonly ComboBox cboEstudiante = new() { DropDownStyle = ComboBoxStyle.DropDownList };
   private readonly ComboBox cboPeriodo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
   private readonly DataGridView gridDisp = NuevoGrid(20, 72, 460, 280);
   private readonly DataGridView gridIns = NuevoGrid(590, 72, 460, 250);
   private readonly DataGridView gridHorario = NuevoGrid(20, 415, 700, 180);
   private readonly Label lblTotales = new() { Left = 590, Top = 328, Width = 460, Height = 24 };
   private readonly Label lblCondensado = new() { Left = 20, Top = 388, Width = 1030, Height = 22 };


   private DataGridView activo;     // the grid whose selected group is shown in the schedule detail
   private bool cargando = true;

   private const string SqlDisponibles =
       "SELECT RTRIM(g.CodigoAsign) AS Asignatura, a.Nombre, RTRIM(g.NumGrupo) AS Grupo, " +
       "       a.Creditos, g.CupoGrupo - ISNULL(c.Inscritos, 0) AS Cupos, g.Horario " +
       "FROM grupo g " +
       "JOIN asignatura a ON a.CodigoAsign = g.CodigoAsign " +
       "LEFT JOIN (SELECT CodigoPeriodo, CodigoAsign, NumGrupo, COUNT(*) AS Inscritos " +
       "           FROM grupoinscrito GROUP BY CodigoPeriodo, CodigoAsign, NumGrupo) c " +
       "       ON c.CodigoPeriodo = g.CodigoPeriodo AND c.CodigoAsign = g.CodigoAsign " +
       "      AND c.NumGrupo = g.NumGrupo " +
       "WHERE g.CodigoPeriodo = @per " +
       "  AND (g.CupoGrupo IS NULL OR g.CupoGrupo > ISNULL(c.Inscritos, 0)) " +
       "  AND NOT EXISTS (SELECT 1 FROM grupoinscrito gi " +
       "                  WHERE gi.CodigoPeriodo = g.CodigoPeriodo AND gi.IdEstudiante = @est " +
       "                    AND gi.CodigoAsign = g.CodigoAsign) " +
       "ORDER BY g.CodigoAsign, g.NumGrupo";

   private const string SqlInscritos =
       "SELECT RTRIM(gi.CodigoAsign) AS Asignatura, a.Nombre, RTRIM(gi.NumGrupo) AS Grupo, " +
       "       a.Creditos, g.Horario " +
       "FROM grupoinscrito gi " +
       "JOIN grupo g ON g.CodigoPeriodo = gi.CodigoPeriodo AND g.CodigoAsign = gi.CodigoAsign " +
       "            AND g.NumGrupo = gi.NumGrupo " +
       "JOIN asignatura a ON a.CodigoAsign = gi.CodigoAsign " +
       "WHERE gi.CodigoPeriodo = @per AND gi.IdEstudiante = @est " +
       "ORDER BY gi.CodigoAsign";

   public InscripcionForm()
   {
      Text = "Inscripcion";
      StartPosition = FormStartPosition.CenterParent;
      ClientSize = new Size(1070, 615);
      activo = gridDisp;

      Controls.Add(new Label { Text = "Estudiante", Left = 20, Top = 18, Width = 80 });
      cboEstudiante.SetBounds(105, 14, 380, 28);
      Controls.Add(cboEstudiante);
      Controls.Add(new Label { Text = "Periodo", Left = 510, Top = 18, Width = 60 });
      cboPeriodo.SetBounds(575, 14, 320, 28);
      cboPeriodo.DropDownWidth = 350;
      Controls.Add(cboPeriodo);

      Controls.Add(new Label { Text = "Grupos disponibles", Left = 20, Top = 50, Width = 300 });
      Controls.Add(gridDisp);
      var lblInscritos = new Label
      {
         Text = "Grupos inscritos",
         Left = 590,
         Top = 50,
         Width = 300
      };
      Controls.Add(lblInscritos);
      Controls.Add(gridIns);
      Controls.Add(lblTotales);

      var btnIns = new Button { Text = "Inscribir >", Left = 490, Top = 150, Width = 90, Height = 36 };
      btnIns.Click += (_, _) => Inscribir();
      var btnQuitar = new Button { Text = "< Quitar", Left = 490, Top = 200, Width = 90, Height = 36 };
      btnQuitar.Click += (_, _) => Quitar();
      Controls.Add(btnIns);
      Controls.Add(btnQuitar);

      void AjustarLayout()
      {
         int margen = 20;
         int espacioCentral = 110;

         int anchoDisponible =
             ClientSize.Width - (margen * 2) - espacioCentral;

         int anchoIzquierdo = Math.Max(400,
             (int)(anchoDisponible * 0.53));

         int anchoDerecho = Math.Max(350,
             anchoDisponible - anchoIzquierdo);

         int posicionDerecha =
             margen + anchoIzquierdo + espacioCentral;

         lblInscritos.Left = posicionDerecha;

         gridDisp.Width = anchoIzquierdo;

         gridIns.Left = posicionDerecha;
         gridIns.Width = anchoDerecho;

         btnIns.Left = gridDisp.Right + 10;
         btnQuitar.Left = gridDisp.Right + 10;

         lblTotales.Left = posicionDerecha;
         lblTotales.Width = anchoDerecho;

         gridHorario.Width = ClientSize.Width - margen * 2;
         lblCondensado.Width = gridHorario.Width;
      }

      Resize += (_, _) => AjustarLayout();
      AjustarLayout();

      Controls.Add(new Label { Text = "Horario del grupo seleccionado", Left = 20, Top = 365, Width = 300 });
      lblCondensado.Font = new Font(Font, FontStyle.Bold);
      Controls.Add(lblCondensado);
      Controls.Add(gridHorario);

      gridDisp.Enter += (_, _) => { activo = gridDisp; MostrarHorario(); };
      gridIns.Enter += (_, _) => { activo = gridIns; MostrarHorario(); };
      gridDisp.SelectionChanged += (_, _) => { if (activo == gridDisp) MostrarHorario(); };
      gridIns.SelectionChanged += (_, _) => { if (activo == gridIns) MostrarHorario(); };
      cboEstudiante.SelectedIndexChanged += (_, _) => Refrescar();
      cboPeriodo.SelectedIndexChanged += (_, _) => Refrescar();

      Load += (_, _) =>
      {
         LlenarCombo(cboEstudiante,
               "SELECT RTRIM(IdEstudiante) AS Id, " +
               "       RTRIM(IdEstudiante) + ' - ' + ISNULL(Nombre, '') + ' ' + ISNULL(Apellido, '') AS Texto " +
               "FROM estudiante ORDER BY Apellido, Nombre");
         LlenarCombo(cboPeriodo,
               "SELECT RTRIM(CodigoPeriodo) AS Id, " +
               "       RTRIM(CodigoPeriodo) + ISNULL(' - ' + descripcion, '') AS Texto " +
               "FROM periodo ORDER BY CodigoPeriodo DESC");   // latest period first = default
         cargando = false;
         Refrescar();
      };
   }

   private static DataGridView NuevoGrid(
       int left, int top, int width, int height) => new()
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

          AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
          AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells,

          DefaultCellStyle = new DataGridViewCellStyle
          {
             WrapMode = DataGridViewTriState.True
          },

          ColumnHeadersHeightSizeMode =
           DataGridViewColumnHeadersHeightSizeMode.AutoSize,

          BackgroundColor = Color.White,
          ScrollBars = ScrollBars.Both,
          AllowUserToResizeColumns = true,
          ShowCellToolTips = true
       };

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

   private (string est, string per)? Contexto()
   {
      if (cboEstudiante.SelectedValue is string e && cboPeriodo.SelectedValue is string p)
         return (e, p);
      return null;
   }

   private static DataTable Consultar(SqlConnection conn, string sql, (string est, string per) ctx)
   {
      using var cmd = new SqlCommand(sql, conn);
      cmd.Parameters.Add("@est", SqlDbType.Char, 8).Value = ctx.est;
      cmd.Parameters.Add("@per", SqlDbType.Char, 10).Value = ctx.per;
      using var da = new SqlDataAdapter(cmd);
      var dt = new DataTable();
      da.Fill(dt);
      return dt;
   }

   private void Refrescar()
   {
      if (cargando) return;
      var ctx = Contexto();
      if (ctx == null) return;

      try
      {
         using var conn = Db.Open();
         gridDisp.DataSource = Consultar(conn, SqlDisponibles, ctx.Value);
         var ins = Consultar(conn, SqlInscritos, ctx.Value);
         gridIns.DataSource = ins;

         object suma = ins.Compute("SUM(Creditos)", "");
         lblTotales.Text = $"Grupos inscritos: {ins.Rows.Count}    Creditos: {(suma == DBNull.Value ? 0 : suma)}";
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al cargar: " + ex.Message);
         return;
      }

      foreach (var g in new[] { gridDisp, gridIns })
      {
         g.Columns["Asignatura"]!.MinimumWidth = 80;
         g.Columns["Asignatura"]!.FillWeight = 90;

         g.Columns["Nombre"]!.MinimumWidth = 100;
         g.Columns["Nombre"]!.FillWeight = 250;

         g.Columns["Grupo"]!.MinimumWidth = 50;
         g.Columns["Grupo"]!.FillWeight = 55;

         g.Columns["Creditos"]!.HeaderText = "CR";
         g.Columns["Creditos"]!.MinimumWidth = 35;
         g.Columns["Creditos"]!.FillWeight = 35;

         g.Columns["Horario"]!.MinimumWidth = 85;
         g.Columns["Horario"]!.FillWeight = 120;

         if (g.Columns.Contains("Cupos"))
         {
            g.Columns["Cupos"]!.MinimumWidth = 50;
            g.Columns["Cupos"]!.FillWeight = 50;
         }
      }
      MostrarHorario();
   }

   private void MostrarHorario()
   {
      var ctx = Contexto();
      if (ctx == null || activo.SelectedRows.Count == 0)
      {
         gridHorario.DataSource = null;
         lblCondensado.Text = "";
         return;
      }

      var r = activo.SelectedRows[0];
      string asi = (string)r.Cells["Asignatura"].Value;
      string num = (string)r.Cells["Grupo"].Value;
      lblCondensado.Text = $"{asi} grupo {num}: {r.Cells["Horario"].Value}";

      try
      {
         using var conn = Db.Open();
         using var cmd = new SqlCommand(
             "SELECT d.Descripcion AS Dia, h.HoraInicio, h.HoraFin " +
             "FROM horariogrupo h JOIN diasemana d ON d.Dia = h.Dia " +
             "WHERE h.CodigoPeriodo=@per AND h.CodigoAsign=@asi AND h.NumGrupo=@num " +
             "ORDER BY h.Dia, h.HoraInicio", conn);
         cmd.Parameters.Add("@per", SqlDbType.Char, 10).Value = ctx.Value.per;
         cmd.Parameters.Add("@asi", SqlDbType.Char, 8).Value = asi;
         cmd.Parameters.Add("@num", SqlDbType.Char, 4).Value = num;
         using var da = new SqlDataAdapter(cmd);
         var dt = new DataTable();
         da.Fill(dt);
         gridHorario.DataSource = dt;
         gridHorario.Columns["HoraInicio"]!.DefaultCellStyle.Format = @"hh\:mm";
         gridHorario.Columns["HoraFin"]!.DefaultCellStyle.Format = @"hh\:mm";
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al cargar el horario: " + ex.Message);
      }
   }

   private void Inscribir()
   {
      var ctx = Contexto();
      if (ctx == null) { MessageBox.Show("Seleccione un estudiante y un periodo."); return; }
      if (gridDisp.SelectedRows.Count == 0) { MessageBox.Show("Seleccione un grupo disponible."); return; }

      var r = gridDisp.SelectedRows[0];
      string asi = (string)r.Cells["Asignatura"].Value;
      string num = (string)r.Cells["Grupo"].Value;
      var (est, per) = ctx.Value;

      try
      {
         using var conn = Db.Open();
         using var tx = conn.BeginTransaction();   // disposed without Commit = rollback

         SqlCommand Cmd(string sql)
         {
            var c = new SqlCommand(sql, conn, tx);
            c.Parameters.Add("@est", SqlDbType.Char, 8).Value = est;
            c.Parameters.Add("@per", SqlDbType.Char, 10).Value = per;
            c.Parameters.Add("@asi", SqlDbType.Char, 8).Value = asi;
            c.Parameters.Add("@num", SqlDbType.Char, 4).Value = num;
            return c;
         }

         // 1. Seats left (row locked so two users can't take the last seat)
         using (var cupo = Cmd(
             "SELECT g.CupoGrupo, " +
             "       (SELECT COUNT(*) FROM grupoinscrito x WHERE x.CodigoPeriodo = g.CodigoPeriodo " +
             "          AND x.CodigoAsign = g.CodigoAsign AND x.NumGrupo = g.NumGrupo) " +
             "FROM grupo g WITH (UPDLOCK, HOLDLOCK) " +
             "WHERE g.CodigoPeriodo=@per AND g.CodigoAsign=@asi AND g.NumGrupo=@num"))
         using (var rd = cupo.ExecuteReader())
         {
            if (!rd.Read()) { MessageBox.Show("El grupo ya no existe."); return; }
            if (!rd.IsDBNull(0) && rd.GetInt32(1) >= rd.GetInt32(0))
            {
               MessageBox.Show("El grupo no tiene cupo disponible.");
               return;
            }
         }

         // 2. Schedule conflict with groups the student already has in this period
         using (var chk = Cmd(
             "SELECT COUNT(*) FROM horariogrupo n " +
             "JOIN grupoinscrito gi ON gi.CodigoPeriodo = @per AND gi.IdEstudiante = @est " +
             "JOIN horariogrupo e ON e.CodigoPeriodo = gi.CodigoPeriodo AND e.CodigoAsign = gi.CodigoAsign " +
             "                   AND e.NumGrupo = gi.NumGrupo AND e.Dia = n.Dia " +
             "                   AND e.HoraInicio < n.HoraFin AND e.HoraFin > n.HoraInicio " +
             "WHERE n.CodigoPeriodo=@per AND n.CodigoAsign=@asi AND n.NumGrupo=@num"))
         {
            if ((int)chk.ExecuteScalar()! > 0)
            {
               MessageBox.Show("Conflicto de horario con un grupo ya inscrito.");
               return;
            }
         }

         // 3. Create the student's enrollment for the period if it doesn't exist yet
         using (var insc = Cmd(
             "IF NOT EXISTS (SELECT 1 FROM inscripcion WHERE CodigoPeriodo=@per AND IdEstudiante=@est) " +
             "INSERT INTO inscripcion (CodigoPeriodo, IdEstudiante, FechaInscripcion) " +
             "VALUES (@per, @est, CAST(GETDATE() AS date))"))
            insc.ExecuteNonQuery();

         // 4. Enroll the group
         using (var ins = Cmd(
             "INSERT INTO grupoinscrito (CodigoPeriodo, IdEstudiante, CodigoAsign, NumGrupo) " +
             "VALUES (@per, @est, @asi, @num)"))
            ins.ExecuteNonQuery();

         tx.Commit();
      }
      catch (SqlException ex) when (ex.Number is 2627 or 2601)
      {
         MessageBox.Show("El estudiante ya esta inscrito en ese grupo.");
         return;
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al inscribir: " + ex.Message);
         return;
      }

      Refrescar();
   }


   private void Quitar()
   {
      var ctx = Contexto();

      if (ctx == null)
      {
         MessageBox.Show("Seleccione un estudiante y un período.");
         return;
      }

      if (gridIns.SelectedRows.Count == 0)
      {
         MessageBox.Show("Seleccione un grupo inscrito.");
         return;
      }

      var r = gridIns.SelectedRows[0];

      string asi = (string)r.Cells["Asignatura"].Value;
      string num = (string)r.Cells["Grupo"].Value;

      if (MessageBox.Show(
          $"¿Quitar {asi} grupo {num}?",
          "Confirmar",
          MessageBoxButtons.YesNo) != DialogResult.Yes)
         return;

      try
      {
         using var conn = Db.Open();
         using var tx = conn.BeginTransaction();

         // 1. Remove the selected group
         using var cmd = new SqlCommand(
             @"DELETE FROM dbo.grupoinscrito
                 WHERE CodigoPeriodo = @per
                   AND IdEstudiante = @est
                   AND CodigoAsign = @asi
                   AND NumGrupo = @num", conn, tx);

         cmd.Parameters.Add("@per", SqlDbType.Char, 10)
             .Value = ctx.Value.per;

         cmd.Parameters.Add("@est", SqlDbType.Char, 8)
             .Value = ctx.Value.est;

         cmd.Parameters.Add("@asi", SqlDbType.Char, 8)
             .Value = asi;

         cmd.Parameters.Add("@num", SqlDbType.Char, 4)
             .Value = num;

         cmd.ExecuteNonQuery();
         using var cleanup = new SqlCommand(
             @"DELETE FROM dbo.inscripcion
                 WHERE CodigoPeriodo = @per
                   AND IdEstudiante = @est
                   AND NOT EXISTS (
                       SELECT 1
                       FROM dbo.grupoinscrito
                       WHERE CodigoPeriodo = @per
                         AND IdEstudiante = @est
                   )", conn, tx);

         cleanup.Parameters.Add("@per", SqlDbType.Char, 10)
             .Value = ctx.Value.per;

         cleanup.Parameters.Add("@est", SqlDbType.Char, 8)
             .Value = ctx.Value.est;

         cleanup.ExecuteNonQuery();
         tx.Commit();
      }
      catch (Exception ex)
      {
         MessageBox.Show("Error al quitar: " + ex.Message);
         return;
      }

      Refrescar();
   }
}
