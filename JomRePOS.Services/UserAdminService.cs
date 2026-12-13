using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text.RegularExpressions;
using JomRePOS.Data;
using JomRePOS.Domain;

namespace JomRePOS.Services
{
    public sealed class UserAdminService
    {
        private readonly UserRepository _repo = new UserRepository();
        private readonly User _user;

        public UserAdminService(User user)
        {
            _user = user;
        }

        public List<UserAccount> GetUsers() { RequireAdmin(); return _repo.GetAll(); }
        public List<Role> GetRoles() { RequireAdmin(); return _repo.GetRoles(); }

        public int Create(string username, string fullName, int roleId, string password)
        {
            RequireAdmin();
            username = (username ?? "").Trim();
            fullName = (fullName ?? "").Trim();
            ValidateUsername(username);
            ValidateFullName(fullName);
            ValidatePassword(password);
            EnsureRoleExists(roleId);

            var salt = PasswordHasher.NewSalt();
            var hash = PasswordHasher.Hash(salt, password);

            try
            {
                return _repo.Create(username, fullName, roleId, hash, salt);
            }
            catch (SqlException ex) when (ex.Number == 2627 || ex.Number == 2601)
            {
                throw new InvalidOperationException("That username is already taken.");
            }
        }

        public void Update(int userId, string fullName, int roleId, bool isActive)
        {
            RequireAdmin();
            fullName = (fullName ?? "").Trim();
            ValidateFullName(fullName);
            EnsureRoleExists(roleId);

            var target = _repo.GetById(userId);
            if (target == null)
                throw new InvalidOperationException("That user no longer exists.");

            if (userId == _user.Id && !isActive)
                throw new InvalidOperationException("You cannot deactivate your own account.");

            // Never leave the system without an active administrator.
            var wasActiveAdmin = target.IsActive && target.RoleId == (int)UserRole.Admin;
            var staysActiveAdmin = isActive && roleId == (int)UserRole.Admin;
            if (wasActiveAdmin && !staysActiveAdmin && _repo.CountOtherActiveAdmins(userId) == 0)
                throw new InvalidOperationException("At least one active administrator is required.");

            _repo.Update(userId, fullName, roleId, isActive);
        }

        public void ResetPassword(int userId, string newPassword)
        {
            RequireAdmin();
            ValidatePassword(newPassword);

            if (_repo.GetById(userId) == null)
                throw new InvalidOperationException("That user no longer exists.");

            var salt = PasswordHasher.NewSalt();
            _repo.SetPassword(userId, PasswordHasher.Hash(salt, newPassword), salt);
        }

        private void RequireAdmin()
        {
            if (_user == null || _user.Role != UserRole.Admin)
                throw new UnauthorizedAccessException("Only administrators can manage users.");
        }

        private void EnsureRoleExists(int roleId)
        {
            if (!_repo.GetRoles().Any(r => r.Id == roleId))
                throw new InvalidOperationException("Choose a role.");
        }

        private static void ValidateUsername(string username)
        {
            if (!Regex.IsMatch(username, @"^[A-Za-z0-9._-]{3,50}$"))
                throw new InvalidOperationException("Username must be 3 to 50 characters: letters, numbers, dot, dash or underscore.");
        }

        private static void ValidateFullName(string fullName)
        {
            if (fullName.Length == 0)
                throw new InvalidOperationException("Full name is required.");
            if (fullName.Length > 100)
                throw new InvalidOperationException("Full name can be at most 100 characters.");
        }

        private static void ValidatePassword(string password)
        {
            if (string.IsNullOrEmpty(password) || password.Length < 8)
                throw new InvalidOperationException("Password must be at least 8 characters.");
            if (password.Length > 100)
                throw new InvalidOperationException("Password can be at most 100 characters.");
            if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
                throw new InvalidOperationException("Password must contain at least one letter and one number.");
        }
    }
}