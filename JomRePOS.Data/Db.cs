using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Configuration;
using System.Data.SqlClient;


namespace JomRePOS.Data
{
    public static class Db
    {
        public static string ConnectionString
        {
            get { return ConfigurationManager.ConnectionStrings["JomRePOS"].ConnectionString; }
        }
        
        public static SqlConnection Open()
        {
            var c = new SqlConnection(ConnectionString);    
            c.Open();
            return c;
        }
    }
}
