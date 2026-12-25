using System;
using System.Data.SqlClient;
using RfidEntryTracking.Data;

namespace RfidEntryTracking.Services
{
    public enum CardVerification { Known, Unknown, Inactive, Error }

    // Card recognition only. Writing entry/exit rows is a separate step (not done here).
    public class CardService
    {
        private readonly CardRepository _repository;

        public CardService() : this(new CardRepository()) { }

        public CardService(CardRepository repository)
        {
            _repository = repository;
        }

        public CardVerification Verify(string uid)
        {
            string ignored;
            return Verify(uid, out ignored);
        }

        // staffName is set whenever the card exists (even if inactive).
        public CardVerification Verify(string uid, out string staffName)
        {
            staffName = null;
            try
            {
                switch (_repository.Find(uid, out staffName))
                {
                    case CardLookup.Active: return CardVerification.Known;
                    case CardLookup.Inactive: return CardVerification.Inactive;
                    default: return CardVerification.Unknown;
                }
            }
            catch (Exception ex) when (ex is SqlException || ex is InvalidOperationException)
            {
                return CardVerification.Error;
            }
        }

        // Inactive card or DB failure: no success message goes to the device.
        public static string CommandFor(CardVerification result)
        {
            switch (result)
            {
                case CardVerification.Known: return SerialMessageParser.Known;
                case CardVerification.Unknown: return SerialMessageParser.UnknownCard;
                default: return null;
            }
        }
    }
}
