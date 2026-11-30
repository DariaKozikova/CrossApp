namespace Web.Contracts;

using System.ComponentModel.DataAnnotations;

public sealed class OrderModel
{
    public string Id { get; set; } = "";
    [Required(ErrorMessage = "Вкажіть ідентифікатор клієнта.")]
    public string CustomerId { get; set; } = "";
    [Required(ErrorMessage = "Оберіть статус.")]
    public string Status { get; set; } = "Draft";
    public decimal Total { get; set; }
    public DateTime CreatedAt { get; set; }
    [MinLength(1, ErrorMessage = "Додайте хоча б одну позицію.")]
    public List<OrderLineModel> Lines { get; set; } = [];
}

public sealed class OrderLineModel
{
    [Required(ErrorMessage = "Вкажіть код товару.")]
    public string ProductId { get; set; } = "";
    [Required(ErrorMessage = "Вкажіть назву товару.")]
    public string Name { get; set; } = "";
    [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "Ціна не може бути від’ємною.")]
    public decimal Price { get; set; }
    [Range(1, int.MaxValue, ErrorMessage = "Кількість має бути більшою за нуль.")]
    public int Quantity { get; set; } = 1;
}

// The request contains only editable fields; totals and timestamps belong to the API.
public sealed record SaveOrderRequest(string CustomerId, List<OrderLineModel> Lines, string Status);
public sealed record ApiResult<T>(bool Ok, T? Data = default, string? Message = null,
    Dictionary<string, string[]>? Errors = null, bool NotFound = false);
public sealed record ProblemResponse(string? Title, string? Detail, Dictionary<string, string[]>? Errors);
