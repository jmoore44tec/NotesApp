using System.ComponentModel.DataAnnotations;

namespace NotesApp.API.Models.DataTransferObjects
{
    public class Notes
    {
        // REGEX and size limitations added to improve security, input validations, and data integrity
        public Guid Id { get; set; }

        [Required(ErrorMessage = "title is required")]
        [StringLength(200, ErrorMessage = "title cannot exceed 200 characters")]
        public string Title { get; set; }

        [StringLength(10000, ErrorMessage = "description cannot exceed 10000 characters")]
        public string Description { get; set; }

        [RegularExpression(@"^#([A-Fa-f0-9]{6}|[A-Fa-f0-9]{3})$", ErrorMessage = "color must be a valid hex color")]
        public string ColorHex { get; set; } = "#ffffff";

        public DateTime DateCreated { get; set; }

    }
}