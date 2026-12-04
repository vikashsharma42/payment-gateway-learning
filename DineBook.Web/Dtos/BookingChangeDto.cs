using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Dtos
{
    // The edit form on the booking page: party size and special requests. The signed-in account owns the booking.
    public class BookingChangeDto
    {
        [Range(1, 10, ErrorMessage = "Please choose between 1 and 10 guests.")]
        public int Guests { get; set; } = 2;

        [StringLength(200, ErrorMessage = "Special requests can be at most 200 characters.")]
        public string SpecialRequests { get; set; }
    }
}
