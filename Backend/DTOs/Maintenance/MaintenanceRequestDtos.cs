using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Dwelio.API.DTOs.Maintenance;

public record CreateMaintenanceRequestDto(
    [Required, StringLength(150)] string Title,
    [Required, StringLength(1000)] string Description,
    [Required, RegularExpression("Low|Medium|High")] string Priority,
    [Range(1, int.MaxValue)] int? LeaseId = null);

public class UpdateMaintenanceStatusDto
{
    public const string AllowedStatuses = "Open|In Progress|Resolved";
    private string? _ownerNotes;

    [Required, RegularExpression(AllowedStatuses)]
    public string Status { get; init; } = string.Empty;

    [StringLength(500)]
    public string? OwnerNotes
    {
        get => _ownerNotes;
        init
        {
            _ownerNotes = value;
            HasOwnerNotes = true;
        }
    }

    [JsonIgnore]
    public bool HasOwnerNotes { get; private set; }
}

public record MaintenanceRequestDto(int RequestId, int LeaseId, int UnitId, string UnitNumber,
    int PropertyId, string PropertyName, int TenantId, string TenantName, string Title,
    string Description, string Priority, string Status, string? OwnerNotes, DateTime SubmittedAt,
    DateTime? UpdatedAt, DateTime? ResolvedAt);
