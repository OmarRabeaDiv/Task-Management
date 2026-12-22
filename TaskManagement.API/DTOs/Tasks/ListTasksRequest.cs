using System.ComponentModel.DataAnnotations;

namespace TaskManagement.API.DTOs.Tasks;

public class ListTasksRequest
{
    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 50)]
    public int PageSize { get; set; } = 20;
}