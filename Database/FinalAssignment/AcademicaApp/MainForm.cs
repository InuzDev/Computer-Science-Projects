namespace AcademicaApp;

public class MainForm : Form
{
   private readonly Panel pnlContenido = new Panel();
   private readonly Panel pnlSidebar = new Panel();

   private Form? activeForm;

   public MainForm()
   {
      Text = "Académico";
      StartPosition = FormStartPosition.CenterScreen;
      ClientSize = new Size(1280, 800);
      WindowState = FormWindowState.Maximized;
      Font = new Font("Segoe UI", 10);

      pnlSidebar.Dock = DockStyle.Left;
      pnlSidebar.Width = 230;
      pnlSidebar.BackColor = Color.FromArgb(23, 38, 59);

      pnlContenido.Dock = DockStyle.Fill;
      pnlContenido.BackColor = Color.White;

      Controls.Add(pnlContenido);
      Controls.Add(pnlSidebar);

      var items = new (string Text, Func<Form> Create)[]
      {
                  ("Estudiantes",          () => new EstudianteForm()),
                  ("Asignaturas",          () => new AsignaturaForm()),
                  ("Horario de grupos",    () => new HorarioGrupoForm()),
                  ("Inscripción",          () => new InscripcionForm()),
                  ("Horario cuadriculado", () => new HorarioGridForm()),
                  ("Informe",              () => new InformeForm()),
      };

      int Y_Margin = 20;

      foreach (var (text, create) in items)
      {
         var btn = new Button
         {
            Text = text,
            Left = 10,
            Top = Y_Margin,
            Width = 210,
            Height = 45,

            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(23, 38, 59),
            ForeColor = Color.White,
            TextAlign = ContentAlignment.MiddleLeft,
            Cursor = Cursors.Hand
         };

         btn.FlatAppearance.BorderSize = 0;
         btn.FlatAppearance.MouseOverBackColor =
             Color.FromArgb(48, 75, 112);

         btn.Click += (_, _) => OpenForm(create());

         pnlSidebar.Controls.Add(btn);

         Y_Margin += 50;
      }
   }

   private void OpenForm(Form form)
   {
      activeForm?.Dispose();
      activeForm = form;

      form.TopLevel = false;
      form.FormBorderStyle = FormBorderStyle.None;
      form.Dock = DockStyle.Fill;

      // Apply consistent table styling.
      UiTheme.Apply(form);

      pnlContenido.Controls.Add(form);

      form.BringToFront();
      form.Show();
   }
}
