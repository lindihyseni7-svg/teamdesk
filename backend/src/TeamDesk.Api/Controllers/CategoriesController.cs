using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TeamDesk.Api.Authorization;
using TeamDesk.Application.Categories;
using TeamDesk.Application.Common.Interfaces;
using TeamDesk.Application.Common.Security;

namespace TeamDesk.Api.Controllers;

[ApiController]
[Route("api/categories")]
public class CategoriesController(ICategoryService categories, ICurrentUser currentUser) : ControllerBase
{
    /// <summary>Active categories for every signed-in user. Admins can also ask for inactive ones.</summary>
    [HttpGet]
    [Authorize]
    [ProducesResponseType<IReadOnlyList<CategoryDto>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] bool includeInactive, CancellationToken cancellationToken)
    {
        var canSeeInactive = includeInactive && RolePermissions.Has(currentUser.Role, Permissions.CategoriesManage);
        return Ok(await categories.GetAllAsync(canSeeInactive, cancellationToken));
    }

    [HttpGet("{id:int}")]
    [Authorize]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken) =>
        Ok(await categories.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [HasPermission(Permissions.CategoriesManage)]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(SaveCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await categories.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = category.Id }, category);
    }

    [HttpPut("{id:int}")]
    [HasPermission(Permissions.CategoriesManage)]
    [ProducesResponseType<CategoryDto>(StatusCodes.Status200OK)]
    public async Task<IActionResult> Update(int id, SaveCategoryRequest request, CancellationToken cancellationToken) =>
        Ok(await categories.UpdateAsync(id, request, cancellationToken));
}
