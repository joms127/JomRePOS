using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using JomRePOS.Domain;

namespace JomRePOS.Data
{
    public sealed class UserRepository
    {
        // Returns the user if the credentials are valid and active, otherwise null.
        public User Login(string username, string password)
        {
            using (var c = Db.Open())
            {
                User user;

                using (var cmd = new SqlCommand("dbo.usp_Login", c))
                {
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.AddWithValue("@Username", username);

                    using (var r = cmd.ExecuteReader())
                    {
                        if (!r.Read()) return null;
                        if (!(bool)r["IsActive"]) return null;
                        if (!PasswordHasher.Verify((string)r["Salt"], password, (string)r["PasswordHash"]))
                            return null;

                        user = new User
                        {
                            Id = (int)r["UserId"],
                            Username = (string)r["Username"],
                            FullName = (string)r["FullName"],
                            Role = (UserRole)(int)r["RoleId"],
                            RoleName = (string)r["RoleName"],
                            IsActive = true
                        };
                    }
                }

                using (var touch = new SqlCommand("dbo.usp_User_TouchLogin", c))
                {
                    touch.CommandType = CommandType.StoredProcedure;
                    touch.Parameters.AddWithValue("@UserId", user.Id);
                    touch.ExecuteNonQuery();
                }

                return user;
            }
        }

        private const string AccountSql = @"SELECT u.UserId, u.Username, u.FullName, u.RoleId, r.RoleName,
                                                   u.IsActive, u.CreatedAt, u.LastLoginAt
                                            FROM dbo.Users u
                                            JOIN dbo.Roles r ON r.RoleId = u.RoleId";

        public List<UserAccount> GetAll()
        {
            var list = new List<UserAccount>();
            using (var c = Db.Open())
            using (var cmd = new SqlCommand(AccountSql + " ORDER BY u.Username;", c))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read()) list.Add(ReadAccount(r));
            }
            return list;
        }

        public UserAccount GetById(int userId)
        {
            using (var c = Db.Open())
            using (var cmd = new SqlCommand(AccountSql + " WHERE u.UserId = @Id;", c))
            {
                cmd.Parameters.AddWithValue("@Id", userId);
                using (var r = cmd.ExecuteReader())
                    return r.Read() ? ReadAccount(r) : null;
            }
        }

        public List<Role> GetRoles()
        {
            var list = new List<Role>();
            using (var c = Db.Open())
            using (var cmd = new SqlCommand("SELECT RoleId, RoleName FROM dbo.Roles ORDER BY RoleId;", c))
            using (var r = cmd.ExecuteReader())
            {
                while (r.Read())
                    list.Add(new Role { Id = (int)r["RoleId"], Name = (string)r["RoleName"] });
            }
            return list;
        }

        // The service hashes the password first; the repository only stores the result.
        public int Create(string username, string fullName, int roleId, string passwordHash, string salt)
        {
            const string sql = @"INSERT dbo.Users (Username, PasswordHash, Salt, FullName, RoleId)
                                 VALUES (@Username, @Hash, @Salt, @FullName, @RoleId);
                                 SELECT CAST(SCOPE_IDENTITY() AS INT);";
            using (var c = Db.Open())
            using (var cmd = new SqlCommand(sql, c))
            {
                cmd.Parameters.AddWithValue("@Username", username);
                cmd.Parameters.AddWithValue("@Hash", passwordHash);
                cmd.Parameters.AddWithValue("@Salt", salt);
                cmd.Parameters.AddWithValue("@FullName", fullName);
                cmd.Parameters.AddWithValue("@RoleId", roleId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        public void Update(int userId, string fullName, int roleId, bool isActive)
        {
            const string sql = @"UPDATE dbo.Users
                                 SET FullName = @FullName, RoleId = @RoleId, IsActive = @IsActive
                                 WHERE UserId = @UserId;";
            using (var c = Db.Open())
            using (var cmd = new SqlCommand(sql, c))
            {
                cmd.Parameters.AddWithValue("@FullName", fullName);
                cmd.Parameters.AddWithValue("@RoleId", roleId);
                cmd.Parameters.AddWithValue("@IsActive", isActive);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.ExecuteNonQuery();
            }
        }

        public void SetPassword(int userId, string passwordHash, string salt)
        {
            const string sql = "UPDATE dbo.Users SET PasswordHash = @Hash, Salt = @Salt WHERE UserId = @UserId;";
            using (var c = Db.Open())
            using (var cmd = new SqlCommand(sql, c))
            {
                cmd.Parameters.AddWithValue("@Hash", passwordHash);
                cmd.Parameters.AddWithValue("@Salt", salt);
                cmd.Parameters.AddWithValue("@UserId", userId);
                cmd.ExecuteNonQuery();
            }
        }

        public int CountOtherActiveAdmins(int userId)
        {
            const string sql = @"SELECT COUNT(*) FROM dbo.Users u
                                 JOIN dbo.Roles r ON r.RoleId = u.RoleId
                                 WHERE r.RoleName = N'Admin' AND u.IsActive = 1 AND u.UserId <> @UserId;";
            using (var c = Db.Open())
            using (var cmd = new SqlCommand(sql, c))
            {
                cmd.Parameters.AddWithValue("@UserId", userId);
                return Convert.ToInt32(cmd.ExecuteScalar());
            }
        }

        private static UserAccount ReadAccount(SqlDataReader r)
        {
            return new UserAccount
            {
                Id = (int)r["UserId"],
                Username = (string)r["Username"],
                FullName = (string)r["FullName"],
                RoleId = (int)r["RoleId"],
                RoleName = (string)r["RoleName"],
                IsActive = (bool)r["IsActive"],
                CreatedAt = (DateTime)r["CreatedAt"],
                LastLoginAt = r["LastLoginAt"] as DateTime?
            };
        }
    }
}