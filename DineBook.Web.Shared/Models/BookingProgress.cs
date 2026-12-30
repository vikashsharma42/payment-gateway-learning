namespace DineBook.Web.Models
{
    // The booking progress strip: the current step (1 Time, 2 Review and pay). 3 or more means all steps are done.
    public sealed record BookingProgress(int Current)
    {
        // Done when the step is before the current one, current when it is the step, otherwise upcoming
        public string TimeTone => 1 < Current ? "success" : 1 == Current ? "primary" : "light";

        public string ReviewTone => 2 < Current ? "success" : 2 == Current ? "primary" : "light";
    }
}
