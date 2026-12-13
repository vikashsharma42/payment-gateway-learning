namespace DineBook.Web.Helpers
{
    // Display name for a party size, shown next to the guest count. The bands come from the location's limits:
    // standard parties up to MaxGuestsPerBooking, family parties from FamilyPartyMinGuests, large parties in between.
    // Display only. The label is never stored, and the rules come from the Domain.
    public static class PartyLabel
    {
        public static string For(int guests, int familyPartyMinGuests, int maxGuestsPerBooking)
        {
            if (guests <= maxGuestsPerBooking)
            {
                return guests switch
                {
                    1 => "Solo",
                    2 => "Duo",
                    3 => "Trio",
                    4 => "Quad",
                    _ => "Group"
                };
            }

            return guests >= familyPartyMinGuests ? "Family" : "Large party";
        }
    }
}
