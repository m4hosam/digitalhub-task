using Core.FilterParamsModels;
using Core.Models;
using Core.SharedModels.Response;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Services.Generic;

namespace WebApi.Controllers.GenericBase;

[ApiController]
[ProducesResponseType<ApiResponse<object>>(StatusCodes.Status400BadRequest)]
public abstract class GenericBaseController<TKey, TRead, TWrite, TService, TFilter>(TService service)
    : ControllerBase
    where TKey : notnull
    where TRead : class, IEntityModel<TKey>
    where TWrite : class
    where TFilter : BaseFilterParams
    where TService : IGenericService<TKey, TRead, TWrite, TFilter>
{
    protected TService Service { get; } = service;

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public virtual async Task<ActionResult<ApiResponse<PaginatedResult<TRead>>>> GetPageAsync(
        [FromQuery] TFilter filter, CancellationToken cancellationToken)
    {
        var result = await Service.GetPageAsync(filter, cancellationToken);
        return Ok(ApiResponse<PaginatedResult<TRead>>.Success(result));
    }

    [HttpGet("{id}")]
    [ActionName(nameof(GetByIdAsync))]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    public virtual async Task<ActionResult<ApiResponse<TRead>>> GetByIdAsync(
        [FromRoute] TKey id, CancellationToken cancellationToken)
    {
        var result = await Service.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<TRead>.Success(result));
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public virtual async Task<ActionResult<ApiResponse<TRead>>> CreateAsync(
        [FromBody] TWrite value, CancellationToken cancellationToken)
    {
        var result = await Service.CreateAsync(value, cancellationToken);
        return CreatedAtAction(nameof(GetByIdAsync), new { id = result.Id }, ApiResponse<TRead>.Success(result));
    }

    [HttpPut("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public virtual async Task<ActionResult<ApiResponse<TRead>>> UpdateAsync(
        [FromRoute] TKey id, [FromQuery, BindRequired] Guid version, [FromBody] TWrite value,
        CancellationToken cancellationToken)
    {
        var result = await Service.UpdateAsync(id, version, value, cancellationToken);
        return Ok(ApiResponse<TRead>.Success(result));
    }

    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ApiResponse<object>>(StatusCodes.Status409Conflict)]
    public virtual async Task<ActionResult<ApiResponse<object?>>> DeleteAsync(
        [FromRoute] TKey id, [FromQuery, BindRequired] Guid version, CancellationToken cancellationToken)
    {
        await Service.DeleteAsync(id, version, cancellationToken);
        return Ok(ApiResponse<object?>.Success(null));
    }
}
