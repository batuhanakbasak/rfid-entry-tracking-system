namespace RfidEntryTracking.Auth
{
    public class AuthSession
    {
        public AuthSession(int accountId, string username, UserRole role)
        {
            AccountId = accountId;
            Username = username;
            Role = role;
        }

        public int AccountId { get; private set; }
        public string Username { get; private set; }
        public UserRole Role { get; private set; }
    }
}
