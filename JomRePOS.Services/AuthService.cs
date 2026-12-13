using JomRePOS.Data;
using JomRePOS.Domain;

namespace JomRePOS.Services
{
    public sealed class AuthService
    {
        private readonly UserRepository _users = new UserRepository();

        // Returns the logged-in user, or null if the credentials are wrong.
        public User Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                return null;

            return _users.Login(username.Trim(), password);
        }
    }
}