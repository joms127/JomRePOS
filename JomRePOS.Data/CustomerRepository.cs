using System.Collections.Generic;
using System.Data.SqlClient;
using JomRePOS.Domain;

namespace JomRePOS.Data
{
    public sealed class CustomerRepository
    {
        public List<Customer> GetAll()
        {
            var list = new List<Customer>();
            using (var c = Db.Open())
            using (var cmd = new SqlCommand("SELECT CustomerId, FullName, Phone, Email, Address FROM dbo.Customers ORDER BY FullName;", c))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    list.Add(new Customer
                    {
                        Id = (int)r["CustomerId"],
                        FullName = (string)r["FullName"],
                        Phone = r["Phone"] as string,
                        Email = r["Email"] as string,
                        Address = r["Address"] as string
                    });
            }
            return list;
        }
    }
}