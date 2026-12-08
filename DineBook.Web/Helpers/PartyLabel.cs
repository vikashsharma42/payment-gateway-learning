namespace DineBook.Web.Helpers
{
    // Display name for a party size, shown next to the guest count: 1 Solo, 2 Duo, 3 Trio, 4 Quad, 5 to 9 Group, 10 and up Family.
    // Display only. The label is never stored, and the rules (who is Standard or FamilyParty) come from the Domain.
    public static class PartyLabel
    {
        public static string For(int guests) => guests switch
        {
            1 => "Solo",
            2 => "Duo",
            3 => "Trio",
            4 => "Quad",
            >= 5 and <= 9 => "Group",
            >= 10 => "Family",
            _ => string.Empty
        };
    }
}
