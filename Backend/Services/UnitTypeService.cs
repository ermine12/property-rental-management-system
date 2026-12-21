using Dwelio.API.Data;
using Dwelio.API.DTOs.UnitTypes;
using Dwelio.API.Entities;
using Dwelio.API.Exceptions;
using Dwelio.API.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Dwelio.API.Services;

public class UnitTypeService : IUnitTypeService
{
    private readonly AppDbContext              _db;
    private readonly ILogger<UnitTypeService> _logger;

    public UnitTypeService(AppDbContext db, ILogger<UnitTypeService> logger)
    {
        _db     = db;
        _logger = logger;
    }

    // ── GET ALL ───────────────────────────────────────────────────────
    public async Task<IEnumerable<UnitTypeDto>> GetAllAsync(CancellationToken ct = default)
    {
        return await _db.UnitTypes
            .AsNoTracking()
            .OrderBy(u => u.TypeName)
            .Select(u => new UnitTypeDto
            {
                UnitTypeId  = u.UnitTypeId,
                TypeName    = u.TypeName,
                Description = u.Description,
                CreatedAt   = u.CreatedAt
            })
            .ToListAsync(ct);
    }

    // ── CREATE ────────────────────────────────────────────────────────
    public async Task<UnitTypeDto> CreateAsync(CreateUnitTypeRequestDto request, CancellationToken ct = default)
    {
        ValidateTypeName(request.TypeName);

        var nameNormalized = request.TypeName.Trim();

        var exists = await _db.UnitTypes
            .AnyAsync(u => u.TypeName.ToLower() == nameNormalized.ToLower(), ct);

        if (exists)
            throw new ConflictException($"Unit type '{nameNormalized}' already exists.");

        var unitType = new UnitType
        {
            TypeName    = nameNormalized,
            Description = request.Description?.Trim(),
            CreatedAt   = DateTime.UtcNow
        };

        _db.UnitTypes.Add(unitType);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Unit type created: {TypeName}", unitType.TypeName);

        return MapToDto(unitType);
    }

    // ── UPDATE ────────────────────────────────────────────────────────
    public async Task<UnitTypeDto> UpdateAsync(int id, UpdateUnitTypeRequestDto request, CancellationToken ct = default)
    {
        ValidateTypeName(request.TypeName);

        var unitType = await _db.UnitTypes.FindAsync(new object[] { id }, ct)
            ?? throw new NotFoundException("UnitType", id);

        var nameNormalized = request.TypeName.Trim();

        // Check for duplicate – exclude current record
        var duplicateExists = await _db.UnitTypes
            .AnyAsync(u => u.TypeName.ToLower() == nameNormalized.ToLower() && u.UnitTypeId != id, ct);

        if (duplicateExists)
            throw new ConflictException($"Unit type '{nameNormalized}' already exists.");

        unitType.TypeName    = nameNormalized;
        unitType.Description = request.Description?.Trim();

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Unit type updated: {UnitTypeId} → {TypeName}", id, unitType.TypeName);

        return MapToDto(unitType);
    }

    // ── DELETE ────────────────────────────────────────────────────────
    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var unitType = await _db.UnitTypes.FindAsync(new object[] { id }, ct)
            ?? throw new NotFoundException("UnitType", id);

        // Respect NoAction FK – do not delete if any RentalUnit references this type
        var isReferenced = await _db.RentalUnits
            .AnyAsync(u => u.UnitTypeId == id, ct);

        if (isReferenced)
            throw new ConflictException(
                "Cannot delete this unit type because one or more rental units are using it.");

        _db.UnitTypes.Remove(unitType);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Unit type deleted: {UnitTypeId}", id);
    }

    // ── HELPERS ───────────────────────────────────────────────────────
    private static void ValidateTypeName(string typeName)
    {
        if (string.IsNullOrWhiteSpace(typeName))
            throw new BadHttpRequestException("TypeName must not be empty or whitespace.");
    }

    private static UnitTypeDto MapToDto(UnitType u) => new()
    {
        UnitTypeId  = u.UnitTypeId,
        TypeName    = u.TypeName,
        Description = u.Description,
        CreatedAt   = u.CreatedAt
    };
}
