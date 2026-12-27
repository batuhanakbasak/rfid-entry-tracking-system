namespace RfidEntryTracking.Auth
{
    public enum ChangePasswordResult
    {
        Success,
        EmptyInput,
        Mismatch,
        TooShort,
        TooLong,
        SameAsCurrent,
        WrongCurrent,
        AccountUnavailable,
        ChangedMeanwhile,
        DatabaseUnavailable
    }

    public static class ChangePasswordMessages
    {
        public static string For(ChangePasswordResult result)
        {
            switch (result)
            {
                case ChangePasswordResult.Success: return "Your password was changed.";
                case ChangePasswordResult.EmptyInput: return "Fill in all three fields.";
                case ChangePasswordResult.Mismatch: return "The new password and its confirmation do not match.";
                case ChangePasswordResult.TooShort: return "The new password must be at least " + AuthService.MinPasswordLength + " characters.";
                case ChangePasswordResult.TooLong: return "The new password can be at most " + AuthService.MaxPasswordLength + " characters.";
                case ChangePasswordResult.SameAsCurrent: return "The new password must be different from the current one.";
                case ChangePasswordResult.WrongCurrent: return "The current password is not correct.";
                case ChangePasswordResult.AccountUnavailable: return "This account is not available. Sign in again.";
                case ChangePasswordResult.ChangedMeanwhile: return "The password was changed elsewhere in the meantime. Try again.";
                default: return "The database is not reachable. The password was not changed.";
            }
        }
    }
}
