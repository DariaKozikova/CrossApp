namespace Api.Contracts;

public sealed record SaveOrderLineRequest(
    string ProductId,
    string Name,
    decimal Price,
    int Quantity);

public sealed record SaveOrderRequest(
    string? CustomerId,
    IReadOnlyList<SaveOrderLineRequest>? Lines,
    string? Status = "Draft",
    string? Customer = null)
{
    public string EffectiveCustomerId =>
        !string.IsNullOrWhiteSpace(CustomerId) ? CustomerId.Trim() : (Customer?.Trim() ?? string.Empty);

    public bool TryValidate(out Dictionary<string, string[]> errors)
    {
        var found = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(EffectiveCustomerId))
        {
            found[nameof(CustomerId)] = ["Ідентифікатор клієнта обов'язковий."];
        }

        if (Lines is null || Lines.Count == 0)
        {
            found[nameof(Lines)] = ["Замовлення повинно містити хоча б один рядок товарів."];
        }
        else
        {
            for (var i = 0; i < Lines.Count; i++)
            {
                var line = Lines[i];
                if (line is null)
                {
                    found[$"Lines[{i}]"] = ["Рядок замовлення не може бути порожнім."];
                    continue;
                }

                if (string.IsNullOrWhiteSpace(line.ProductId))
                {
                    found[$"Lines[{i}].ProductId"] = ["ID товару обов'язковий."];
                }

                if (string.IsNullOrWhiteSpace(line.Name) || line.Name.Length > 200)
                {
                    found[$"Lines[{i}].Name"] = ["Назва товару обов'язкова, до 200 символів."];
                }

                if (line.Price < 0)
                {
                    found[$"Lines[{i}].Price"] = ["Ціна товару не може бути від'ємною."];
                }

                if (line.Quantity <= 0)
                {
                    found[$"Lines[{i}].Quantity"] = ["Кількість має бути більшою за нуль."];
                }
            }
        }

        errors = found;
        return found.Count == 0;
    }
}
