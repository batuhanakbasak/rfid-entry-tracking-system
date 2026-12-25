namespace RfidEntryTracking.Auth
{
    public class LoginResult
    {
        private LoginResult(AuthSession session, LoginError error)
        {
            Session = session;
            Error = error;
        }

        public AuthSession Session { get; private set; }
        public LoginError Error { get; private set; }
        public bool Succeeded
        {
            get { return Session != null; }
        }

        public static LoginResult Success(AuthSession session)
        {
            return new LoginResult(session, LoginError.None);
        }

        public static LoginResult Failure(LoginError error)
        {
            return new LoginResult(null, error);
        }
    }
}
