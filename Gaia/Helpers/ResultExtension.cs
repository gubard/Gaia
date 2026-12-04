using Gaia.Models;

namespace Gaia.Helpers;

public static class ResultExtension
{
    public static Result Combine(this Result[] results)
    {
        var errors = new List<ValidationError>();

        foreach (var result in results)
        {
            if (result is ValidationError error)
            {
                errors.Add(error);
            }
        }

        if (errors.Count == 0)
        {
            return Result.Ok;
        }

        return new ValidationErrors(errors.ToArray());
    }
}
