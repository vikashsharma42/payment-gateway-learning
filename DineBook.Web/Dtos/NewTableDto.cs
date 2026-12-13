using System.ComponentModel.DataAnnotations;

namespace DineBook.Web.Dtos
{
    // Add-table form on the restaurant admin page
    public class NewTableDto
    {
        [Required(ErrorMessage = "Table label is required.")]
        [StringLength(20)]
        [Display(Name = "Table label")]
        public string TableLabel { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Seats must be at least 1.")]
        [Display(Name = "Seats")]
        public int TableCapacity { get; set; } = 2;
    }
}
