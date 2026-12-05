using System;
using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Dtos
{
    // The booking form and the date picker: day, party size, chosen time and special requests
    public class BookingDto
    {
        // Day to show slots for. Set by the date picker (query string) and kept by the form (hidden field)
        public DateOnly? Date { get; set; }

        // Upper limit of the party sizes the restaurant takes. Parties above the online limit need the restaurant's confirmation.
        [Range(1, int.MaxValue, ErrorMessage = "Please choose at least 1 guest.")]
        public int Guests { get; set; } = 2;

        // Chosen slot. Posted as "yyyy-MM-ddTHH:mm:ss" from the time buttons.
        [Required(ErrorMessage = "Please choose a time.")]
        public DateTime StartsAt { get; set; }

        [StringLength(200)]
        [Display(Name = "Special requests (optional)")]
        public string SpecialRequests { get; set; } = string.Empty;
    }
}
