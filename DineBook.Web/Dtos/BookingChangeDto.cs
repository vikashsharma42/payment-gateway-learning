using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Dtos
{
    // The edit form on the booking page: party size and special requests. The signed-in account owns the booking.
    public class BookingChangeDto
    {
        // The upper limit is the location's online party size, checked by the booking service
        [Range(1, int.MaxValue, ErrorMessage = "Please choose at least 1 guest.")]
        public int Guests { get; set; } = 2;

        [StringLength(200, ErrorMessage = "Special requests can be at most 200 characters.")]
        public string SpecialRequests { get; set; }
    }
}
