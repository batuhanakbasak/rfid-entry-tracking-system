namespace RfidEntryTracking.Data
{
    public class Office
    {
        public int OfficeId { get; set; }
        public string Name { get; set; }
        public string Status { get; set; }

        public bool IsActive
        {
            get { return Status == OfficeRepository.StatusActive; }
        }
    }
}
