using Microsoft.Data.SqlClient;

namespace AcademicaApp;

public static class Db
{
   private const string ConnectionStringDB = "Server=INU;Database=academico;Integrated security=true;Encrypt=true;TrustServerCertificate=true;";

   public static SqlConnection Open()
   {
      var conn = new SqlConnection(ConnectionStringDB);
      conn.Open();

      return conn;
   }
}
