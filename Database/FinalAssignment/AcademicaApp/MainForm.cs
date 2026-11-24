namespace AcademicaApp;

public class MainForm : Form
{
   public MainForm()
   {
      Text = "Academico";
      StartPosition = FormStartPosition.CenterScreen;
      ClientSize = new Size(320, 330);

      var items = new (string Text, Func<Form> Create)[]
      {
          ("Estudiantes",          () => new EstudianteForm()),
          ("Asignaturas",         () => new AsignaturaForm()),
          ("Horario de grupos",    () => new HorarioGrupoForm()),
          ("Inscripcion",          () => new InscripcionForm()),
          ("Horario cuadriculado", () => new HorarioGridForm()),
          ("Informe",              () => new InformeForm()),
      };

      int Y_Margin = 15;
      foreach (var (text, create) in items)
      {
         var btn = new Button { Text = text, Left = 20, Top = Y_Margin, Width = 200, Height = 40 };
         btn.Click += (_, _) => create().ShowDialog(this);
         Controls.Add(btn);

         Y_Margin += 50;
      }
   }
}
