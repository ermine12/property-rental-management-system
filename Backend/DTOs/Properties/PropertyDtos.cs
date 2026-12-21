using System.ComponentModel.DataAnnotations;

namespace Dwelio.API.DTOs.Properties;

public record PropertyRequestDto(
    [Required, StringLength(120)] string PropertyName,
    [Required, StringLength(80)] string City,
    [Required, StringLength(80)] string SubCity,
    [Required, StringLength(250)] string Address);

public record PropertyStatusDto([Required] bool? IsActive);

public record PropertyDto(int PropertyId, string PropertyName, string City, string SubCity,
    string Address, bool IsActive);
