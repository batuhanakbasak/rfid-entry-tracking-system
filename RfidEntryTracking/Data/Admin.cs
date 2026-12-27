namespace RfidEntryTracking.Data
{
    public class Admin
    {
        public int AdminId { get; set; }
        public string Username { get; set; }
        public byte[] PasswordHash { get; set; }
        public byte[] PasswordSalt { get; set; }
        public string PasswordAlgorithm { get; set; }
        public int PasswordWorkFactor { get; set; }
        public string Status { get; set; }

        public bool IsActive
        {
            get { return Status == RecordStatus.Active; }
        }
    }
}
