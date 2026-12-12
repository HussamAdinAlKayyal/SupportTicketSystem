using System.ComponentModel.DataAnnotations;
using System.Text;

namespace SupportTicket.Infrastructure.Options;

public class JwtDetails
{
    public const string SectionName = "Jwt";
    [Required]
    public string Issuer { get; set; } = null!;
    [Required]
    public string Audience { get; set; } = null!;
    [Required, Range(15, double.MaxValue)]
    public double ExpiresInMinutes { get; set; }
    [Required, StringLength(128, MinimumLength = 32, ErrorMessage = "Key's length must be between 32 and 128 characters.")]
    public string Key { get; set; } = null!;
    public byte[] SigningKey => Encoding.UTF8.GetBytes(Key);
}
