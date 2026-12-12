using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportTicket.Api.Extensions;
using SupportTicket.Api.Requests;
using SupportTicket.Api.Responses;
using SupportTicket.Application.Defaults;
using SupportTicket.Application.Services;

namespace SupportTicket.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CategoryController(CategoryService categoryService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryResponse>>> GetAllAsync(
        [FromQuery] CategoryListingRequest request)
    {
        var categories = await categoryService.GetAllAsync(request.ToQuery());
        return Ok(categories.Select(category => category.ToResponse()));
    }

    [HttpGet("{categoryId:int}")]
    public async Task<ActionResult<CategoryResponse>> GetAsync(int categoryId)
    {
        var category = await categoryService.GetAsync(new(categoryId, null));
        return category is null ? NotFound() : Ok(category.ToResponse());
    }

    [HttpGet("{name}")]
    public async Task<ActionResult<CategoryResponse>> GetAsync(string name)
    {
        var category = await categoryService.GetAsync(new(null, name));
        return category is null ? NotFound() : Ok(category.ToResponse());
    }

    [HttpPost]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<IActionResult> CreateAsync([FromBody] CreateCategoryRequest request)
    {
        await categoryService.CreateAsync(new(request.Name, request.Description));
        return Created();
    }

    [HttpDelete("{categoryId:int}")]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<IActionResult> DeleteAsync(int categoryId)
    {
        await categoryService.DeleteAsync(new(categoryId));
        return NoContent();
    }

    [HttpPut("{categoryId:int}")]
    [Authorize(Roles = Roles.Adminstrator)]
    public async Task<IActionResult> UpdateAsync(int categoryId, [FromBody] UpdateCategoryRequest request)
    {
        await categoryService.UpdateAsync(new(categoryId, request.Name, request.Description));
        return NoContent();
    }
}
