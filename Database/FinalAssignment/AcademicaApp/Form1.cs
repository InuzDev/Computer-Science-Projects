using Microsoft.Data.SqlClient;

namespace AcademicaApp;

public partial class Form1 : Form
{
   public Form1()
   {
      InitializeComponent();
      Load += Form1_Load;
   }

   private void Form1_Load(Object? sender, EventArgs err)
   {
      try
      {
         using var conn = Db.Open();
         using var cmd = new SqlCommand("SELECT COUNT(*) FROM estudiante", conn);

         int total = (int)cmd.ExecuteScalar()!;
         MessageBox.Show($"Connected. Students: {total}");
      }
      catch (Exception ex)
      {
         MessageBox.Show("Connection failed: " + ex.Message);
      }
   }
}
