using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TeamDesk.Application.Common.Exceptions;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Domain.Entities;

namespace TeamDesk.Application.Categories;

/// <summary>
/// Categories are never deleted, only deactivated: old tickets still point at them.
/// </summary>
public class CategoryService(IAppDbContext db, IValidator<SaveCategoryRequest> validator) : ICategoryService
{
    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken)
    {
        var categories = db.Categories.AsNoTracking();
        if (!includeInactive)
        {
            categories = categories.Where(c => c.IsActive);
        }

        return await categories
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.IsActive, c.DefaultTeamId,
                c.DefaultTeam != null ? c.DefaultTeam.Name : null))
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoryDto> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await db.Categories.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new CategoryDto(c.Id, c.Name, c.IsActive, c.DefaultTeamId,
                c.DefaultTeam != null ? c.DefaultTeam.Name : null))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException("Category not found.");
    }

    public async Task<CategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);
        await EnsureValidAsync(request, null, cancellationToken);

        var category = new Category
        {
            Name = request.Name.Trim(),
            DefaultTeamId = request.DefaultTeamId,
            IsActive = request.IsActive
        };
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(category.Id, cancellationToken);
    }

    public async Task<CategoryDto> UpdateAsync(int id, SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var category = await db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken)
            ?? throw new NotFoundException("Category not found.");
        await EnsureValidAsync(request, id, cancellationToken);

        category.Name = request.Name.Trim();
        category.DefaultTeamId = request.DefaultTeamId;
        category.IsActive = request.IsActive;
        await db.SaveChangesAsync(cancellationToken);

        return await GetByIdAsync(id, cancellationToken);
    }

    private async Task EnsureValidAsync(SaveCategoryRequest request, int? exceptId, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim().ToLower();
        if (await db.Categories.AnyAsync(c => c.Name.ToLower() == name && c.Id != exceptId, cancellationToken))
        {
            throw new ConflictException("A category with this name already exists.");
        }

        if (request.DefaultTeamId is not null &&
            !await db.Teams.AnyAsync(t => t.Id == request.DefaultTeamId, cancellationToken))
        {
            throw new NotFoundException("Team not found.");
        }
    }
}
