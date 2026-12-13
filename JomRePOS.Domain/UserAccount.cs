using System;

namespace JomRePOS.Domain
{
    public sealed class Role
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    // A user as shown in the administration list (never carries the password hash).
    public sealed class UserAccount
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
    }
}