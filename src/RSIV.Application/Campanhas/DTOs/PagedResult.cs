namespace RSIV.Application.Campanhas.DTOs;

public record PagedResult<T>(IEnumerable<T> Items, int Total, int Page, int PageSize);
