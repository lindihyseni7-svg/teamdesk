namespace TeamDesk.Application.Categories;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryDto>> GetAllAsync(bool includeInactive, CancellationToken cancellationToken);
    Task<CategoryDto> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<CategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken cancellationToken);
    Task<CategoryDto> UpdateAsync(int id, SaveCategoryRequest request, CancellationToken cancellationToken);
}
